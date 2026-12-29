using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Lawyer hours follow the court, and paralegal work is assigned during the open session.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Lawyer Bio Rhythm")]
public sealed class LawyerBioRhythm : MonoBehaviour
{
    public CourtSystemBioRhythm court;
    public List<ParalegalCard> paralegals = new List<ParalegalCard>();
    public List<string> assignedWork = new List<string>();
    [Range(0f, 1f)] public float sessionOpen01;

    void Awake()
    {
        if (court == null)
            court = GetComponent<CourtSystemBioRhythm>() ?? GetComponentInParent<CourtSystemBioRhythm>();
    }

    public void Tick(DateTime utcNow)
    {
        if (court != null)
        {
            court.Tick(utcNow);
            sessionOpen01 = court.sessionOpen01;
        }
        assignedWork.Clear();
        if (sessionOpen01 < 0.4f)
            return;
        for (int i = 0; i < paralegals.Count; i++)
        {
            if (paralegals[i] != null)
                assignedWork.Add(paralegals[i].personaKey + ":filing");
        }
    }
}
