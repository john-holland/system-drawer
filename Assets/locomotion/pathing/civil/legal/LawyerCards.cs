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
    public System.Collections.Generic.List<string> contacts = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> formsToFill = new System.Collections.Generic.List<string>();
    public System.Collections.Generic.List<string> bookReferences = new System.Collections.Generic.List<string>();
    public string scheduleCron = "* 8-17 * * 1-5";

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
