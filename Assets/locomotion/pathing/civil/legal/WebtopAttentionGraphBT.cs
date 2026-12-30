using System.Collections.Generic;
using Continuuuum.Telecom;
using UnityEngine;

/// <summary>Responds to webtop points-at events and walks tagged word points before returning to the actor.</summary>
[AddComponentMenu("Locomotion/Civil/Webtop Attention Graph BT")]
public sealed class WebtopAttentionGraphBT : BehaviorTreeNode
{
    public GameObject webtop;
    public GameObject actor;
    public EyesGazeController gaze;
    public List<Vector3> wordPoints = new List<Vector3>();
    public int loops = 3;
    public string lastPointsPayload;
    int _loop;
    int _index;
    bool _returning;

    void Awake()
    {
        nodeType = NodeType.Action;
        if (gaze == null)
            gaze = GetComponent<EyesGazeController>() ?? GetComponentInParent<EyesGazeController>();
    }

    void OnEnable()
    {
        TelecomUnityBridge.PointsAtReceived += OnPointsAt;
    }

    void OnDisable()
    {
        TelecomUnityBridge.PointsAtReceived -= OnPointsAt;
    }

    public void OnPointsAt(string payload)
    {
        lastPointsPayload = payload;
        ParsePoints(payload);
        _loop = 0;
        _index = 0;
        _returning = false;
    }

    public override BehaviorTreeStatus Execute(BehaviorTree tree)
    {
        if (_returning || wordPoints.Count == 0)
        {
            LookAtActor();
            status = BehaviorTreeStatus.Success;
            return status;
        }
        Vector3 point = wordPoints[Mathf.Clamp(_index, 0, wordPoints.Count - 1)];
        gaze?.SetWebtopCentroid(point);
        _index++;
        if (_index >= wordPoints.Count)
        {
            _index = 0;
            _loop++;
            if (_loop >= loops)
                _returning = true;
        }
        status = BehaviorTreeStatus.Running;
        return status;
    }

    void LookAtActor()
    {
        if (actor != null)
            gaze?.SetWebtopCentroid(actor.transform.position);
    }

    public void ParsePoints(string payload)
    {
        wordPoints.Clear();
        if (string.IsNullOrEmpty(payload))
            return;
        string[] parts = payload.Split(new[] { ';', '|', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i].Trim();
            if (token.StartsWith("<p>", System.StringComparison.OrdinalIgnoreCase))
                token = token.Substring(3);
            string[] xyz = token.Split(',');
            if (xyz.Length < 3)
                continue;
            if (float.TryParse(xyz[0], out float x) && float.TryParse(xyz[1], out float y) && float.TryParse(xyz[2], out float z))
                wordPoints.Add(new Vector3(x, y, z));
        }
        if (wordPoints.Count == 0)
        {
            int words = CountWords(payload);
            for (int i = 0; i < words; i++)
                wordPoints.Add(new Vector3(i * 0.05f, 0f, 0f));
        }
    }

    public static int CountWords(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        string stripped = text.Replace("<p>", " ").Replace("</p>", " ");
        string[] words = stripped.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        return words.Length;
    }
}
