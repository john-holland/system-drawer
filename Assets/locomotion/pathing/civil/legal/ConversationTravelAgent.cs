using System.Collections.Generic;
using UnityEngine;

public enum ConversationTravelStepKind
{
    Travel = 0,
    Dialogue = 1,
    Trial = 2
}

[System.Serializable]
public sealed class ConversationTravelStep
{
    public ConversationTravelStepKind kind = ConversationTravelStepKind.Dialogue;
    public ConversationCard conversationCard;
    public Vector3 goalWorld;
}

/// <summary>Office and court conversation travel: dialogue trees plus travel steps, with diamond scores.</summary>
[AddComponentMenu("Locomotion/Travel/Conversation Travel Agent")]
public sealed class ConversationTravelAgent : TravelAgent
{
    public Conversation conversation;
    public List<ConversationTravelStep> steps = new List<ConversationTravelStep>();
    public List<GoodSection> prebakedSteps = new List<GoodSection>();
    public float[] diamond01 = { 0.8f, 0.75f, 0.7f, 0.5f };

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        for (int i = 0; i < steps.Count; i++)
        {
            ConversationTravelStep step = steps[i];
            if (step == null)
                continue;
            if (step.kind == ConversationTravelStepKind.Travel)
            {
                prebakedSteps.Add(TravelAgentCard.GeneratePatrol(step.goalWorld));
            }
            else
            {
                var card = LawyerCard.Generate("speaker");
                card.sectionName = step.kind == ConversationTravelStepKind.Trial ? "conversation_trial" : "conversation_dialogue";
                card.description = step.conversationCard != null ? step.conversationCard.line : "dialogue";
                prebakedSteps.Add(card);
                if (conversation != null && step.conversationCard != null)
                    conversation.Bind(step.conversationCard);
            }
        }
        RefreshDiamond();
        return prebakedSteps;
    }

    public void RefreshDiamond()
    {
        if (conversation != null)
            diamond01 = conversation.Diamond01();
    }

    public float Success01()
    {
        RefreshDiamond();
        if (conversation != null)
            return conversation.Success01();
        float sum = 0f;
        for (int i = 0; i < diamond01.Length; i++)
            sum += diamond01[i];
        return diamond01.Length > 0 ? sum / diamond01.Length : 0f;
    }
}
