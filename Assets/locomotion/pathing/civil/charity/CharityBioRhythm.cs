using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Locomotion.Narrative;
using UnityEngine;

/// <summary>Charity hours, student/cohort staffing, calendar association, and SG4D consumption filter.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Charity Bio Rhythm")]
public sealed class CharityBioRhythm : MonoBehaviour
{
    public CharityCompany charity;
    public CharityTravelAgent travel;
    public NarrativeCalendarAsset calendar;
    [CronExpr] public string hoursCron = "* 10-16 * * *";
    [Range(0f, 1f)] public float sessionOpen01;
    public string lastPrompt;
    public List<string> associatedActors = new List<string>();
    public List<string> sg4dAllowedActors = new List<string>();
    public int openHour = 10;
    public int closeHour = 16;

    void Awake()
    {
        if (charity == null)
            charity = GetComponent<CharityCompany>() ?? GetComponentInParent<CharityCompany>();
        if (travel == null)
            travel = GetComponent<CharityTravelAgent>() ?? gameObject.AddComponent<CharityTravelAgent>();
        travel.charity = charity;
    }

    public void Tick(DateTime utcNow)
    {
        sessionOpen01 = CronDue.IsActiveSchedule(hoursCron, utcNow) ? 0.9f : 0.1f;
    }

    public void ApplyPrompt(string prompt)
    {
        lastPrompt = prompt ?? "";
        ParseHours(lastPrompt);
        hoursCron = "* " + openHour + "-" + closeHour + " * * *";
        if (charity == null)
            charity = GetComponent<CharityCompany>() ?? gameObject.AddComponent<CharityCompany>();
        charity.Ensure();
        if (ContainsStaffing(lastPrompt))
        {
            charity.staffingPrompt = ExtractStaffing(lastPrompt);
            charity.company.staffingPrompt = charity.staffingPrompt;
            charity.company.FillStaffFromCohort();
        }
        AssociateActors();
        FilterSg4dToAssociated();
    }

    public List<string> FilterSg4dConsumption(IList<string> actorKeys, DateTime utcNow)
    {
        var kept = new List<string>();
        bool window = CronDue.IsActiveSchedule(hoursCron, utcNow);
        if (actorKeys == null)
            return kept;
        for (int i = 0; i < actorKeys.Count; i++)
        {
            string key = actorKeys[i];
            if (string.IsNullOrEmpty(key))
                continue;
            if (!window || sg4dAllowedActors.Count == 0 || ContainsActor(sg4dAllowedActors, key))
                kept.Add(key);
        }
        return kept;
    }

    void ParseHours(string prompt)
    {
        openHour = 10;
        closeHour = 16;
        if (string.IsNullOrEmpty(prompt))
            return;
        Match m = Regex.Match(prompt, @"(\d{1,2})\s*(am|pm)?\s*to\s*(\d{1,2})\s*(am|pm)?", RegexOptions.IgnoreCase);
        if (!m.Success)
            return;
        openHour = ToHour24(m.Groups[1].Value, m.Groups[2].Value, 10);
        closeHour = ToHour24(m.Groups[3].Value, m.Groups[4].Value, 16);
        if (closeHour <= openHour)
            closeHour = openHour + 6;
    }

    static int ToHour24(string hourText, string ampm, int fallback)
    {
        if (!int.TryParse(hourText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hour))
            return fallback;
        string ap = (ampm ?? "").ToLowerInvariant();
        if (ap == "pm" && hour < 12)
            hour += 12;
        if (ap == "am" && hour == 12)
            hour = 0;
        if (string.IsNullOrEmpty(ap) && hour <= 7)
            hour += 12;
        return Mathf.Clamp(hour, 0, 23);
    }

    static bool ContainsStaffing(string prompt)
    {
        if (string.IsNullOrEmpty(prompt))
            return false;
        string p = prompt.ToLowerInvariant();
        return p.Contains("staff") || p.Contains("student") || p.Contains("volunteer");
    }

    static string ExtractStaffing(string prompt)
    {
        int idx = prompt.IndexOf("staff", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
            return prompt.Substring(idx).Trim();
        return prompt;
    }

    void AssociateActors()
    {
        associatedActors.Clear();
        if (charity == null || charity.company == null || charity.company.staff == null)
            return;
        for (int i = 0; i < charity.company.staff.Count; i++)
        {
            RetinuePeckingEntry s = charity.company.staff[i];
            if (s == null || string.IsNullOrEmpty(s.personaKey))
                continue;
            associatedActors.Add(s.personaKey);
            if (calendar != null)
            {
                if (calendar.events == null)
                    calendar.events = new List<NarrativeCalendarEvent>();
                calendar.events.Add(new NarrativeCalendarEvent
                {
                    title = "charity-call-" + s.personaKey,
                    notes = lastPrompt,
                    durationSeconds = Math.Max(1, (closeHour - openHour) * 3600),
                    tags = new List<string> { "charity", s.personaKey }
                });
            }
        }
    }

    void FilterSg4dToAssociated()
    {
        sg4dAllowedActors.Clear();
        sg4dAllowedActors.AddRange(associatedActors);
    }

    static bool ContainsActor(List<string> list, string key)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], key, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
