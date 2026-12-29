using System.Collections.Generic;
using UnityEngine;

/// <summary>Investigation trip. Prebake emits InvestigateCard steps only.</summary>
[AddComponentMenu("Locomotion/Travel/Investigate Travel Agent")]
public sealed class InvestigateTravelAgent : TravelAgent
{
    public CaseFile caseFile;
    public Vector3 sceneWorld;
    public List<GoodSection> prebakedSteps = new List<GoodSection>();

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        prebakedSteps.AddRange(InvestigateStepCatalog.BuildInvestigate(sceneWorld, caseFile));
        return prebakedSteps;
    }
}
