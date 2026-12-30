using System;
using System.Collections.Generic;
using Locomotion.Narrative;
using Locomotion.Senses;
using SdfMax;
using UnityEngine;
using Weather;

public enum SpeedBumpTextureFeature
{
    Asphalt = 0,
    Chalk = 1,
    Roadside = 2,
    Hole = 3,
    Scar = 4
}

[Serializable]
public sealed class SpeedBumpTextureLayer
{
    public SpeedBumpTextureFeature feature = SpeedBumpTextureFeature.Asphalt;
    public Texture2D texture;
    public Color tint = Color.white;
}

[Serializable]
public sealed class SpeedBumpDamage
{
    public string pieceId;
    public Vector3 contactPoint;
    public Quaternion contactRotation = Quaternion.identity;
    public Bounds4 intersection;
    public float sheared01;
    public float manifoldPressure;
    public Vector3 manifoldVelocity;
    public string timestampIso;
}

[Serializable]
public sealed class VehicleSealedSkinSnapshot
{
    public string pieceId;
    public Bounds localBounds;
    public Vector3[] curve = Array.Empty<Vector3>();
}

/// <summary>JusticeCard observe radius used for chase events.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Traffic Observe Margin")]
public sealed class TrafficObserveMargin : MonoBehaviour
{
    public float observeMarginM = 18f;
    public JusticeCard justiceCard;
}

/// <summary>Trigger that emits overspeed when a vehicle exceeds the posted limit.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Speed Trap Volume")]
public sealed class SpeedTrapVolume : MonoBehaviour
{
    public float speedLimitMs = 8f;
    public Bounds4 volume;
    public string lastEvent;
    public GameObject lastVehicle;
    public float lastSpeedMs;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (volume.size.sqrMagnitude < 1e-6f)
            volume = Bounds4.FromBoundsAndTime(new Bounds(transform.position, Vector3.one * 6f), 0f, 1e6f);
    }

    void OnTriggerStay(Collider other)
    {
        if (other == null) return;
        TryEmit(other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject);
    }

    public bool TryEmit(GameObject vehicle)
    {
        if (vehicle == null) return false;
        float speed = TrafficControlObserve.SpeedMs(vehicle);
        lastSpeedMs = speed;
        if (speed <= speedLimitMs) return false;
        lastEvent = "overspeed";
        lastVehicle = vehicle;
        vehicle.SendMessage("OnTrafficOverspeed", this, SendMessageOptions.DontRequireReceiver);
        return true;
    }

    public bool Contains(Vector3 world, float t)
    {
        if (volume.size.sqrMagnitude > 1e-6f)
            return volume.Contains(world, t);
        var col = GetComponent<Collider>();
        return col != null && col.bounds.Contains(world);
    }
}

/// <summary>Bounds4 trigger subtracted from stop / speed zones.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Traffic Exit Volume")]
public sealed class TrafficExitVolume : MonoBehaviour
{
    public Bounds4 volume;
    public string exitId;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (volume.size.sqrMagnitude < 1e-6f)
            volume = Bounds4.FromBoundsAndTime(new Bounds(transform.position, Vector3.one * 4f), 0f, 1e6f);
    }

    public bool Contains(Vector3 world, float t)
    {
        if (volume.size.sqrMagnitude > 1e-6f)
            return volume.Contains(world, t);
        var col = GetComponent<Collider>();
        return col != null && col.bounds.Contains(world);
    }
}

/// <summary>Speed zone with Bounds4 detail, optional limit sign, and exit carve-outs.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Speed Zone")]
public sealed class SpeedZone : MonoBehaviour
{
    public float speedLimitMs = 11f;
    public Bounds4 zone;
    public JusticeCard justiceCard;
    public GameObject speedLimitSign;
    public TASignCard signCard;
    public List<TrafficExitVolume> exits = new List<TrafficExitVolume>();
    public float observeMarginM = 18f;
    public SpeedTrapVolume trap;

    void Awake()
    {
        if (zone.size.sqrMagnitude < 1e-6f)
            zone = Bounds4.FromBoundsAndTime(new Bounds(transform.position, new Vector3(12f, 4f, 24f)), 0f, 1e6f);
        if (justiceCard == null)
            justiceCard = JusticeCard.Generate(JusticeAction.SecureArea, gameObject);
        justiceCard.detailVolume = zone;
        justiceCard.observeMarginM = observeMarginM;
        if (trap == null)
            trap = GetComponent<SpeedTrapVolume>();
    }

    public bool InExit(Vector3 world, float t)
    {
        if (exits == null) return false;
        for (int i = 0; i < exits.Count; i++)
        {
            if (exits[i] != null && exits[i].Contains(world, t))
                return true;
        }
        return false;
    }

    public bool ContainsVehicle(Vector3 world, float t)
    {
        if (InExit(world, t)) return false;
        if (zone.size.sqrMagnitude > 1e-6f)
            return zone.Contains(world, t);
        return (world - transform.position).sqrMagnitude <= 144f;
    }
}

/// <summary>Stop-sign margin zone: to the road midline, or the full road when one-way.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Stop Sign Zone")]
public sealed class StopSignZone : MonoBehaviour
{
    public bool oneWay;
    public bool clearlyMarkedExit;
    public float roadWidthM = 8f;
    public float approachLengthM = 10f;
    public float approachYaw;
    public List<TrafficExitVolume> exits = new List<TrafficExitVolume>();
    public float observeMarginM = 16f;
    public JusticeCard justiceCard;
    public bool lastStopped;

    void Awake()
    {
        if (justiceCard == null)
            justiceCard = JusticeCard.Generate(JusticeAction.SecureArea, gameObject);
        justiceCard.observeMarginM = observeMarginM;
        RefreshOneWayFromGrid();
        justiceCard.detailVolume = CurrentZone();
    }

    public void RefreshOneWayFromGrid()
    {
        if (oneWay) return;
        var runtime = FindFirstObjectByType<CityPixelGridRuntime>();
        if (runtime == null || runtime.grid == null || runtime.grid.brushStamps == null)
            return;
        Vector3 p = transform.position;
        float reach = Mathf.Max(runtime.grid.cellWorldSize * 1.6f, 4f);
        for (int i = 0; i < runtime.grid.brushStamps.Count; i++)
        {
            var stamp = runtime.grid.brushStamps[i];
            if (stamp == null || stamp.kind != CityPixelBrushKind.OneWay) continue;
            Vector3 world = runtime.grid.CellToWorld(stamp.cellX, stamp.cellY);
            if ((world - p).sqrMagnitude <= reach * reach)
            {
                oneWay = true;
                return;
            }
        }
    }

    public Bounds4 CurrentZone()
    {
        Vector3 fwd = Quaternion.Euler(0f, approachYaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, approachYaw, 0f) * Vector3.right;
        float width = oneWay ? roadWidthM : roadWidthM * 0.5f;
        Vector3 center = transform.position - fwd * (approachLengthM * 0.5f) + right * (oneWay ? 0f : -width * 0.5f);
        Vector3 size = new Vector3(width, 3f, approachLengthM);
        if (Mathf.Abs(fwd.z) < Mathf.Abs(fwd.x))
            size = new Vector3(approachLengthM, 3f, width);
        return Bounds4.FromBoundsAndTime(new Bounds(center, size), 0f, 1e6f);
    }

    public bool InExit(Vector3 world, float t)
    {
        if (!clearlyMarkedExit && (exits == null || exits.Count == 0))
            return false;
        if (exits == null) return false;
        for (int i = 0; i < exits.Count; i++)
        {
            if (exits[i] != null && exits[i].Contains(world, t))
                return true;
        }
        return false;
    }

    public bool ContainsVehicle(Vector3 world, float t)
    {
        if (InExit(world, t)) return false;
        return CurrentZone().Contains(world, t);
    }
}

/// <summary>Color-mapped speed zones for a traffic light.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Stop Light Zones")]
public sealed class StopLightZones : MonoBehaviour
{
    public TrafficLightController lights;
    public SpeedZone greenZone;
    public SpeedZone yellowZone;
    public SpeedZone redZone;
    public Bounds4 intersection;
    public Bounds4 approach;
    public float yellowSafeStopScore01;
    public bool ticketsIfYellowInIntersection;

    readonly Dictionary<int, LightApproachState> _state = new Dictionary<int, LightApproachState>();

    sealed class LightApproachState
    {
        public bool enteredOnYellow;
        public bool inIntersection;
        public bool wasInFront;
        public TrafficSignalPhase lastPhase;
    }

    void Awake()
    {
        if (lights == null)
            lights = GetComponent<TrafficLightController>() ?? GetComponentInParent<TrafficLightController>();
        if (intersection.size.sqrMagnitude < 1e-6f)
            intersection = Bounds4.FromBoundsAndTime(new Bounds(transform.position, new Vector3(10f, 4f, 10f)), 0f, 1e6f);
        if (approach.size.sqrMagnitude < 1e-6f)
            approach = Bounds4.FromBoundsAndTime(new Bounds(transform.position - transform.forward * 8f, new Vector3(8f, 4f, 8f)), 0f, 1e6f);
    }

    public SpeedZone ZoneForPhase(TrafficSignalPhase phase)
    {
        if (phase == TrafficSignalPhase.MainGreen || phase == TrafficSignalPhase.SideGreen)
            return greenZone;
        if (phase == TrafficSignalPhase.MainYellow || phase == TrafficSignalPhase.SideYellow)
            return yellowZone;
        return redZone;
    }

    public string ColorName()
    {
        if (lights == null) return "red";
        switch (lights.Phase)
        {
            case TrafficSignalPhase.MainGreen:
            case TrafficSignalPhase.SideGreen:
                return "green";
            case TrafficSignalPhase.MainYellow:
            case TrafficSignalPhase.SideYellow:
                return "yellow";
            default:
                return "red";
        }
    }

    public LightCheckResult EvaluateVehicle(GameObject vehicle, float t, bool ticketsIfYellow)
    {
        var result = new LightCheckResult();
        if (vehicle == null) return result;
        Vector3 p = vehicle.transform.position;
        bool inIntersection = intersection.Contains(p, t);
        bool inFront = approach.Contains(p, t);
        int id = vehicle.GetInstanceID();
        if (!_state.TryGetValue(id, out var st))
        {
            st = new LightApproachState { lastPhase = lights != null ? lights.Phase : TrafficSignalPhase.AllRed };
            _state[id] = st;
        }

        string color = ColorName();
        result.color = color;
        result.inIntersection = inIntersection;
        result.inFront = inFront;
        if (color == "yellow" && inIntersection)
            st.enteredOnYellow = true;
        if (inFront)
            st.wasInFront = true;

        bool yellowNow = color == "yellow";
        bool redNow = color == "red";
        if (ticketsIfYellow && yellowNow && inIntersection)
            result.yellowInIntersection = true;
        if (!ticketsIfYellow && st.enteredOnYellow && inIntersection && yellowNow)
            result.legalYellowEntry = true;
        if (redNow && st.wasInFront && inFront && !inIntersection && st.lastPhase != TrafficSignalPhase.AllRed)
            result.ranYellowToRedInFront = true;
        if (redNow && inIntersection && !st.enteredOnYellow)
            result.ranRed = true;

        st.inIntersection = inIntersection;
        if (lights != null)
            st.lastPhase = lights.Phase;
        return result;
    }
}

public struct LightCheckResult
{
    public string color;
    public bool inIntersection;
    public bool inFront;
    public bool legalYellowEntry;
    public bool yellowInIntersection;
    public bool ranYellowToRedInFront;
    public bool ranRed;
}

/// <summary>Speed bump with SDF Max composition, texture layers, hardness, and wear.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Speed Bump")]
public sealed class SpeedBump : MonoBehaviour
{
    public Mesh bumpMesh;
    public SdfMaxCompositionAsset composition;
    public List<SpeedBumpTextureLayer> textureLayers = new List<SpeedBumpTextureLayer>();
    public float observeMarginM = 14f;
    public float speedLimitMs = 6f;
    [Range(0f, 1f)] public float hardness01;
    public List<SpeedBumpDamage> damage = new List<SpeedBumpDamage>();
    public SpeedTrapVolume trap;
    public JusticeCard justiceCard;
    public AnimationCurve profileCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    public float lengthM = 3.6f;
    public float widthM = 0.7f;
    public float heightM = 0.12f;
    public PhysicsManifold physicsManifold;
    public bool smashed;

    void Awake()
    {
        if (trap == null)
            trap = GetComponent<SpeedTrapVolume>();
        if (justiceCard == null)
            justiceCard = JusticeCard.Generate(JusticeAction.SecureArea, gameObject);
        justiceCard.observeMarginM = observeMarginM;
        if (composition == null)
            composition = SpeedBumpComposition.BuildFromCurves(profileCurve, lengthM, widthM, heightM);
        if (physicsManifold == null)
            physicsManifold = FindFirstObjectByType<PhysicsManifold>();
        VehicleSealedSkinCache.PrecacheAll();
    }

    void OnEnable()
    {
        EnsureBody();
    }

    public void EnsureBody()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            box = gameObject.AddComponent<BoxCollider>();
        if (box == null)
            return;
        box.size = new Vector3(Mathf.Max(0.2f, lengthM), Mathf.Max(0.04f, heightM), Mathf.Max(0.1f, widthM));
        box.center = new Vector3(0f, heightM * 0.5f, 0f);
        if (bumpMesh != null)
        {
            if (Application.isPlaying) Destroy(bumpMesh);
            else DestroyImmediate(bumpMesh);
        }
        bumpMesh = SpeedBumpComposition.BuildMesh(profileCurve, lengthM, widthM, heightM);
        MeshFilter filter = GetComponent<MeshFilter>();
        if (filter == null)
            filter = gameObject.AddComponent<MeshFilter>();
        if (filter != null)
            filter.sharedMesh = bumpMesh;
        if (GetComponent<MeshRenderer>() == null)
            gameObject.AddComponent<MeshRenderer>();
    }

    void OnDestroy()
    {
        if (bumpMesh == null) return;
        if (Application.isPlaying) Destroy(bumpMesh);
        else DestroyImmediate(bumpMesh);
        bumpMesh = null;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision == null) return;
        SpeedBumpShear.ApplyContact(this, collision);
    }

    public void RebuildComposition()
    {
        composition = SpeedBumpComposition.BuildFromCurves(profileCurve, lengthM, widthM, heightM);
        SpeedBumpComposition.SubtractHardwareHoles(composition, GetComponentsInChildren<PixelLightGridMountGameObject>());
        SpeedBumpComposition.ApplyDamage(composition, damage);
        smashed = hardness01 < 0.15f && damage.Count > 0 && TotalShear() > 0.85f;
        EnsureBody();
    }

    public float TotalShear()
    {
        float s = 0f;
        if (damage == null) return 0f;
        for (int i = 0; i < damage.Count; i++)
            s += damage[i] != null ? damage[i].sheared01 : 0f;
        return s;
    }
}

public static class SpeedBumpComposition
{
    public static SdfMaxCompositionAsset BuildFromCurves(AnimationCurve curve, float lengthM, float widthM, float heightM)
    {
        var asset = ScriptableObject.CreateInstance<SdfMaxCompositionAsset>();
        asset.name = "SpeedBumpComposition";
        var path = new List<Vector3>();
        int samples = 8;
        for (int i = 0; i < samples; i++)
        {
            float t = samples == 1 ? 0.5f : i / (float)(samples - 1);
            float h = curve != null ? curve.Evaluate(t) : Mathf.Sin(t * Mathf.PI);
            path.Add(new Vector3((t - 0.5f) * lengthM, h * heightM, 0f));
        }
        asset.nodes = new List<SdfMaxNode>
        {
            new SdfMaxNode
            {
                op = SdfMaxOp.PrimitiveLeaf,
                primitiveType = SdfPrimitiveType.Box,
                halfExtents = new Vector3(lengthM * 0.5f, heightM * 0.5f, widthM * 0.5f),
                localPosition = new Vector3(0f, heightM * 0.5f, 0f)
            },
            new SdfMaxNode
            {
                op = SdfMaxOp.PrimitiveLeaf,
                primitiveType = SdfPrimitiveType.Capsule,
                extrusionPath = path,
                extrusionEnd = path.Count > 0 ? path[path.Count - 1] : Vector3.right,
                extrusionRadius = Mathf.Max(0.04f, heightM),
                radius = Mathf.Max(0.04f, heightM)
            },
            new SdfMaxNode
            {
                op = SdfMaxOp.Max,
                childIndexA = 0,
                childIndexB = 1
            }
        };
        asset.rootNodeIndex = 2;
        return asset;
    }

    public static Mesh BuildMesh(AnimationCurve curve, float lengthM, float widthM, float heightM)
    {
        int samples = 8;
        var verts = new Vector3[samples * 2];
        var tris = new int[(samples - 1) * 6];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)(samples - 1);
            float h = curve != null ? curve.Evaluate(t) * heightM : Mathf.Sin(t * Mathf.PI) * heightM;
            float x = (t - 0.5f) * lengthM;
            verts[i * 2] = new Vector3(x, h, -widthM * 0.5f);
            verts[i * 2 + 1] = new Vector3(x, h, widthM * 0.5f);
        }
        int ti = 0;
        for (int i = 0; i < samples - 1; i++)
        {
            int a = i * 2;
            tris[ti++] = a;
            tris[ti++] = a + 2;
            tris[ti++] = a + 1;
            tris[ti++] = a + 1;
            tris[ti++] = a + 2;
            tris[ti++] = a + 3;
        }
        var mesh = new Mesh { name = "SpeedBumpMesh" };
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public static SdfSealedClothSkin ReplicateHardwareSkin(PixelLightGridMountGameObject mount)
    {
        if (mount == null) return null;
        var host = mount.attachToModelPiece != null ? mount.attachToModelPiece : mount.gameObject;
        SdfSealedClothSkin skin = host.GetComponent<SdfSealedClothSkin>();
        if (skin == null)
            skin = host.AddComponent<SdfSealedClothSkin>();
        if (skin == null)
            return null;
        Bounds b = new Bounds(mount.transform.localPosition, Vector3.one * Mathf.Max(0.05f, mount.cellSize));
        var rend = host.GetComponentInChildren<Renderer>();
        if (rend != null) b = rend.bounds;
        skin.fragments.Add(new SdfSealedClothFragment
        {
            id = "hardware_" + mount.GetInstanceID(),
            centroid = b.center,
            curve = SdfSealedClothSkin.CurvedSection(b.min, (b.max - b.min).normalized, Mathf.Max(0.02f, b.extents.magnitude)),
            broken = false
        });
        return skin;
    }

    public static void SubtractHardwareHoles(SdfMaxCompositionAsset composition, PixelLightGridMountGameObject[] mounts)
    {
        if (composition == null || mounts == null) return;
        if (composition.nodes == null)
            composition.nodes = new List<SdfMaxNode>();
        int root = composition.ResolveRootIndex();
        for (int i = 0; i < mounts.Length; i++)
        {
            var mount = mounts[i];
            if (mount == null) continue;
            ReplicateHardwareSkin(mount);
            int sph = composition.nodes.Count;
            composition.nodes.Add(new SdfMaxNode
            {
                op = SdfMaxOp.PrimitiveLeaf,
                primitiveType = SdfPrimitiveType.Sphere,
                localPosition = mount.transform.localPosition,
                radius = Mathf.Max(0.04f, mount.cellSize * 0.5f),
                sphereRadius = Mathf.Max(0.04f, mount.cellSize * 0.5f)
            });
            int sub = composition.nodes.Count;
            composition.nodes.Add(new SdfMaxNode
            {
                op = SdfMaxOp.Subtract,
                childIndexA = root,
                childIndexB = sph
            });
            root = sub;
        }
        composition.rootNodeIndex = root;
    }

    public static void ApplyDamage(SdfMaxCompositionAsset composition, List<SpeedBumpDamage> damage)
    {
        if (composition == null || damage == null) return;
        int root = composition.ResolveRootIndex();
        for (int i = 0; i < damage.Count; i++)
        {
            var d = damage[i];
            if (d == null || d.sheared01 <= 0f) continue;
            Bounds b = d.intersection.ToBounds();
            int leaf = composition.nodes.Count;
            composition.nodes.Add(new SdfMaxNode
            {
                op = SdfMaxOp.PrimitiveLeaf,
                primitiveType = SdfPrimitiveType.Box,
                localPosition = b.center,
                halfExtents = Vector3.Max(b.extents, Vector3.one * 0.02f) * Mathf.Clamp01(d.sheared01)
            });
            int sub = composition.nodes.Count;
            composition.nodes.Add(new SdfMaxNode
            {
                op = SdfMaxOp.Subtract,
                childIndexA = root,
                childIndexB = leaf
            });
            root = sub;
        }
        composition.rootNodeIndex = root;
    }
}

public static class VehicleSealedSkinCache
{
    static readonly Dictionary<string, VehicleSealedSkinSnapshot> Cache = new Dictionary<string, VehicleSealedSkinSnapshot>();

    public static void Clear() => Cache.Clear();

    public static int Count => Cache.Count;

    public static void PrecacheAll()
    {
        var agents = TravelAgentRegistry.All;
        for (int i = 0; i < agents.Count; i++)
        {
            if (agents[i] != null)
                Precache(agents[i].gameObject);
        }
    }

    public static void Precache(GameObject vehicle)
    {
        if (vehicle == null) return;
        var cols = vehicle.GetComponentsInChildren<Collider>();
        if (cols == null || cols.Length == 0)
        {
            Store(vehicle.name, vehicle.transform, new Bounds(Vector3.zero, Vector3.one));
            return;
        }
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            Store(PieceId(cols[i]), cols[i].transform, cols[i].bounds);
            SdfSealedClothSkin skin = cols[i].GetComponent<SdfSealedClothSkin>();
            if (skin == null)
                skin = cols[i].gameObject.AddComponent<SdfSealedClothSkin>();
            if (skin == null)
                continue;
            if (skin.fragments.Count == 0)
            {
                skin.fragments.Add(new SdfSealedClothFragment
                {
                    id = PieceId(cols[i]),
                    centroid = cols[i].bounds.center,
                    curve = SdfSealedClothSkin.CurvedSection(cols[i].bounds.min, vehicle.transform.forward, cols[i].bounds.extents.magnitude)
                });
            }
        }
    }

    public static VehicleSealedSkinSnapshot Get(string pieceId)
    {
        if (string.IsNullOrEmpty(pieceId)) return null;
        Cache.TryGetValue(pieceId, out var snap);
        return snap;
    }

    public static string PieceId(Collider col)
    {
        if (col == null) return "piece";
        string n = col.gameObject.name ?? "piece";
        if (n.IndexOf("fender", StringComparison.OrdinalIgnoreCase) >= 0) return "fender:" + col.GetInstanceID();
        if (n.IndexOf("chassis", StringComparison.OrdinalIgnoreCase) >= 0) return "chassis:" + col.GetInstanceID();
        return n + ":" + col.GetInstanceID();
    }

    static void Store(string id, Transform t, Bounds worldBounds)
    {
        Cache[id] = new VehicleSealedSkinSnapshot
        {
            pieceId = id,
            localBounds = new Bounds(t != null ? t.InverseTransformPoint(worldBounds.center) : worldBounds.center, worldBounds.size),
            curve = SdfSealedClothSkin.CurvedSection(worldBounds.min, Vector3.forward, worldBounds.extents.magnitude)
        };
    }
}

public static class SpeedBumpShear
{
    public static SpeedBumpDamage ApplyContact(SpeedBump bump, Collision collision)
    {
        if (bump == null || collision == null) return null;
        var other = collision.collider;
        GameObject vehicle = collision.rigidbody != null ? collision.rigidbody.gameObject : (other != null ? other.gameObject : null);
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : bump.transform.position;
        Vector3 vel = collision.relativeVelocity;
        PhysicsMaterial mat = other != null ? other.sharedMaterial : null;
        return Apply(bump, vehicle, other, point, vel, mat);
    }

    public static SpeedBumpDamage Apply(
        SpeedBump bump,
        GameObject vehicle,
        Collider piece,
        Vector3 contactPoint,
        Vector3 relativeVelocity,
        PhysicsMaterial material)
    {
        if (bump == null) return null;
        if (bump.hardness01 >= 0.999f)
            return null;

        if (vehicle != null)
            VehicleSealedSkinCache.Precache(vehicle);
        string pieceId = piece != null ? VehicleSealedSkinCache.PieceId(piece) : (vehicle != null ? vehicle.name : "piece");
        var snap = VehicleSealedSkinCache.Get(pieceId);

        Bounds pieceBounds = piece != null ? piece.bounds : new Bounds(contactPoint, Vector3.one * 0.4f);
        if (snap != null)
            pieceBounds = new Bounds(contactPoint, Vector3.Max(snap.localBounds.size, Vector3.one * 0.1f));
        Bounds bumpBounds = new Bounds(bump.transform.position + Vector3.up * bump.heightM * 0.5f, new Vector3(bump.lengthM, bump.heightM, bump.widthM));
        Bounds intersection = Intersect(bumpBounds, pieceBounds);

        float impact = relativeVelocity.magnitude;
        float manifold = 1f;
        float pressure = 101325f;
        Vector3 manVel = relativeVelocity;
        if (bump.physicsManifold != null)
        {
            pressure = bump.physicsManifold.GetPressureAtPosition(contactPoint);
            manVel = bump.physicsManifold.GetVelocityAtPosition(contactPoint);
            manifold = Mathf.Clamp01(pressure / 101325f) * (0.5f + manVel.magnitude * 0.05f);
        }
        float friction = material != null ? Mathf.Clamp01(material.dynamicFriction + material.bounciness) : 0.4f;
        float materialFactor = bump.hardness01 <= 0.001f ? Mathf.Max(0.15f, friction) : Mathf.Lerp(Mathf.Max(0.15f, friction), 0.05f, bump.hardness01);
        float shear = Mathf.Clamp01((1f - bump.hardness01) * Mathf.Clamp01(impact / 18f) * materialFactor * manifold);
        if (shear <= 0.001f) return null;

        var damage = new SpeedBumpDamage
        {
            pieceId = pieceId,
            contactPoint = contactPoint,
            contactRotation = vehicle != null ? vehicle.transform.rotation : Quaternion.identity,
            intersection = Bounds4.FromBoundsAndTime(intersection, 0f, 1e6f),
            sheared01 = shear,
            manifoldPressure = pressure,
            manifoldVelocity = manVel,
            timestampIso = DateTime.UtcNow.ToString("o")
        };
        if (bump.damage == null)
            bump.damage = new List<SpeedBumpDamage>();
        bump.damage.Add(damage);
        bump.RebuildComposition();
        return damage;
    }

    public static Bounds Intersect(Bounds a, Bounds b)
    {
        Vector3 min = Vector3.Max(a.min, b.min);
        Vector3 max = Vector3.Min(a.max, b.max);
        if (min.x > max.x || min.y > max.y || min.z > max.z)
            return new Bounds(a.center, Vector3.zero);
        var bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }
}

public static class TrafficControlObserve
{
    public static float SpeedMs(GameObject vehicle)
    {
        if (vehicle == null) return 0f;
        var rb = vehicle.GetComponent<Rigidbody>() ?? vehicle.GetComponentInParent<Rigidbody>();
        if (rb != null) return rb.linearVelocity.magnitude;
        return 0f;
    }

    public static bool HasLineOfSight(GameObject observer, GameObject target, float rangeM, float coneDeg = 70f)
    {
        if (observer == null || target == null) return false;
        var eyes = observer.GetComponentInChildren<Eyes>();
        Transform originT = eyes != null ? eyes.transform : observer.transform;
        Vector3 origin = originT.position;
        Vector3 to = target.transform.position - origin;
        float dist = to.magnitude;
        if (dist < 0.01f || dist > rangeM) return false;
        if (Vector3.Angle(originT.forward, to) > coneDeg) return false;
        if (Physics.Raycast(origin, to / dist, out RaycastHit hit, dist))
            return hit.transform == target.transform || hit.transform.IsChildOf(target.transform) || hit.transform.IsChildOf(observer.transform);
        return true;
    }

    public static bool Observed(GameObject observer, GameObject vehicle, float marginM, bool overspeed)
    {
        if (overspeed) return true;
        return HasLineOfSight(observer, vehicle, marginM);
    }
}

public sealed class TrafficViolationReport
{
    public bool overspeedObserved;
    public bool ranStopSignObserved;
    public bool ranRedObserved;
    public bool yellowUnsafeObserved;
    public bool yellowInIntersectionObserved;
    public GameObject vehicle;
    public GameObject observer;
}

/// <summary>Scans vehicles against bumps, zones, signs, and lights; writes CivicRules observations.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Traffic/Traffic Control Runtime")]
public sealed class TrafficControlRuntime : MonoBehaviour
{
    public CivicRulesHost civic;
    public TrafficWarden trafficWarden;
    public ThreatWarden threatWarden;
    public GameObject justiceActor;
    public float narrativeT;
    public readonly List<TrafficViolationReport> lastReports = new List<TrafficViolationReport>();

    public static TrafficControlRuntime Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        if (civic == null) civic = FindFirstObjectByType<CivicRulesHost>();
        if (trafficWarden == null) trafficWarden = TrafficWarden.Instance ?? FindFirstObjectByType<TrafficWarden>();
        if (threatWarden == null) threatWarden = ThreatWarden.Instance;
        VehicleSealedSkinCache.PrecacheAll();
    }

    void Update() => Scan(Time.time);

    public List<TrafficViolationReport> Scan(float t)
    {
        lastReports.Clear();
        narrativeT = t;
        BindNearbyExits(t);
        ApplySignsAndHints();
        var agents = TravelAgentRegistry.All;
        for (int i = 0; i < agents.Count; i++)
        {
            if (agents[i] == null) continue;
            EvaluateVehicle(agents[i].gameObject, t);
        }
        if (civic != null)
            civic.Tune();
        return lastReports;
    }

    public TrafficViolationReport EvaluateVehicle(GameObject vehicle, float t)
    {
        var report = new TrafficViolationReport { vehicle = vehicle, observer = justiceActor };
        if (vehicle == null) return report;
        Vector3 p = vehicle.transform.position;
        float speed = TrafficControlObserve.SpeedMs(vehicle);

        var bumps = FindObjectsByType<SpeedBump>(FindObjectsSortMode.None);
        for (int i = 0; i < bumps.Length; i++)
        {
            var bump = bumps[i];
            if (bump == null) continue;
            bool overspeed = speed > bump.speedLimitMs && (bump.transform.position - p).sqrMagnitude < 36f;
            if (bump.trap != null && bump.trap.TryEmit(vehicle))
                overspeed = true;
            if (!overspeed) continue;
            bool seen = TrafficControlObserve.Observed(justiceActor, vehicle, bump.observeMarginM, bump.trap != null && bump.trap.lastEvent == "overspeed");
            if (!seen) continue;
            report.overspeedObserved = true;
        }

        var zones = FindObjectsByType<SpeedZone>(FindObjectsSortMode.None);
        for (int i = 0; i < zones.Length; i++)
        {
            var zone = zones[i];
            if (zone == null || !zone.ContainsVehicle(p, t)) continue;
            bool overspeed = speed > zone.speedLimitMs;
            if (zone.trap != null && zone.trap.TryEmit(vehicle))
                overspeed = true;
            if (!overspeed) continue;
            bool trapHit = zone.trap != null && zone.trap.lastEvent == "overspeed";
            if (!TrafficControlObserve.Observed(justiceActor, vehicle, zone.observeMarginM, trapHit))
                continue;
            report.overspeedObserved = true;
            if (zone.justiceCard != null)
                zone.justiceCard.detailVolume = zone.zone;
        }

        var stops = FindObjectsByType<StopSignZone>(FindObjectsSortMode.None);
        for (int i = 0; i < stops.Length; i++)
        {
            var stop = stops[i];
            if (stop == null) continue;
            stop.RefreshOneWayFromGrid();
            if (!stop.ContainsVehicle(p, t)) continue;
            bool stopped = speed < 0.4f;
            stop.lastStopped = stopped;
            if (stopped) continue;
            if (!TrafficControlObserve.Observed(justiceActor, vehicle, stop.observeMarginM, false))
                continue;
            report.ranStopSignObserved = true;
        }

        var lights = FindObjectsByType<StopLightZones>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            if (light == null) continue;
            bool ticketsYellow = civic != null ? civic.ticketsIfYellowInIntersection : light.ticketsIfYellowInIntersection;
            var check = light.EvaluateVehicle(vehicle, t, ticketsYellow);
            light.yellowSafeStopScore01 = ScoreYellowSafeStop(vehicle, light);
            ApplyLightHints(vehicle, light, check);
            bool seen = TrafficControlObserve.Observed(justiceActor, vehicle, 20f, false);
            if (!seen && !(light.redZone != null && light.redZone.trap != null && light.redZone.trap.lastEvent == "overspeed"))
                continue;
            if (check.ranRed || check.ranYellowToRedInFront)
                report.ranRedObserved = true;
            if (check.yellowInIntersection)
                report.yellowInIntersectionObserved = true;
            if (check.color == "yellow" && light.yellowSafeStopScore01 >= 0.55f && speed > 2f && check.inFront)
                report.yellowUnsafeObserved = true;
        }

        if (civic != null)
        {
            if (report.overspeedObserved) civic.overspeedObserved = true;
            if (report.ranStopSignObserved) civic.ranStopSignObserved = true;
            if (report.ranRedObserved) civic.ranRedObserved = true;
            if (report.yellowUnsafeObserved) civic.yellowUnsafeObserved = true;
            if (report.yellowInIntersectionObserved) civic.yellowInIntersectionObserved = true;
        }

        if (report.overspeedObserved || report.ranStopSignObserved || report.ranRedObserved || report.yellowUnsafeObserved || report.yellowInIntersectionObserved)
        {
            lastReports.Add(report);
            BeginChase(report);
        }
        return report;
    }

    public float ScoreYellowSafeStop(GameObject vehicle, StopLightZones light)
    {
        float speed = TrafficControlObserve.SpeedMs(vehicle);
        float dist = light != null ? Vector3.Distance(vehicle.transform.position, light.transform.position) : 10f;
        float stopNeed = speed * speed / (2f * 6.5f);
        float safe = dist > stopNeed + 1.5f ? 1f : Mathf.Clamp01(dist / Mathf.Max(0.1f, stopNeed));
        if (threatWarden != null)
        {
            threatWarden.SetLevels("Traffic", safe > 0.55f ? ThreatAlertLevel.Advisory : ThreatAlertLevel.Elevated,
                safe > 0.55f ? ThreatLevel.LocalizedHazard : ThreatLevel.ActiveThreat, 1f - safe, 1f - safe);
        }
        if (trafficWarden != null)
            trafficWarden.yellowSafeStopScore01 = safe;
        return safe;
    }

    void BindNearbyExits(float t)
    {
        var exits = FindObjectsByType<TrafficExitVolume>(FindObjectsSortMode.None);
        var zones = FindObjectsByType<SpeedZone>(FindObjectsSortMode.None);
        for (int z = 0; z < zones.Length; z++)
        {
            var zone = zones[z];
            if (zone == null) continue;
            if (zone.exits == null)
                zone.exits = new List<TrafficExitVolume>();
            for (int e = 0; e < exits.Length; e++)
            {
                var exit = exits[e];
                if (exit == null || zone.exits.Contains(exit)) continue;
                if (zone.zone.Contains(exit.transform.position, t) || exit.Contains(zone.transform.position, t))
                    zone.exits.Add(exit);
            }
        }

        var stops = FindObjectsByType<StopSignZone>(FindObjectsSortMode.None);
        for (int s = 0; s < stops.Length; s++)
        {
            var stop = stops[s];
            if (stop == null) continue;
            if (stop.exits == null)
                stop.exits = new List<TrafficExitVolume>();
            Bounds4 zone = stop.CurrentZone();
            for (int e = 0; e < exits.Length; e++)
            {
                var exit = exits[e];
                if (exit == null || stop.exits.Contains(exit)) continue;
                if (zone.Contains(exit.transform.position, t) || exit.Contains(stop.transform.position, t))
                {
                    stop.exits.Add(exit);
                    stop.clearlyMarkedExit = true;
                }
            }
        }
    }

    void ApplySignsAndHints()
    {
        var signs = FindObjectsByType<SignStopPotential>(FindObjectsSortMode.None);
        var agents = TravelAgentRegistry.All;
        for (int a = 0; a < agents.Count; a++)
        {
            var ta = agents[a];
            if (ta == null) continue;
            ta.travelSpeedScale = 1f;
            for (int s = 0; s < signs.Length; s++)
                signs[s]?.TryApply(ta);
        }
    }

    void ApplyLightHints(GameObject vehicle, StopLightZones light, LightCheckResult check)
    {
        var ta = vehicle != null ? vehicle.GetComponent<TravelAgent>() : null;
        if (ta == null || light == null) return;
        ta.trafficLightColor = check.color;
        ta.yellowSafeStop01 = light.yellowSafeStopScore01;
        var zone = light.ZoneForPhase(light.lights != null ? light.lights.Phase : TrafficSignalPhase.AllRed);
        ta.zoneSpeedLimitMs = zone != null ? zone.speedLimitMs : ta.zoneSpeedLimitMs;
        if (check.color == "red")
        {
            ta.travelSpeedScale = 0f;
            ta.holdUntilUnscaledTime = Time.unscaledTime + 0.4f;
            ta.intersectionYield01 = 1f;
        }
        else if (check.color == "yellow" && light.yellowSafeStopScore01 >= 0.55f)
        {
            ta.travelSpeedScale = Mathf.Min(ta.travelSpeedScale, 0.15f);
            ta.intersectionYield01 = 0.8f;
        }
        else if (check.color == "green")
        {
            ta.intersectionYield01 = 0f;
        }
    }

    void BeginChase(TrafficViolationReport report)
    {
        if (report == null || report.vehicle == null) return;
        var card = JusticeCard.Generate(JusticeAction.Arrest, report.vehicle);
        card.observeMarginM = 18f;
        var trafficCard = TrafficJusticeCard.Generate(report.vehicle);
        trafficCard.observeMarginM = 18f;
        var pullOver = CopPullOverCard.Generate(report.vehicle.transform.position);
        if (justiceActor != null)
        {
            justiceActor.SendMessage("OnJusticeChase", card, SendMessageOptions.DontRequireReceiver);
            justiceActor.SendMessage("OnJusticeChase", trafficCard, SendMessageOptions.DontRequireReceiver);
            justiceActor.SendMessage("OnCopPullOver", pullOver, SendMessageOptions.DontRequireReceiver);
        }
        trafficWarden?.BeginPoliceDetail(report.vehicle.transform.position);
    }
}
