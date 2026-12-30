using System.Collections.Generic;
using UnityEngine;

public enum TrialTravelStepKind
{
    CourtCard = 0,
    Conversation = 1,
    Travel = 2
}

[System.Serializable]
public sealed class TrialTravelStep
{
    public TrialTravelStepKind kind = TrialTravelStepKind.CourtCard;
    public GoodSection courtCard;
    public ConversationCard conversationCard;
    public Vector3 goalWorld;
}

/// <summary>Trial travel: court cards plus conversation and travel steps, callable from ConversationTravelAgent.</summary>
[AddComponentMenu("Locomotion/Travel/Trial Travel Agent")]
public sealed class TrialTravelAgent : TravelAgent
{
    public ConversationTravelAgent conversationAgent;
    public List<TrialTravelStep> steps = new List<TrialTravelStep>();
    public List<GoodSection> prebakedSteps = new List<GoodSection>();

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        if (steps.Count == 0)
            SeedDefault();
        for (int i = 0; i < steps.Count; i++)
        {
            TrialTravelStep step = steps[i];
            if (step == null)
                continue;
            if (step.kind == TrialTravelStepKind.Travel)
                prebakedSteps.Add(TravelAgentCard.GeneratePatrol(step.goalWorld));
            else if (step.kind == TrialTravelStepKind.Conversation)
            {
                if (conversationAgent != null)
                {
                    conversationAgent.steps.Add(new ConversationTravelStep
                    {
                        kind = ConversationTravelStepKind.Trial,
                        conversationCard = step.conversationCard
                    });
                    conversationAgent.Prebake();
                }
                prebakedSteps.Add(CourtSessionCard.Generate());
            }
            else if (step.courtCard != null)
                prebakedSteps.Add(step.courtCard);
        }
        return prebakedSteps;
    }

    public void SeedDefault()
    {
        steps.Clear();
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.CourtCard, courtCard = CourtProceedingsCard.Generate() });
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.CourtCard, courtCard = CourtSessionCard.Generate() });
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.Conversation, conversationCard = null });
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.CourtCard, courtCard = CourtJudgementCard.Generate() });
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.CourtCard, courtCard = CourtAdjournedCard.Generate() });
    }

    public void RunConversationStep(ConversationCard card)
    {
        steps.Add(new TrialTravelStep { kind = TrialTravelStepKind.Conversation, conversationCard = card });
        Prebake();
    }
}
