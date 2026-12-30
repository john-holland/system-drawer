using System;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Judge Bio Rhythm")]
public sealed class JudgeBioRhythm : MonoBehaviour
{
    public CourtSystemBioRhythm court;
    public Transform chambers;
    public Transform officeChair;
    [Range(0f, 1f)] public float deliberation01 = 0.4f;

    void Awake()
    {
        if (court == null)
            court = GetComponent<CourtSystemBioRhythm>() ?? GetComponentInParent<CourtSystemBioRhythm>();
    }

    public void Tick(DateTime utcNow)
    {
        if (court != null)
            deliberation01 = court.sessionOpen01;
    }
}

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Bailiff Bio Rhythm")]
public sealed class BailiffBioRhythm : MonoBehaviour
{
    public CourtSystemBioRhythm court;
    public BailiffMode mode = BailiffMode.Stand;
    [Range(0f, 1f)] public float attend01 = 0.5f;

    void Awake()
    {
        if (court == null)
            court = GetComponent<CourtSystemBioRhythm>() ?? GetComponentInParent<CourtSystemBioRhythm>();
    }

    public void Tick(DateTime utcNow)
    {
        attend01 = court != null ? court.sessionOpen01 : 0.2f;
        mode = attend01 > 0.5f ? BailiffMode.AttendJudge : BailiffMode.Stand;
    }
}

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Stenographer Bio Rhythm")]
public sealed class StenographerBioRhythm : MonoBehaviour
{
    public CourtSystemBioRhythm court;
    [Range(0f, 1f)] public float record01 = 0.3f;

    public void Tick(DateTime utcNow)
    {
        record01 = court != null ? court.sessionOpen01 : 0.1f;
    }
}
