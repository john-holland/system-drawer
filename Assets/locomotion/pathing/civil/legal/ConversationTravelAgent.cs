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
    public int year = 2026;
    public int month = 12;
    public int day = 28;
    public int startMinute = 9 * 60;
    public int endMinute = 10 * 60;
}

/// <summary>Office and court conversation travel: dialogue trees plus travel steps, with diamond scores.</summary>
[AddComponentMenu("Locomotion/Travel/Conversation Travel Agent")]
public sealed class ConversationTravelAgent : TravelAgent
{
    public Conversation conversation;
    public string agentId;
    public List<ConversationTravelStep> steps = new List<ConversationTravelStep>();
    public List<GoodSection> prebakedSteps = new List<GoodSection>();
    public float[] diamond01 = { 0.8f, 0.75f, 0.7f, 0.5f };
    public int year = 2026;
    public int month = 12;
    public int day = 28;
    public int startMinute = 9 * 60;
    public int endMinute = 10 * 60;

    void OnEnable()
    {
        EnsureAgentId();
    }

    public void EnsureAgentId()
    {
        if (string.IsNullOrEmpty(agentId))
            agentId = System.Guid.NewGuid().ToString("N");
    }

    public List<ScheduleShift> ToScheduleShifts()
    {
        EnsureAgentId();
        var list = new List<ScheduleShift>();
        if (steps != null)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                ConversationTravelStep step = steps[i];
                if (step == null)
                    continue;
                bool travel = step.kind == ConversationTravelStepKind.Travel;
                string label = travel ? "travel" : "meeting";
                if (step.conversationCard != null && !string.IsNullOrEmpty(step.conversationCard.line))
                    label = step.conversationCard.line;
                else if (!travel && conversation != null && conversation.card != null && !string.IsNullOrEmpty(conversation.card.line))
                    label = conversation.card.line;
                list.Add(new ScheduleShift
                {
                    shiftId = "cta:" + agentId + ":" + i,
                    name = label,
                    kind = travel ? "travel" : "meeting",
                    year = step.year > 0 ? step.year : year,
                    month = step.month > 0 ? step.month : month,
                    day = step.day > 0 ? step.day : day,
                    startMinute = ScheduleBook.SnapFive(step.startMinute),
                    durationMinutes = ScheduleBook.SnapFive(Mathf.Max(5, step.endMinute - step.startMinute)),
                    endMinute = ScheduleBook.SnapFive(Mathf.Max(step.endMinute, step.startMinute + 5))
                });
                list[list.Count - 1].EnsureTiming();
            }
        }
        if (list.Count == 0 && conversation != null)
        {
            string label = conversation.card != null && !string.IsNullOrEmpty(conversation.card.line)
                ? conversation.card.line
                : "meeting";
            list.Add(new ScheduleShift
            {
                shiftId = "cta:" + agentId + ":conv",
                name = label,
                kind = "meeting",
                year = year,
                month = month,
                day = day,
                startMinute = ScheduleBook.SnapFive(startMinute),
                durationMinutes = ScheduleBook.SnapFive(Mathf.Max(5, endMinute - startMinute)),
                endMinute = ScheduleBook.SnapFive(Mathf.Max(endMinute, startMinute + 5))
            });
            list[list.Count - 1].EnsureTiming();
        }
        return list;
    }

    public bool ApplyScheduleShift(ScheduleShift shift)
    {
        if (shift == null || string.IsNullOrEmpty(shift.shiftId))
            return false;
        EnsureAgentId();
        string prefix = "cta:" + agentId + ":";
        if (!shift.shiftId.StartsWith(prefix, System.StringComparison.Ordinal))
            return false;
        string tail = shift.shiftId.Substring(prefix.Length);
        if (tail == "conv")
        {
            year = shift.year;
            month = shift.month;
            day = shift.day;
            startMinute = ScheduleBook.SnapFive(shift.startMinute);
            endMinute = ScheduleBook.SnapFive(Mathf.Max(shift.EndMinute, startMinute + 5));
            return true;
        }
        int index;
        if (!int.TryParse(tail, out index) || steps == null || index < 0 || index >= steps.Count || steps[index] == null)
            return false;
        ConversationTravelStep step = steps[index];
        step.year = shift.year;
        step.month = shift.month;
        step.day = shift.day;
        step.startMinute = ScheduleBook.SnapFive(shift.startMinute);
        step.endMinute = ScheduleBook.SnapFive(Mathf.Max(shift.EndMinute, step.startMinute + 5));
        if (shift.kind == "travel")
            step.kind = ConversationTravelStepKind.Travel;
        else if (shift.kind == "meeting" && step.kind == ConversationTravelStepKind.Travel)
            step.kind = ConversationTravelStepKind.Dialogue;
        return true;
    }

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
