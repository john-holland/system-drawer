using System.Collections.Generic;
using UnityEngine;

public enum InvestigateStepKind
{
    Travel = 0,
    Scan = 1,
    Interview = 2,
    ChalkOutline = 3,
    CollectClue = 4
}

public enum CaseStepKind
{
    Open = 0,
    Charge = 1,
    Book = 2,
    Jail = 3
}

[System.Serializable]
public class InvestigateCard : CopCard
{
    public InvestigateStepKind step = InvestigateStepKind.Travel;
    public string prompt;
    public string clue;
    public CaseFile caseFile;

    public static InvestigateCard Generate(InvestigateStepKind step, Vector3 goal)
    {
        return new InvestigateCard
        {
            duty = "investigate",
            step = step,
            goalWorld = goal,
            sectionName = "investigate_" + step.ToString().ToLowerInvariant(),
            description = step.ToString(),
            isCivilGoal = true,
            isTravelAgentGoal = true
        };
    }
}

[System.Serializable]
public class CaseCard : PoliceCard
{
    public CaseStepKind step = CaseStepKind.Open;
    public string caseId;
    public string charge;
    public CaseFile caseFile;
    public GameObject civilian;

    public static CaseCard Generate(CaseStepKind step, string caseId = null)
    {
        return new CaseCard
        {
            duty = "case",
            step = step,
            caseId = caseId,
            sectionName = "case_" + step.ToString().ToLowerInvariant(),
            description = step.ToString(),
            isCivilGoal = true
        };
    }
}

public static class InvestigateStepCatalog
{
    public static readonly InvestigateStepKind[] Shared =
    {
        InvestigateStepKind.Travel,
        InvestigateStepKind.Scan,
        InvestigateStepKind.Interview,
        InvestigateStepKind.ChalkOutline,
        InvestigateStepKind.CollectClue
    };

    public static readonly CaseStepKind[] Exclusive =
    {
        CaseStepKind.Open,
        CaseStepKind.Charge,
        CaseStepKind.Book,
        CaseStepKind.Jail
    };

    public static List<GoodSection> BuildInvestigate(Vector3 goal, CaseFile file)
    {
        var steps = new List<GoodSection>();
        for (int i = 0; i < Shared.Length; i++)
        {
            var card = InvestigateCard.Generate(Shared[i], goal);
            card.caseFile = file;
            steps.Add(card);
        }
        return steps;
    }

    public static List<GoodSection> BuildCaseExclusive(string caseId, CaseFile file, GameObject civilian)
    {
        var steps = new List<GoodSection>();
        for (int i = 0; i < Exclusive.Length; i++)
        {
            var card = CaseCard.Generate(Exclusive[i], caseId);
            card.caseFile = file;
            card.civilian = civilian;
            steps.Add(card);
        }
        return steps;
    }
}
