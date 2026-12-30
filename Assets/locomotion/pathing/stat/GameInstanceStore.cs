using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum InstanceMaskOp
{
    And = 0,
    Or = 1,
    Xor = 2,
    Nand = 3,
    Nor = 4
}

public enum GameSaveMode
{
    Subsave = 0,
    Full = 1
}

[Serializable]
public sealed class GameInstanceRecord
{
    public string instanceId;
    public string displayName;
    public bool sealedSet;
    public bool updateSubInstances = true;
    public string payloadJson;
    public string characterProgressJson;
    public float savedNarrativeTime;
    public List<string> sealedObjectIds = new List<string>();
}

[Serializable]
public sealed class GameInstanceSaveBlob
{
    public string clientId;
    public GameSaveMode mode = GameSaveMode.Full;
    public float hostCausalTime;
    public List<string> hostOrder = new List<string>();
    public List<GameInstanceRecord> instances = new List<GameInstanceRecord>();
    public string scheduleJson;
}

[Serializable]
public sealed class InstanceAction
{
    public string kind;
    public string instanceId;
    public string payloadJson;
}

/// <summary>Host-dominant instance lists, masks, action queue, and local saves.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Stat/Game Instance Store")]
public sealed class GameInstanceStore : MonoBehaviour
{
    public static string RootOverride;
    public string hostClientId = "host";
    public GameSaveMode saveMode = GameSaveMode.Full;
    public float hostCausalTime;
    public List<string> hostOrder = new List<string>();
    public List<GameInstanceRecord> instances = new List<GameInstanceRecord>();
    public List<string> maskChecks = new List<string>();
    public InstanceMaskOp maskOp = InstanceMaskOp.Or;
    public bool renderPassActive;
    public readonly List<InstanceAction> pendingActions = new List<InstanceAction>();
    public readonly HashSet<string> activeInstanceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public bool masksDirty = true;

    static GameInstanceStore _instance;
    public static GameInstanceStore Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindFirstObjectByType<GameInstanceStore>();
            return _instance;
        }
    }

    void Awake()
    {
        _instance = this;
        Locomotion.Narrative.NarrativeTimeTravelCoordinator.CaptureInstanceState = CaptureCheckpoint;
        Locomotion.Narrative.NarrativeTimeTravelCoordinator.RestoreInstanceState = RestoreCheckpoint;
        RebuildMasksNow();
    }

    void CaptureCheckpoint(Locomotion.Narrative.NarrativeTimeTravelCheckpoint checkpoint)
    {
        if (checkpoint == null)
            return;
        checkpoint.instanceSaveJson = JsonUtility.ToJson(new GameInstanceSaveBlob
        {
            clientId = hostClientId,
            mode = saveMode,
            hostCausalTime = hostCausalTime,
            hostOrder = hostOrder,
            instances = instances
        });
        GameInstanceRecord schedule = Find("schedule");
        checkpoint.scheduleJson = schedule != null ? schedule.payloadJson : null;
    }

    void RestoreCheckpoint(Locomotion.Narrative.NarrativeTimeTravelCheckpoint checkpoint)
    {
        if (checkpoint == null)
            return;
        if (!string.IsNullOrEmpty(checkpoint.instanceSaveJson))
        {
            GameInstanceSaveBlob blob = JsonUtility.FromJson<GameInstanceSaveBlob>(checkpoint.instanceSaveJson);
            Reload(blob, blob != null ? blob.hostCausalTime : hostCausalTime);
        }
        if (!string.IsNullOrEmpty(checkpoint.scheduleJson))
            StorePayload("schedule", checkpoint.scheduleJson);
    }

    public GameInstanceRecord Ensure(string instanceId)
    {
        GameInstanceRecord found = Find(instanceId);
        if (found != null)
            return found;
        found = new GameInstanceRecord { instanceId = instanceId, displayName = instanceId };
        instances.Add(found);
        if (!hostOrder.Contains(instanceId))
            hostOrder.Add(instanceId);
        masksDirty = true;
        return found;
    }

    public GameInstanceRecord Find(string instanceId)
    {
        for (int i = 0; i < instances.Count; i++)
        {
            if (instances[i] != null && string.Equals(instances[i].instanceId, instanceId, StringComparison.OrdinalIgnoreCase))
                return instances[i];
        }
        return null;
    }

    public void SwitchInstanceOrder(IList<string> order)
    {
        Enqueue(new InstanceAction { kind = "order", payloadJson = string.Join(",", order ?? Array.Empty<string>()) });
        if (order == null)
            return;
        hostOrder.Clear();
        for (int i = 0; i < order.Count; i++)
        {
            if (!string.IsNullOrEmpty(order[i]))
                hostOrder.Add(order[i]);
        }
        masksDirty = true;
    }

    public void Seal(string instanceId, bool sealedSet)
    {
        Enqueue(new InstanceAction { kind = sealedSet ? "seal" : "reactivate", instanceId = instanceId });
        GameInstanceRecord rec = Ensure(instanceId);
        rec.sealedSet = sealedSet;
        masksDirty = true;
    }

    public void StorePayload(string instanceId, string payloadJson)
    {
        GameInstanceRecord rec = Ensure(instanceId);
        rec.payloadJson = payloadJson;
    }

    public void Enqueue(InstanceAction action)
    {
        if (action == null)
            return;
        pendingActions.Add(action);
        masksDirty = true;
    }

    public void BeginRenderPass() => renderPassActive = true;

    public void EndRenderPass()
    {
        renderPassActive = false;
        if (masksDirty)
            RebuildMasksNow();
    }

    public void RebuildMasksNow()
    {
        if (renderPassActive)
        {
            masksDirty = true;
            return;
        }
        ApplyPending();
        activeInstanceIds.Clear();
        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < maskChecks.Count; i++)
        {
            if (!string.IsNullOrEmpty(maskChecks[i]))
                selected.Add(maskChecks[i]);
        }
        if (selected.Count == 0)
        {
            for (int i = 0; i < hostOrder.Count; i++)
            {
                GameInstanceRecord rec = Find(hostOrder[i]);
                if (rec != null && !rec.sealedSet)
                    activeInstanceIds.Add(rec.instanceId);
            }
            masksDirty = false;
            return;
        }
        for (int i = 0; i < instances.Count; i++)
        {
            GameInstanceRecord rec = instances[i];
            if (rec == null || rec.sealedSet)
                continue;
            bool on = selected.Contains(rec.instanceId);
            bool pass;
            switch (maskOp)
            {
                case InstanceMaskOp.And:
                    pass = selected.Count > 0 && AllSelectedActive(selected);
                    if (pass)
                        pass = on;
                    break;
                case InstanceMaskOp.Xor:
                    pass = on && selected.Count == 1 || (on && CountSelectedUnsealed(selected) == 1);
                    break;
                case InstanceMaskOp.Nand:
                    pass = !on;
                    break;
                case InstanceMaskOp.Nor:
                    pass = !on;
                    break;
                default:
                    pass = on;
                    break;
            }
            if (maskOp == InstanceMaskOp.Xor)
                pass = on;
            if (pass)
                activeInstanceIds.Add(rec.instanceId);
        }
        if (maskOp == InstanceMaskOp.Xor && selected.Count > 0)
        {
            string keep = null;
            for (int i = 0; i < hostOrder.Count; i++)
            {
                if (selected.Contains(hostOrder[i]) && activeInstanceIds.Contains(hostOrder[i]))
                {
                    keep = hostOrder[i];
                    break;
                }
            }
            activeInstanceIds.Clear();
            if (!string.IsNullOrEmpty(keep))
                activeInstanceIds.Add(keep);
        }
        masksDirty = false;
    }

    public async System.Threading.Tasks.Task RebuildIterationMasksAsync()
    {
        await System.Threading.Tasks.Task.Yield();
        RebuildMasksNow();
    }

    public bool IsActive(string instanceId)
    {
        if (string.IsNullOrEmpty(instanceId))
            return true;
        if (masksDirty && !renderPassActive)
            RebuildMasksNow();
        return activeInstanceIds.Contains(instanceId);
    }

    public int AllotmentForMask(int placementLimit)
    {
        int active = Mathf.Max(1, activeInstanceIds.Count);
        return Mathf.Max(0, placementLimit) * active;
    }

    public List<GameObject> FilterSearch(List<GameObject> hits, Func<GameObject, string> instanceOf)
    {
        var kept = new List<GameObject>();
        if (hits == null)
            return kept;
        for (int i = 0; i < hits.Count; i++)
        {
            GameObject go = hits[i];
            if (go == null)
                continue;
            string id = instanceOf != null ? instanceOf(go) : null;
            if (IsActive(id))
                kept.Add(go);
        }
        return kept;
    }

    public string SaveClientGameInstance(string clientId, GameSaveMode mode)
    {
        var blob = new GameInstanceSaveBlob
        {
            clientId = string.IsNullOrEmpty(clientId) ? hostClientId : clientId,
            mode = mode,
            hostCausalTime = hostCausalTime,
            scheduleJson = Find(clientId) != null ? Find(clientId).payloadJson : null
        };
        blob.hostOrder.AddRange(hostOrder);
        for (int i = 0; i < instances.Count; i++)
        {
            GameInstanceRecord rec = instances[i];
            if (rec == null)
                continue;
            if (!string.IsNullOrEmpty(clientId) && !string.Equals(rec.instanceId, clientId, StringComparison.OrdinalIgnoreCase)
                && mode == GameSaveMode.Subsave)
                continue;
            var copy = new GameInstanceRecord
            {
                instanceId = rec.instanceId,
                displayName = rec.displayName,
                sealedSet = rec.sealedSet,
                updateSubInstances = rec.updateSubInstances,
                payloadJson = rec.payloadJson,
                savedNarrativeTime = rec.savedNarrativeTime,
                characterProgressJson = mode == GameSaveMode.Full ? rec.characterProgressJson : null
            };
            copy.sealedObjectIds.AddRange(rec.sealedObjectIds);
            blob.instances.Add(copy);
        }
        string path = ClientPath(blob.clientId);
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? RootDir());
        File.WriteAllText(path, JsonUtility.ToJson(blob, true));
        return path;
    }

    public GameInstanceSaveBlob LoadClientGameInstance(string clientId)
    {
        string path = ClientPath(clientId);
        if (!File.Exists(path))
            return null;
        return JsonUtility.FromJson<GameInstanceSaveBlob>(File.ReadAllText(path));
    }

    public void Reload(GameInstanceSaveBlob blob, float serverCausalTime)
    {
        if (blob == null)
            return;
        saveMode = blob.mode;
        instances.Clear();
        hostOrder.Clear();
        hostOrder.AddRange(blob.hostOrder);
        for (int i = 0; i < blob.instances.Count; i++)
            instances.Add(blob.instances[i]);
        if (blob.mode == GameSaveMode.Subsave)
            hostCausalTime = Mathf.Max(serverCausalTime, blob.hostCausalTime);
        else
            hostCausalTime = blob.hostCausalTime;
        masksDirty = true;
        RebuildMasksNow();
    }

    public void ApplyVoteCertifiedSchedule(string instanceId, string scheduleJson)
    {
        StorePayload(instanceId, scheduleJson);
        Enqueue(new InstanceAction { kind = "vote-save", instanceId = instanceId, payloadJson = scheduleJson });
    }

    public void MergeHistory(string instanceId, string incomingJson)
    {
        GameInstanceRecord rec = Ensure(instanceId);
        if (string.IsNullOrEmpty(rec.payloadJson))
            rec.payloadJson = incomingJson;
        else if (!string.IsNullOrEmpty(incomingJson) && rec.payloadJson.IndexOf(incomingJson, StringComparison.Ordinal) < 0)
            rec.payloadJson = rec.payloadJson + "\n" + incomingJson;
    }

    void ApplyPending()
    {
        pendingActions.Clear();
    }

    bool AllSelectedActive(HashSet<string> selected)
    {
        foreach (string id in selected)
        {
            GameInstanceRecord rec = Find(id);
            if (rec == null || rec.sealedSet)
                return false;
        }
        return true;
    }

    int CountSelectedUnsealed(HashSet<string> selected)
    {
        int n = 0;
        foreach (string id in selected)
        {
            GameInstanceRecord rec = Find(id);
            if (rec != null && !rec.sealedSet)
                n++;
        }
        return n;
    }

    public static string RootDir()
    {
        if (!string.IsNullOrEmpty(RootOverride))
            return RootOverride;
        return Path.Combine(Application.persistentDataPath, "game-instances");
    }

    static string ClientPath(string clientId)
    {
        string id = string.IsNullOrEmpty(clientId) ? "client" : clientId;
        foreach (char c in Path.GetInvalidFileNameChars())
            id = id.Replace(c, '_');
        return Path.Combine(RootDir(), id + ".json");
    }
}
