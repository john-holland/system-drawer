using System.Collections.Generic;
using UnityEngine;

/// <summary>Case trip. Investigate steps are shared; CaseCard steps stay exclusive to this agent.</summary>
[AddComponentMenu("Locomotion/Travel/Case Travel Agent")]
public sealed class CaseTravelAgent : TravelAgent
{
    public CaseFile caseFile;
    public string caseId = "case";
    public Vector3 sceneWorld;
    public GameObject civilian;
    public List<GoodSection> prebakedSteps = new List<GoodSection>();

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        prebakedSteps.AddRange(InvestigateStepCatalog.BuildInvestigate(sceneWorld, caseFile));
        prebakedSteps.AddRange(InvestigateStepCatalog.BuildCaseExclusive(caseId, caseFile, civilian));
        return prebakedSteps;
    }
}
