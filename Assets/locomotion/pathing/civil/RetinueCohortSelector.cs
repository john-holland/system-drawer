using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class RetinueCohortQuery
{
    public string prompt = "";
    public Vector3 origin;
    public float searchRadius = 80f;
    public bool includeOutOfRange;
    public AnimationCurve mergeGradient = AnimationCurve.Linear(0f, 1f, 1f, 0.15f);
    public int seed = 1;
}

[Serializable]
public sealed class RetinueCohortCandidate
{
    public string retinueId;
    public string personaKey;
    public string role;
    public string venueId;
    public string companyId;
    public string sentence;
    public Vector3 world;
    public float distance;
    public float promptRank;
    public bool inRange = true;
    public bool included = true;
    public int peckingOrder = 20;
}

/// <summary>Location-prompt random cohort selection from nearby companies, venues, and building staff.</summary>
public static class RetinueCohortSelector
{
    public static List<RetinueCohortCandidate> Collect(RetinueCohortQuery query, IList<RetinueCohortCandidate> extra = null)
    {
        var list = new List<RetinueCohortCandidate>();
        if (query == null)
            query = new RetinueCohortQuery();
        CollectCompanies(query, list);
        CollectBuildings(query, list);
        CollectVenues(query, list);
        if (extra != null)
        {
            for (int i = 0; i < extra.Count; i++)
            {
                if (extra[i] != null)
                    list.Add(Clone(extra[i]));
            }
        }
        Score(query, list);
        return list;
    }

    public static List<RetinueCohortCandidate> Select(RetinueCohortQuery query, int count, IList<RetinueCohortCandidate> extra = null)
    {
        var ranked = Collect(query, extra);
        var pool = new List<RetinueCohortCandidate>();
        for (int i = 0; i < ranked.Count; i++)
        {
            RetinueCohortCandidate c = ranked[i];
            if (c == null || !c.included)
                continue;
            if (!c.inRange && (query == null || !query.includeOutOfRange))
                continue;
            pool.Add(c);
        }
        pool.Sort((a, b) => b.promptRank.CompareTo(a.promptRank));
        int take = Mathf.Clamp(count, 0, pool.Count);
        var rng = new System.Random(query != null ? query.seed : 1);
        var picked = new List<RetinueCohortCandidate>();
        var remaining = new List<RetinueCohortCandidate>(pool);
        for (int n = 0; n < take && remaining.Count > 0; n++)
        {
            int window = Mathf.Min(remaining.Count, Mathf.Max(1, remaining.Count / 2 + 1));
            int idx = rng.Next(window);
            picked.Add(remaining[idx]);
            remaining.RemoveAt(idx);
        }
        return picked;
    }

    public static int FillCompany(CompanyRegistration company, string prompt, int count = 4, IList<RetinueCohortCandidate> extra = null)
    {
        if (company == null || string.IsNullOrEmpty(prompt))
            return 0;
        var query = new RetinueCohortQuery
        {
            prompt = prompt,
            origin = company.transform.position,
            searchRadius = 80f,
            includeOutOfRange = false,
            seed = prompt.GetHashCode()
        };
        var picked = Select(query, count, extra);
        int hired = 0;
        for (int i = 0; i < picked.Count; i++)
        {
            RetinueCohortCandidate c = picked[i];
            string key = !string.IsNullOrEmpty(c.personaKey) ? c.personaKey : c.retinueId;
            if (string.IsNullOrEmpty(key))
                continue;
            if (company.TryHire(key, string.IsNullOrEmpty(c.role) ? "staff" : c.role, c.peckingOrder > 0 ? c.peckingOrder : 20))
                hired++;
        }
        return hired;
    }

    static void CollectCompanies(RetinueCohortQuery query, List<RetinueCohortCandidate> list)
    {
        CompanyRegistration[] companies = UnityEngine.Object.FindObjectsByType<CompanyRegistration>(FindObjectsSortMode.None);
        for (int i = 0; i < companies.Length; i++)
        {
            CompanyRegistration company = companies[i];
            if (company == null || company.staff == null)
                continue;
            for (int s = 0; s < company.staff.Count; s++)
            {
                RetinuePeckingEntry entry = company.staff[s];
                if (entry == null)
                    continue;
                list.Add(FromEntry(entry, company.companyId, company.companyId, company.transform.position, query));
            }
        }
    }

    static void CollectBuildings(RetinueCohortQuery query, List<RetinueCohortCandidate> list)
    {
        BuildingRagdoll[] buildings = UnityEngine.Object.FindObjectsByType<BuildingRagdoll>(FindObjectsSortMode.None);
        for (int i = 0; i < buildings.Length; i++)
        {
            BuildingRagdoll building = buildings[i];
            if (building == null || building.staff == null)
                continue;
            string venueId = string.IsNullOrEmpty(building.buildingStableId) ? building.gameObject.name : building.buildingStableId;
            for (int s = 0; s < building.staff.Count; s++)
            {
                RetinuePeckingEntry entry = building.staff[s];
                if (entry == null)
                    continue;
                list.Add(FromEntry(entry, venueId, venueId, building.transform.position, query));
            }
        }
    }

    static void CollectVenues(RetinueCohortQuery query, List<RetinueCohortCandidate> list)
    {
        PersonaDayManager day = PersonaDayManager.Instance;
        if (day == null || day.lattice == null || day.lattice.venues == null)
            return;
        for (int i = 0; i < day.lattice.venues.Count; i++)
        {
            CivilVenueNode venue = day.lattice.venues[i];
            if (venue == null || venue.retinue == null)
                continue;
            for (int s = 0; s < venue.retinue.Count; s++)
            {
                RetinuePeckingEntry entry = venue.retinue[s];
                if (entry == null)
                    continue;
                list.Add(FromEntry(entry, venue.stableId, venue.stableId, venue.WorldPosition, query));
            }
        }
    }

    static RetinueCohortCandidate FromEntry(RetinuePeckingEntry entry, string venueId, string companyId, Vector3 world, RetinueCohortQuery query)
    {
        string sentence = (entry.role ?? "") + " " + (entry.personaKey ?? "") + " " + (entry.agencyAffinity ?? "");
        float distance = Vector3.Distance(query.origin, world);
        return new RetinueCohortCandidate
        {
            retinueId = entry.personaKey,
            personaKey = entry.personaKey,
            role = entry.role,
            venueId = venueId,
            companyId = companyId,
            sentence = sentence.Trim(),
            world = world,
            distance = distance,
            inRange = distance <= query.searchRadius,
            included = true,
            peckingOrder = entry.peckingOrder
        };
    }

    static void Score(RetinueCohortQuery query, List<RetinueCohortCandidate> list)
    {
        var search = new LocationPromptSearch();
        var extra = new List<LocationPromptHit>();
        for (int i = 0; i < list.Count; i++)
        {
            RetinueCohortCandidate c = list[i];
            extra.Add(new LocationPromptHit
            {
                sentence = c.sentence,
                subject = c.role,
                action = c.personaKey,
                world = c.world
            });
        }
        var hits = search.Search(query.prompt ?? "", query.origin, 0f, LocationPromptMode.Either, extra);
        for (int i = 0; i < list.Count; i++)
        {
            RetinueCohortCandidate c = list[i];
            c.distance = Vector3.Distance(query.origin, c.world);
            c.inRange = c.distance <= query.searchRadius;
            float rank = 0f;
            for (int h = 0; h < hits.Count; h++)
            {
                if (hits[h] != null && string.Equals(hits[h].sentence, c.sentence, StringComparison.Ordinal))
                {
                    rank = hits[h].rank;
                    break;
                }
            }
            if (!c.inRange)
            {
                if (!query.includeOutOfRange)
                    rank = float.NegativeInfinity;
                else
                {
                    float t = query.searchRadius > 0.01f ? Mathf.Clamp01((c.distance - query.searchRadius) / query.searchRadius) : 1f;
                    float merge = query.mergeGradient != null ? query.mergeGradient.Evaluate(t) : 0.15f;
                    rank *= merge;
                }
            }
            c.promptRank = rank;
        }
        list.Sort((a, b) => b.promptRank.CompareTo(a.promptRank));
    }

    static RetinueCohortCandidate Clone(RetinueCohortCandidate src)
    {
        return new RetinueCohortCandidate
        {
            retinueId = src.retinueId,
            personaKey = src.personaKey,
            role = src.role,
            venueId = src.venueId,
            companyId = src.companyId,
            sentence = src.sentence,
            world = src.world,
            distance = src.distance,
            promptRank = src.promptRank,
            inRange = src.inRange,
            included = src.included,
            peckingOrder = src.peckingOrder
        };
    }
}
