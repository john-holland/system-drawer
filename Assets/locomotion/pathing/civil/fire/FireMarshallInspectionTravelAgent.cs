using System.Collections.Generic;
using UnityEngine;

/// <summary>Prebakes the marshall trip: dispatch route steps plus inspection prompt and visibility steps.</summary>
[AddComponentMenu("Locomotion/Travel/Fire Marshall Inspection Travel Agent")]
public sealed class FireMarshallInspectionTravelAgent : TravelAgent
{
    public FireMarshallInspectionCard inspection;
    public List<FireEgressDefinition> egress = new List<FireEgressDefinition>();
    public bool occupantRefused;
    public bool activeFlame;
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
        AppendJusticeSteps();
        return prebakedSteps;
    }

    void AppendJusticeSteps()
    {
        GameObject building = inspection != null ? inspection.building : null;
        if (activeFlame)
            prebakedSteps.Add(FireMarshallJusticeCard.Generate(FireMarshallJusticeMode.StopFire, building));
        bool blocked = false;
        if (egress != null)
        {
            for (int i = 0; i < egress.Count; i++)
            {
                if (egress[i] != null && !egress[i].IsClear)
                    blocked = true;
            }
        }
        if (blocked)
        {
            prebakedSteps.Add(FireMarshallJusticeCard.Generate(FireMarshallJusticeMode.Yell, building));
            var confiscate = FireMarshallJusticeCard.Generate(FireMarshallJusticeMode.Confiscate, building);
            if (inspection != null)
            {
                confiscate.fineAmount = inspection.fineAmount;
                confiscate.formId = inspection.formId;
            }
            prebakedSteps.Add(confiscate);
        }
        if (inspection != null && inspection.promptSelections != null && inspection.promptSelections.Count > 0 && !blocked && !activeFlame)
        {
            var convince = FireMarshallJusticeCard.Generate(FireMarshallJusticeMode.Convince, building);
            convince.promptSelection = inspection.promptSelections[0];
            prebakedSteps.Add(convince);
        }
        if (occupantRefused)
            prebakedSteps.Add(FireMarshallJusticeCard.Generate(FireMarshallJusticeMode.Subdue, building));
    }
}
