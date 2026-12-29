using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Lawyer hours, biological needs, and optional eat/work venue search.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Lawyer Bio Rhythm")]
public sealed class LawyerBioRhythm : MonoBehaviour
{
    public CourtSystemBioRhythm court;
    public List<ParalegalCard> paralegals = new List<ParalegalCard>();
    public List<string> assignedWork = new List<string>();
    [Range(0f, 1f)] public float sessionOpen01;
    [CronExpr] public string hoursCron = "* 8-18 * * 1-5";
    public bool followCourtHours;
    public LocationPromptSearch search = new LocationPromptSearch();
    public OshaWorkplaceWarden osha;
    public string eatPrompt = "restaurant";
    public string workPrompt = "cafe coffee library coworking";
    public LocationPromptHit lastEatHit;
    public LocationPromptHit lastWorkHit;
    public bool needsFood;
    public bool needsBathroom;
    public Transform bathroom;
    public Transform kitchen;

    void Awake()
    {
        if (court == null)
            court = GetComponent<CourtSystemBioRhythm>() ?? GetComponentInParent<CourtSystemBioRhythm>();
        if (osha == null)
            osha = GetComponent<OshaWorkplaceWarden>() ?? GetComponentInParent<OshaWorkplaceWarden>();
        if (search == null)
            search = new LocationPromptSearch();
    }

    public void Tick(DateTime utcNow)
    {
        bool open = CronDue.IsActiveSchedule(hoursCron, utcNow);
        sessionOpen01 = open ? 0.85f : 0.15f;
        if (followCourtHours && court != null)
        {
            court.Tick(utcNow);
            sessionOpen01 = court.sessionOpen01;
        }
        assignedWork.Clear();
        if (sessionOpen01 < 0.4f)
            return;
        lastEatHit = FindVenue(eatPrompt, utcNow);
        lastWorkHit = FindWorkVenue(utcNow);
        for (int i = 0; i < paralegals.Count; i++)
        {
            if (paralegals[i] != null)
                assignedWork.Add(paralegals[i].personaKey + ":filing");
        }
    }

    public LocationPromptHit FindVenue(string prompt, DateTime utcNow)
    {
        if (search == null)
            search = new LocationPromptSearch();
        return search.SearchBest(prompt, transform.position, (float)utcNow.TimeOfDay.TotalSeconds, LocationPromptMode.Either);
    }

    public LocationPromptHit FindWorkVenue(DateTime utcNow)
    {
        LocationPromptHit hit = FindVenue(workPrompt, utcNow);
        if (hit == null)
            return null;
        if (osha != null && !osha.AcceptsWorkplace())
            return null;
        return hit;
    }
}
