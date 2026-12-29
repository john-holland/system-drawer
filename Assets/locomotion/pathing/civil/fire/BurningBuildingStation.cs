using System;
using System.Collections.Generic;
using UnityEngine;

public enum BurningBuildingPost
{
    Attack = 0,
    Search = 1,
    Ladder = 2,
    Hydrant = 3,
    Egress = 4
}

[Serializable]
public sealed class BurningBuildingStationSlot
{
    public string stationId;
    public BurningBuildingPost post;
    public Vector3 worldPosition;
    public string assignedPersonaKey;
}

/// <summary>Named posts created on a burning building when FireWarden scores it.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Burning Building Station")]
public sealed class BurningBuildingStation : MonoBehaviour
{
    public string incidentId;
    public List<BurningBuildingStationSlot> stations = new List<BurningBuildingStationSlot>();
    public Vector3 victimHintWorld;
    public string victimPersonaKey;
    public bool hasVictimHint;

    public static BurningBuildingStation EnsureOn(GameObject building)
    {
        if (building == null)
            return null;
        var station = building.GetComponent<BurningBuildingStation>() ?? building.AddComponent<BurningBuildingStation>();
        station.EnsureDefaultStations();
        return station;
    }

    public void EnsureDefaultStations()
    {
        if (stations.Count > 0)
            return;
        Vector3 origin = transform.position;
        Add("attack", BurningBuildingPost.Attack, origin + transform.forward * 4f);
        Add("search", BurningBuildingPost.Search, origin + transform.right * 3f);
        Add("ladder", BurningBuildingPost.Ladder, origin - transform.forward * 5f);
        Add("hydrant", BurningBuildingPost.Hydrant, origin - transform.right * 6f);
        Add("egress", BurningBuildingPost.Egress, origin + transform.forward * -2f + Vector3.up * 0.1f);
        if (string.IsNullOrEmpty(incidentId))
            incidentId = gameObject.name;
    }

    void Add(string id, BurningBuildingPost post, Vector3 world)
    {
        stations.Add(new BurningBuildingStationSlot
        {
            stationId = id,
            post = post,
            worldPosition = world
        });
    }

    public BurningBuildingStationSlot Assign(string personaKey)
    {
        EnsureDefaultStations();
        for (int i = 0; i < stations.Count; i++)
        {
            if (string.IsNullOrEmpty(stations[i].assignedPersonaKey))
            {
                stations[i].assignedPersonaKey = personaKey;
                return stations[i];
            }
        }
        return stations.Count > 0 ? stations[0] : null;
    }

    public void RegisterVictimHint(string personaKey, Vector3 worldPos)
    {
        victimPersonaKey = personaKey;
        victimHintWorld = worldPos;
        hasVictimHint = true;
    }
}
