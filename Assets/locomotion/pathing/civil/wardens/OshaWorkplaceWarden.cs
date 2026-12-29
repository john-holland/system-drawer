using UnityEngine;

/// <summary>Scores workplace fitness from weather, temperature, lighting, and threat.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/OSHA Workplace Warden")]
public sealed class OshaWorkplaceWarden : MonoBehaviour
{
    public ThreatWarden threatWarden;
    [Range(0f, 1f)] public float weather01 = 0.8f;
    public float temperatureC = 21f;
    [Range(0f, 1f)] public float lighting01 = 0.75f;
    public float minTempC = 16f;
    public float maxTempC = 27f;
    [Range(0f, 1f)] public float lastScore01 = 1f;
    public bool lastAccepted = true;

    void Awake()
    {
        if (threatWarden == null)
            threatWarden = GetComponent<ThreatWarden>() ?? ThreatWarden.Instance;
    }

    public float Score()
    {
        float temp01 = 1f;
        if (temperatureC < minTempC)
            temp01 = Mathf.Clamp01(1f - (minTempC - temperatureC) / 12f);
        else if (temperatureC > maxTempC)
            temp01 = Mathf.Clamp01(1f - (temperatureC - maxTempC) / 12f);
        float threat01 = 1f;
        if (threatWarden != null && threatWarden.lastKind != ThreatKind.Generic)
            threat01 = 0.35f;
        lastScore01 = Mathf.Clamp01(weather01 * 0.25f + temp01 * 0.3f + lighting01 * 0.25f + threat01 * 0.2f);
        lastAccepted = lastScore01 >= 0.45f;
        return lastScore01;
    }

    public bool AcceptsWorkplace()
    {
        Score();
        return lastAccepted;
    }
}
