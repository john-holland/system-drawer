using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CharityClientCard", menuName = "Locomotion/Civil/Charity Client Card")]
public sealed class CharityClientCard : ScriptableObject
{
    public string clientId = "client";
    public string actorKey;
    public List<string> conversations = new List<string>();
    public List<float> donations = new List<float>();
    public List<string> dialogueHistory = new List<string>();
    public int telecomAttempts;
}

[CreateAssetMenu(fileName = "CharityDispatcherCard", menuName = "Locomotion/Civil/Charity Dispatcher Card")]
public sealed class CharityDispatcherCard : ScriptableObject
{
    public string dispatcherId = "charity_dispatch";
    public List<string> clientIds = new List<string>();
    public string hoursCron = "* 10-16 * * *";
}

[System.Serializable]
public sealed class CharityVisitHouseCard : TravelAgentCard
{
    public string clientId;
    public string houseId;

    public static CharityVisitHouseCard Generate(string clientId, Vector3 houseWorld)
    {
        return new CharityVisitHouseCard
        {
            clientId = clientId,
            sectionName = "charity_visit_house",
            description = "visit",
            goalWorld = houseWorld,
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }
}

[System.Serializable]
public sealed class CharityPersonnelCard : TravelAgentCard
{
    public string personaKey;
    public string role = "volunteer";

    public static CharityPersonnelCard Generate(string personaKey, string role = "volunteer")
    {
        return new CharityPersonnelCard
        {
            personaKey = personaKey,
            role = role,
            sectionName = "charity_personnel",
            description = role,
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }
}
