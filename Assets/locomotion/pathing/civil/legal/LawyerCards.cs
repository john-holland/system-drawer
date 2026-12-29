using UnityEngine;

[System.Serializable]
public class LawyerCard : TravelAgentCard
{
    public string personaKey;
    public string caseId;

    public static LawyerCard Generate(string personaKey, string caseId = null)
    {
        return new LawyerCard
        {
            personaKey = personaKey,
            caseId = caseId,
            sectionName = "lawyer",
            description = "counsel",
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }
}

[System.Serializable]
public class ParalegalCard : TravelAgentCard
{
    public string personaKey;
    public string assignedLawyerKey;

    public static ParalegalCard Generate(string personaKey, string lawyerKey = null)
    {
        return new ParalegalCard
        {
            personaKey = personaKey,
            assignedLawyerKey = lawyerKey,
            sectionName = "paralegal",
            description = "filing_support",
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }
}
