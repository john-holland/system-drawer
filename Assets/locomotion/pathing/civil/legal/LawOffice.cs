using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class LawOfficeBook
{
    public string bookId;
    public string title;
}

[Serializable]
public sealed class LawOfficeShelf
{
    public string shelfId;
    public List<LawOfficeBook> books = new List<LawOfficeBook>();
}

[Serializable]
public sealed class LawOfficeStation
{
    public string stationId;
    public string role;
    public Transform seat;
}

/// <summary>Law office books, shelves, lawyer and paralegal stations, civic rules, and gathering search.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Law Office")]
public sealed class LawOffice : MonoBehaviour
{
    public List<LawOfficeShelf> shelves = new List<LawOfficeShelf>();
    public List<LawOfficeStation> stations = new List<LawOfficeStation>();
    public List<string> lawList = new List<string>();
    public List<string> civicRuleIds = new List<string>();
    public List<string> promptSearches = new List<string>();
    public List<string> rulePredicates = new List<string>();
    public List<string> conclusions = new List<string>();
    public List<string> importantMarks = new List<string>();
    public CaseFile caseFile;
    public LocationPromptSearch search = new LocationPromptSearch();
    public LawyerBioRhythm bio;

    void Awake()
    {
        EnsureDefaults();
        if (bio == null)
            bio = GetComponent<LawyerBioRhythm>() ?? gameObject.AddComponent<LawyerBioRhythm>();
        if (caseFile == null)
            caseFile = GetComponent<CaseFile>() ?? gameObject.AddComponent<CaseFile>();
    }

    public void EnsureDefaults()
    {
        if (shelves.Count == 0)
        {
            shelves.Add(new LawOfficeShelf
            {
                shelfId = "statutes",
                books = new List<LawOfficeBook> { new LawOfficeBook { bookId = "code", title = "Civic Code" } }
            });
        }
        if (stations.Count == 0)
        {
            stations.Add(new LawOfficeStation { stationId = "lawyer_desk", role = "lawyer" });
            stations.Add(new LawOfficeStation { stationId = "paralegal_desk", role = "paralegal" });
        }
    }

    public void Gather(Vector3 location, float narrativeSeconds)
    {
        conclusions.Clear();
        if (search == null)
            search = new LocationPromptSearch();
        for (int i = 0; i < promptSearches.Count; i++)
        {
            string prompt = promptSearches[i];
            bool important = importantMarks.Contains(prompt);
            var hits = search.Search(prompt, location, narrativeSeconds, important ? LocationPromptMode.Subject : LocationPromptMode.Either);
            if (hits.Count > 0)
                conclusions.Add(hits[0].subject + ":" + hits[0].action);
        }
        for (int i = 0; i < rulePredicates.Count; i++)
            conclusions.Add("predicate:" + rulePredicates[i]);
    }
}

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Case File")]
public sealed class CaseFile : MonoBehaviour
{
    public string caseId = "case";
    public List<string> clues = new List<string>();
    public List<string> evidence = new List<string>();
    public FormDocument form;

    public void AddClue(string clue)
    {
        if (!string.IsNullOrEmpty(clue) && !clues.Contains(clue))
            clues.Add(clue);
        FillForm("clue", clue);
    }

    public void AddEvidence(string item)
    {
        if (!string.IsNullOrEmpty(item) && !evidence.Contains(item))
            evidence.Add(item);
        FillForm("evidence", item);
    }

    void FillForm(string field, string value)
    {
        if (form == null || string.IsNullOrEmpty(value))
            return;
        form.markdown = (form.markdown ?? "") + "\n" + field + ": " + value;
        form.RecordHistory(Time.time);
    }
}
