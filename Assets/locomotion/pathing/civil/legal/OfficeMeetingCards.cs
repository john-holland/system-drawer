using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class MeetingSatRecord
{
    public string personaKey;
    public float sitSeconds;
    public float leaveSeconds;
}

[Serializable]
public class OfficeMeetingCard : TravelAgentCard
{
    public string organizerKey;
    public List<string> personnel = new List<string>();
    public List<string> seatingArrangement = new List<string>();
    public MonoBehaviour roomSg3d;
    public MonoBehaviour roomSg4d;
    public List<ConversationCard> dialogue = new List<ConversationCard>();
    public List<string> musicRefs = new List<string>();
    public float startSeconds;
    public float endSeconds;
    public float arrivalSeconds;
    public bool etiquetteSeatOrder = true;
    public List<string> enterOrder = new List<string>();
    public List<string> leaveOrder = new List<string>();

    public static OfficeMeetingCard Generate(string organizerKey)
    {
        var card = new OfficeMeetingCard
        {
            organizerKey = organizerKey,
            sectionName = "office_meeting",
            description = "meeting",
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
        card.EnsureEtiquetteOrders();
        return card;
    }

    public void EnsureEtiquetteOrders()
    {
        if (!etiquetteSeatOrder)
            return;
        if (enterOrder.Count == 0)
            enterOrder.AddRange(seatingArrangement.Count > 0 ? seatingArrangement : personnel);
        if (leaveOrder.Count == 0)
        {
            leaveOrder.AddRange(enterOrder);
            leaveOrder.Reverse();
        }
    }
}

[Serializable]
public class MeetingSeatCard : TravelAgentCard
{
    public string personaKey;
    public Transform chair;
    public float enterSeconds;
    public float leaveSeconds;
    public List<MeetingSatRecord> satHistory = new List<MeetingSatRecord>();
    public float spin01;
    public float wheelSpin01;
    public float openClose01;
    public float openCloseRange = 1f;
    public string enterNarrativeEvent = "meeting-sit";
    public string leaveNarrativeEvent = "meeting-stand";

    public static MeetingSeatCard Generate(string personaKey, Transform chair)
    {
        return new MeetingSeatCard
        {
            personaKey = personaKey,
            chair = chair,
            sectionName = "meeting_seat",
            description = "seat",
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }

    public void RecordSit(float narrativeSeconds)
    {
        satHistory.Add(new MeetingSatRecord
        {
            personaKey = personaKey,
            sitSeconds = narrativeSeconds,
            leaveSeconds = leaveSeconds
        });
    }

    public void RecordLeave(float narrativeSeconds)
    {
        leaveSeconds = narrativeSeconds;
        if (satHistory.Count > 0)
            satHistory[satHistory.Count - 1].leaveSeconds = narrativeSeconds;
    }
}
