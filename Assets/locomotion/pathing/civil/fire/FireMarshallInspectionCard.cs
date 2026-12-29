using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FireMarshallInspectionCard : TravelAgentCard
{
    public GameObject building;
    public List<string> promptSelections = new List<string>();
    public List<string> visibilityFlags = new List<string>();
    public List<string> egressIds = new List<string>();
    public float fineAmount;
    public string formId;

    public static FireMarshallInspectionCard Generate(GameObject building)
    {
        var card = new FireMarshallInspectionCard
        {
            building = building,
            sectionName = "fire_marshall_inspection",
            description = "inspection",
            isTravelAgentGoal = true,
            isCivilGoal = true,
            goalWorld = building != null ? building.transform.position : Vector3.zero,
            goalTarget = building
        };
        card.egressIds.Add(FireMarshallRoles.EgressMain);
        card.egressIds.Add(FireMarshallRoles.EgressFire);
        return card;
    }
}
