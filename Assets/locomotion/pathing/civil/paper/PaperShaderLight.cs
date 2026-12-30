using System;
using UnityEngine;

[Serializable]
public struct PaperLightSample
{
    public float luminance;
    public Vector3 direction;
}

/// <summary>Base light for a paper shader texture range. Subclasses override Sample.</summary>
[Serializable]
public class PaperShaderLight
{
    public AnimationCurve luminance = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    public Vector3 directionality;
    public Vector3 worldPosition;

    public virtual PaperLightSample Sample(float narrativeSeconds, Vector3 worldPosition)
    {
        return new PaperLightSample
        {
            luminance = EvaluateLuminance(narrativeSeconds),
            direction = directionality
        };
    }

    protected float EvaluateLuminance(float narrativeSeconds)
    {
        if (luminance == null || luminance.length == 0)
            return 1f;
        return Mathf.Max(0f, luminance.Evaluate(narrativeSeconds));
    }
}

[Serializable]
public sealed class PaperDirectionalLight : PaperShaderLight
{
    public override PaperLightSample Sample(float narrativeSeconds, Vector3 worldPosition)
    {
        return new PaperLightSample
        {
            luminance = EvaluateLuminance(narrativeSeconds),
            direction = directionality
        };
    }
}

[Serializable]
public class PaperPointLight : PaperShaderLight
{
    public float rangeMeters = 8f;

    public override PaperLightSample Sample(float narrativeSeconds, Vector3 paperPoint)
    {
        Vector3 delta = paperPoint - worldPosition;
        float distance = delta.magnitude;
        Vector3 direction = distance > 1e-5f ? delta / distance : directionality;
        float falloff = rangeMeters <= 0.01f ? 1f : Mathf.Clamp01(1f - distance / rangeMeters);
        return new PaperLightSample
        {
            luminance = EvaluateLuminance(narrativeSeconds) * falloff,
            direction = direction
        };
    }
}

[Serializable]
public sealed class PaperSpotLight : PaperPointLight
{
    public float spotAngleDegrees = 35f;
    public Vector3 spotForward = Vector3.forward;

    public override PaperLightSample Sample(float narrativeSeconds, Vector3 paperPoint)
    {
        PaperLightSample sample = base.Sample(narrativeSeconds, paperPoint);
        Vector3 forward = spotForward.sqrMagnitude > 1e-6f ? spotForward.normalized : Vector3.forward;
        Vector3 toPaper = sample.direction.sqrMagnitude > 1e-6f ? sample.direction.normalized : forward;
        float angle = Vector3.Angle(forward, toPaper);
        if (angle > spotAngleDegrees)
            sample.luminance = 0f;
        return sample;
    }
}

[Serializable]
public sealed class PaperShaderTextureRange
{
    public Texture texture;
    public float startNarrativeTime;
    public float endNarrativeTime;
    public AnimationCurve opacity = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    public PaperShaderLight light = new PaperDirectionalLight();

    public bool Contains(float narrativeSeconds)
    {
        return narrativeSeconds + 0.0001f >= startNarrativeTime && narrativeSeconds - 0.0001f <= endNarrativeTime;
    }

    public float SampleOpacity(float narrativeSeconds)
    {
        if (opacity == null || opacity.length == 0)
            return 1f;
        return Mathf.Clamp01(opacity.Evaluate(narrativeSeconds));
    }
}
