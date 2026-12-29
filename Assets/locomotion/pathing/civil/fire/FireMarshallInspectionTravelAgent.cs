using System.Collections.Generic;
using UnityEngine;

/// <summary>Prebakes the marshall trip: dispatch route steps plus inspection prompt and visibility steps.</summary>
[AddComponentMenu("Locomotion/Travel/Fire Marshall Inspection Travel Agent")]
public sealed class FireMarshallInspectionTravelAgent : TravelAgent
{
    public FireMarshallInspectionCard inspection;
    public List<GoodSection> prebakedSteps = new List<GoodSection>();

    public List<GoodSection> Prebake(DispatchRequest request)
    {
        prebakedSteps.Clear();
        if (request == null)
            request = new DispatchRequest { kind = "fire_marshall_inspect", worldTarget = inspection != null ? inspection.goalWorld : Vector3.zero };
        prebakedSteps.Add(DispatchRequestRouteCard.Generate(request));
        if (inspection == null)
            inspection = FireMarshallInspectionCard.Generate(null);
        prebakedSteps.Add(inspection);
        for (int i = 0; i < inspection.promptSelections.Count; i++)
        {
            prebakedSteps.Add(new FireMarshallInspectionCard
            {
                building = inspection.building,
                formId = inspection.formId,
                fineAmount = inspection.fineAmount,
                sectionName = "fire_marshall_prompt",
                description = inspection.promptSelections[i],
                isTravelAgentGoal = true,
                isCivilGoal = true
            });
        }
        for (int i = 0; i < inspection.visibilityFlags.Count; i++)
        {
            prebakedSteps.Add(new FireMarshallInspectionCard
            {
                building = inspection.building,
                sectionName = "fire_marshall_visibility",
                description = inspection.visibilityFlags[i],
                isTravelAgentGoal = true,
                isCivilGoal = true
            });
        }
        return prebakedSteps;
    }
}
