using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class TimedLookPoint
{
    public Vector3 point;
    public float timestamp;
}

/// <summary>Meeting attention: webtop proxy, timed look-ats, optional attention BT graft.</summary>
[Serializable]
public class MeetingAttentionCard : TravelAgentCard
{
    public Transform mouseOrPointer;
    public bool proxyControl = true;
    public List<TimedLookPoint> lookAts = new List<TimedLookPoint>();
    public bool graftWebtopAttentionGraphBt = true;
    public GameObject webtop;
    public GameObject actor;
    public string wordContentTags = "<p>";

    public static MeetingAttentionCard Generate(GameObject actor, GameObject webtop)
    {
        return new MeetingAttentionCard
        {
            actor = actor,
            webtop = webtop,
            sectionName = "meeting_attention",
            description = "attention",
            isTravelAgentGoal = true,
            isCivilGoal = true
        };
    }
}
