using System;
using System.Collections.Generic;
using UnityEngine;
using Weather;

public enum PaperHistoryKind
{
    Tear = 0,
    Burn = 1,
    Flake = 2,
    Chunk = 3,
    Cut = 4
}

[Serializable]
public sealed class PaperHistoryEntry
{
    public PaperHistoryKind kind;
    public float narrativeSeconds;
    public List<int> sectionIds = new List<int>();
    public PaperSheet chunk;
    public Vector3 worldPosition;
}

[Serializable]
public sealed class PaperBurnLocation
{
    public Vector3 worldPosition;
    public float narrativeSeconds;
    public float heat;
    public List<int> sectionIds = new List<int>();
}

[Serializable]
public sealed class PaperSectionState
{
    public int sectionId;
    public float strength01 = 1f;
    public bool torn;
    public bool burned;
}

/// <summary>Paper sheet with writing, tear, fold limits, burn, flake, chunk release, and unburn history.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Paper Sheet")]
public sealed class PaperSheet : MonoBehaviour
{
    public PaintCanvas canvas;
    public PenInkDrawingTarget drawing;
    public SdfSealedClothSkin skin;
    public bool requireBacking = true;
    public Collider backingSurface;
    public bool preferAvoidPathing = true;
    public float tearImpulseLimit = 4f;
    public float thicknessM = 0.0001f;
    public bool measureThicknessForFlammability;
    public float ignitionC = 233f;
    public float flakeArea = 0.002f;
    public WeatherPhysicsManifold weatherManifold;
    public PhysicsManifold physicsManifold;
    public WindAdvectionPlantRadialCachingService wind;
    public List<int> bakedSectionIds = new List<int>();
    public List<PaperSectionState> sections = new List<PaperSectionState>();
    public List<PaperHistoryEntry> history = new List<PaperHistoryEntry>();
    public List<PaperBurnLocation> burnLocations = new List<PaperBurnLocation>();
    public List<PaperSheet> releasedChunks = new List<PaperSheet>();
    public List<PaperShaderTextureRange> shaderTextures = new List<PaperShaderTextureRange>();
    public List<Vector3> flakeParticles = new List<Vector3>();
    public float lastOpacity;
    public float lastLuminance;
    public Vector3 lastDirection;
    public Vector3 lastAdvectedVelocity;

    void Awake()
    {
        if (canvas == null)
            canvas = GetComponent<PaintCanvas>() ?? gameObject.AddComponent<PaintCanvas>();
        if (drawing == null)
            drawing = GetComponent<PenInkDrawingTarget>() ?? gameObject.AddComponent<PenInkDrawingTarget>();
        if (skin == null)
            skin = GetComponent<SdfSealedClothSkin>() ?? gameObject.AddComponent<SdfSealedClothSkin>();
        if (weatherManifold == null)
            weatherManifold = FindFirstObjectByType<WeatherPhysicsManifold>();
        if (physicsManifold == null)
            physicsManifold = FindFirstObjectByType<PhysicsManifold>();
        if (wind == null)
            wind = FindFirstObjectByType<WindAdvectionPlantRadialCachingService>();
        drawing.canvas = canvas;
    }

    public void AssignBakedSections(IList<int> ids)
    {
        bakedSectionIds.Clear();
        sections.Clear();
        if (ids == null)
            return;
        for (int i = 0; i < ids.Count; i++)
        {
            bakedSectionIds.Add(ids[i]);
            sections.Add(new PaperSectionState { sectionId = ids[i] });
        }
    }

    public bool AcceptWriting(bool hasBacking)
    {
        if (!requireBacking)
            return true;
        return hasBacking || backingSurface != null;
    }

    public bool Tear(float narrativeSeconds, IList<int> sectionIds, float pressure = 1f, float muddle = 0.5f)
    {
        if (skin != null)
            skin.ApplyMuddle(pressure, muddle, transform.position, transform.up);
        var entry = new PaperHistoryEntry
        {
            kind = PaperHistoryKind.Tear,
            narrativeSeconds = narrativeSeconds,
            worldPosition = transform.position
        };
        MarkSections(sectionIds, torn: true, burned: false, entry.sectionIds);
        history.Add(entry);
        return entry.sectionIds.Count > 0;
    }

    public bool PathThroughOrImpulse(float narrativeSeconds, float impulse)
    {
        if (impulse < tearImpulseLimit && preferAvoidPathing)
            return false;
        var ids = new List<int>(bakedSectionIds);
        return Tear(narrativeSeconds, ids, Mathf.Max(1f, impulse), 0.5f);
    }

    public bool RestoreLast()
    {
        if (history.Count == 0)
            return false;
        PaperHistoryEntry entry = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        RestoreEntry(entry);
        return true;
    }

    public void Unburn(float restoredSeconds)
    {
        for (int i = history.Count - 1; i >= 0; i--)
        {
            if (history[i].narrativeSeconds + 0.0001f < restoredSeconds)
                continue;
            RestoreEntry(history[i]);
            history.RemoveAt(i);
        }
        for (int i = shaderTextures.Count - 1; i >= 0; i--)
        {
            if (shaderTextures[i] != null && shaderTextures[i].startNarrativeTime + 0.0001f >= restoredSeconds)
                shaderTextures.RemoveAt(i);
        }
        lastOpacity = SampleOpacity(restoredSeconds);
    }

    public void Uncut(float restoredSeconds) => Unburn(restoredSeconds);

    public PaperBurnLocation TryBurn(Vector3 world, float narrativeSeconds)
    {
        SampleManifold(world, out float temperature, out Vector3 velocity, out float density);
        float ignition = ignitionC;
        if (measureThicknessForFlammability)
            ignition += thicknessM * 400000f;
        if (temperature < ignition)
            return null;
        Vector3 advected = velocity;
        if (wind != null)
            advected += wind.SampleWind(world);
        float heat01 = Mathf.Clamp01((temperature - ignition) / 200f);
        advected *= heat01 * Mathf.Max(0.1f, density);
        lastAdvectedVelocity = advected;
        var location = new PaperBurnLocation
        {
            worldPosition = world + advected * 0.05f,
            narrativeSeconds = narrativeSeconds,
            heat = temperature
        };
        int nearest = NearestSection(world);
        if (nearest >= 0)
        {
            location.sectionIds.Add(sections[nearest].sectionId);
            sections[nearest].strength01 *= 0.02f;
            sections[nearest].burned = true;
        }
        burnLocations.Add(location);
        history.Add(new PaperHistoryEntry
        {
            kind = PaperHistoryKind.Burn,
            narrativeSeconds = narrativeSeconds,
            sectionIds = new List<int>(location.sectionIds),
            worldPosition = location.worldPosition
        });
        shaderTextures.Add(new PaperShaderTextureRange
        {
            startNarrativeTime = narrativeSeconds,
            endNarrativeTime = narrativeSeconds + 30f,
            opacity = AnimationCurve.Linear(narrativeSeconds, 0.85f, narrativeSeconds + 30f, 0.2f),
            light = new PaperDirectionalLight { directionality = Vector3.zero }
        });
        ApplyShader(narrativeSeconds, world);
        if (nearest >= 0 && sections[nearest].strength01 < 0.05f)
            ReleaseWeakened(nearest, narrativeSeconds, location.worldPosition, advected);
        return location;
    }

    public void ApplyShader(float narrativeSeconds, Vector3 world)
    {
        lastOpacity = 0f;
        lastLuminance = 0f;
        lastDirection = Vector3.zero;
        for (int i = 0; i < shaderTextures.Count; i++)
        {
            PaperShaderTextureRange range = shaderTextures[i];
            if (range == null || !range.Contains(narrativeSeconds))
                continue;
            lastOpacity = Mathf.Max(lastOpacity, range.SampleOpacity(narrativeSeconds));
            PaperShaderLight light = range.light ?? new PaperDirectionalLight();
            PaperLightSample sample = light.Sample(narrativeSeconds, world);
            lastLuminance = Mathf.Max(lastLuminance, sample.luminance);
            lastDirection = sample.direction;
        }
        if (lastDirection.sqrMagnitude < 1e-8f)
        {
            SampleManifold(world, out _, out Vector3 velocity, out _);
            lastDirection = velocity;
        }
    }

    public float SampleOpacity(float narrativeSeconds)
    {
        float opacity = 0f;
        for (int i = 0; i < shaderTextures.Count; i++)
        {
            if (shaderTextures[i] != null && shaderTextures[i].Contains(narrativeSeconds))
                opacity = Mathf.Max(opacity, shaderTextures[i].SampleOpacity(narrativeSeconds));
        }
        return opacity;
    }

    public float SampleLuminance(float narrativeSeconds, Vector3 world)
    {
        float lum = 0f;
        for (int i = 0; i < shaderTextures.Count; i++)
        {
            PaperShaderTextureRange range = shaderTextures[i];
            if (range == null || !range.Contains(narrativeSeconds) || range.light == null)
                continue;
            lum = Mathf.Max(lum, range.light.Sample(narrativeSeconds, world).luminance);
        }
        return lum;
    }

    void ReleaseWeakened(int sectionIndex, float narrativeSeconds, Vector3 world, Vector3 advected)
    {
        PaperSectionState section = sections[sectionIndex];
        float area = thicknessM * 10f;
        if (area <= flakeArea)
        {
            flakeParticles.Add(world + advected.normalized * 0.1f);
            history.Add(new PaperHistoryEntry
            {
                kind = PaperHistoryKind.Flake,
                narrativeSeconds = narrativeSeconds,
                sectionIds = new List<int> { section.sectionId },
                worldPosition = world
            });
            return;
        }
        var chunkGo = new GameObject(name + "_chunk_" + section.sectionId);
        chunkGo.transform.position = world + advected.normalized * 0.2f;
        var chunk = chunkGo.AddComponent<PaperSheet>();
        chunk.AssignBakedSections(new[] { section.sectionId });
        releasedChunks.Add(chunk);
        history.Add(new PaperHistoryEntry
        {
            kind = PaperHistoryKind.Chunk,
            narrativeSeconds = narrativeSeconds,
            sectionIds = new List<int> { section.sectionId },
            chunk = chunk,
            worldPosition = chunkGo.transform.position
        });
    }

    public void ForceChunkRelease(int sectionId, float narrativeSeconds)
    {
        int index = IndexOfSection(sectionId);
        if (index < 0)
            return;
        float saved = flakeArea;
        flakeArea = 0f;
        ReleaseWeakened(index, narrativeSeconds, transform.position, Vector3.up);
        flakeArea = saved;
    }

    public void ForceFlake(int sectionId, float narrativeSeconds)
    {
        int index = IndexOfSection(sectionId);
        if (index < 0)
            return;
        float savedThickness = thicknessM;
        thicknessM = 0.00001f;
        flakeArea = 1f;
        ReleaseWeakened(index, narrativeSeconds, transform.position, Vector3.up);
        thicknessM = savedThickness;
    }

    void SampleManifold(Vector3 world, out float temperature, out Vector3 velocity, out float density)
    {
        temperature = 20f;
        velocity = Vector3.zero;
        density = 1.2f;
        if (weatherManifold != null)
        {
            ManifoldCellData cell = weatherManifold.GetDataAtPosition(world);
            temperature = cell.temperature;
            velocity = cell.velocity;
            if (cell.density > 0f)
                density = cell.density;
            return;
        }
        if (physicsManifold != null)
        {
            temperature = physicsManifold.GetTemperatureAtPosition(world);
            velocity = physicsManifold.GetVelocityAtPosition(world);
        }
    }

    int NearestSection(Vector3 world)
    {
        if (sections.Count == 0)
            AssignBakedSections(new[] { 0 });
        return 0;
    }

    int IndexOfSection(int sectionId)
    {
        for (int i = 0; i < sections.Count; i++)
        {
            if (sections[i].sectionId == sectionId)
                return i;
        }
        return -1;
    }

    void MarkSections(IList<int> sectionIds, bool torn, bool burned, List<int> recorded)
    {
        if (sections.Count == 0)
            AssignBakedSections(sectionIds);
        if (sectionIds == null)
            return;
        for (int i = 0; i < sectionIds.Count; i++)
        {
            int index = IndexOfSection(sectionIds[i]);
            if (index < 0)
            {
                sections.Add(new PaperSectionState { sectionId = sectionIds[i] });
                index = sections.Count - 1;
            }
            sections[index].torn = torn;
            sections[index].burned = burned || sections[index].burned;
            recorded.Add(sectionIds[i]);
        }
    }

    void RestoreEntry(PaperHistoryEntry entry)
    {
        if (entry == null)
            return;
        for (int i = 0; i < entry.sectionIds.Count; i++)
        {
            int index = IndexOfSection(entry.sectionIds[i]);
            if (index < 0)
                continue;
            sections[index].torn = false;
            sections[index].burned = false;
            sections[index].strength01 = 1f;
        }
        if (entry.chunk != null)
        {
            releasedChunks.Remove(entry.chunk);
            if (entry.chunk.gameObject != null)
                DestroyImmediate(entry.chunk.gameObject);
        }
        if (entry.kind == PaperHistoryKind.Burn)
        {
            for (int i = burnLocations.Count - 1; i >= 0; i--)
            {
                if (Mathf.Abs(burnLocations[i].narrativeSeconds - entry.narrativeSeconds) < 0.0001f)
                    burnLocations.RemoveAt(i);
            }
        }
    }
}
