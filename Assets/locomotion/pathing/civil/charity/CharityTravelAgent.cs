using System.Collections.Generic;
using UnityEngine;

public enum CharityTravelStepKind
{
    Donation = 0,
    Conversation = 1,
    Telecom = 2,
    Visit = 3
}

[System.Serializable]
public sealed class CharityTravelStep
{
    public CharityTravelStepKind kind = CharityTravelStepKind.Conversation;
    public string clientId;
    public Vector3 goalWorld;
    public float donationAmount;
}

/// <summary>Donation, conversation, visit, and telecom contact attempts with a hard limit per client.</summary>
[AddComponentMenu("Locomotion/Travel/Charity Travel Agent")]
public sealed class CharityTravelAgent : TravelAgent
{
    public CharityCompany charity;
    public ConversationTravelAgent conversation;
    public List<CharityTravelStep> steps = new List<CharityTravelStep>();
    public List<GoodSection> prebakedSteps = new List<GoodSection>();
    public int contactAttemptLimit = 3;
    public Dictionary<string, int> attemptsByClient = new Dictionary<string, int>();

    public bool TryTelecomContact(string clientId)
    {
        if (string.IsNullOrEmpty(clientId))
            return false;
        if (!attemptsByClient.TryGetValue(clientId, out int used))
            used = 0;
        if (used >= contactAttemptLimit)
            return false;
        attemptsByClient[clientId] = used + 1;
        CharityClientCard card = FindClient(clientId);
        if (card != null)
            card.telecomAttempts = used + 1;
        return true;
    }

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        for (int i = 0; i < steps.Count; i++)
        {
            CharityTravelStep step = steps[i];
            if (step == null)
                continue;
            if (step.kind == CharityTravelStepKind.Visit || step.kind == CharityTravelStepKind.Donation)
            {
                prebakedSteps.Add(CharityVisitHouseCard.Generate(step.clientId, step.goalWorld));
            }
            else if (step.kind == CharityTravelStepKind.Telecom)
            {
                if (!TryTelecomContact(step.clientId))
                    continue;
                var card = CharityPersonnelCard.Generate("caller", "telecom");
                card.sectionName = "charity_telecom";
                prebakedSteps.Add(card);
            }
            else
            {
                if (conversation == null)
                    conversation = GetComponent<ConversationTravelAgent>() ?? gameObject.AddComponent<ConversationTravelAgent>();
                conversation.steps.Clear();
                conversation.steps.Add(new ConversationTravelStep { kind = ConversationTravelStepKind.Dialogue });
                prebakedSteps.AddRange(conversation.Prebake());
            }
        }
        return prebakedSteps;
    }

    CharityClientCard FindClient(string clientId)
    {
        if (charity == null || charity.clients == null)
            return null;
        for (int i = 0; i < charity.clients.Count; i++)
        {
            CharityClientCard c = charity.clients[i];
            if (c != null && string.Equals(c.clientId, clientId, System.StringComparison.OrdinalIgnoreCase))
                return c;
        }
        return null;
    }
}
