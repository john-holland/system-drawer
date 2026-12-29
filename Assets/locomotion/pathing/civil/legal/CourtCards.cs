using System.Collections.Generic;
using UnityEngine;

public enum BailiffMode
{
    Stand = 0,
    ApproachWearily = 1,
    JumpOverToSubdue = 2,
    Subdue = 3,
    AttendJudge = 4,
    ProvideItems = 5
}

[System.Serializable]
public class CourtTravelCard : TravelAgentCard
{
    public string personaKey;

    protected void InitCourt(string section, string description)
    {
        sectionName = section;
        this.description = description;
        isTravelAgentGoal = true;
        isCivilGoal = true;
    }
}

[System.Serializable]
public class BailiffCard : CourtTravelCard
{
    public BailiffMode mode = BailiffMode.Stand;
    public bool comicStiffLegs;
    public string justiceCardName;
    public string combatEventName;
    public string dialogReaction;
    public Transform escortIkGoal;
    public Transform leftHandPlacement;
    public Transform rightHandPlacement;
    public bool useConsiderPlacement = true;

    public static BailiffCard Generate(BailiffMode mode, string personaKey = "bailiff")
    {
        var card = new BailiffCard { mode = mode, personaKey = personaKey };
        card.InitCourt("bailiff", mode.ToString());
        return card;
    }
}

[System.Serializable]
public class JudgeDeliberationCard : CourtTravelCard
{
    public Transform office;
    public Transform officeChair;
    public OfficeMeetingCard meeting;
    public MeetingSeatCard seat;
    public MeetingAttentionCard attention;
    public bool useCustomMeetingRoom;

    public static JudgeDeliberationCard Generate(Transform office, Transform chair)
    {
        var card = new JudgeDeliberationCard { office = office, officeChair = chair, personaKey = "judge" };
        card.InitCourt("judge_deliberation", "deliberation");
        return card;
    }
}

[System.Serializable] public class CourtProceedingsCard : CourtTravelCard { public static CourtProceedingsCard Generate() { var c = new CourtProceedingsCard(); c.InitCourt("court_proceedings", "proceedings"); return c; } }
[System.Serializable] public class CourtStudyCard : CourtTravelCard { public static CourtStudyCard Generate() { var c = new CourtStudyCard(); c.InitCourt("court_study", "study"); return c; } }
[System.Serializable] public class CourtJuryCard : CourtTravelCard { public static CourtJuryCard Generate() { var c = new CourtJuryCard(); c.InitCourt("court_jury", "jury"); return c; } }
[System.Serializable] public class CourtSessionCard : CourtTravelCard { public static CourtSessionCard Generate() { var c = new CourtSessionCard(); c.InitCourt("court_session", "session"); return c; } }
[System.Serializable] public class CourtAdjournedCard : CourtTravelCard { public static CourtAdjournedCard Generate() { var c = new CourtAdjournedCard(); c.InitCourt("court_adjourned", "adjourned"); return c; } }
[System.Serializable] public class CourtInterruptionCard : CourtTravelCard { public static CourtInterruptionCard Generate() { var c = new CourtInterruptionCard(); c.InitCourt("court_interruption", "interruption"); return c; } }
[System.Serializable] public class CourtJusticeCard : CourtTravelCard { public JusticeCard courtJustice; public static CourtJusticeCard Generate() { var c = new CourtJusticeCard(); c.InitCourt("court_justice", "justice"); return c; } }
[System.Serializable] public class CourtStandCard : CourtTravelCard { public static CourtStandCard Generate() { var c = new CourtStandCard(); c.InitCourt("court_stand", "stand"); return c; } }
[System.Serializable] public class CourtHumorCard : CourtTravelCard { public static CourtHumorCard Generate() { var c = new CourtHumorCard(); c.InitCourt("court_humor", "humor"); return c; } }
[System.Serializable] public class CourtStenographyCard : CourtTravelCard { public static CourtStenographyCard Generate() { var c = new CourtStenographyCard(); c.InitCourt("court_stenography", "stenography"); return c; } }
[System.Serializable] public class CourtJudgementCard : CourtTravelCard { public static CourtJudgementCard Generate() { var c = new CourtJudgementCard(); c.InitCourt("court_judgement", "judgement"); return c; } }
[System.Serializable] public class CourtRecessCard : CourtTravelCard { public static CourtRecessCard Generate() { var c = new CourtRecessCard(); c.InitCourt("court_recess", "recess"); return c; } }
[System.Serializable] public class CourtWitnessCard : CourtTravelCard { public static CourtWitnessCard Generate() { var c = new CourtWitnessCard(); c.InitCourt("court_witness", "witness"); return c; } }
[System.Serializable] public class CourtDefenseAttorneyCard : CourtTravelCard { public static CourtDefenseAttorneyCard Generate() { var c = new CourtDefenseAttorneyCard(); c.InitCourt("court_defense", "defense"); return c; } }
[System.Serializable] public class CourtProsecutionAttorneyCard : CourtTravelCard { public static CourtProsecutionAttorneyCard Generate() { var c = new CourtProsecutionAttorneyCard(); c.InitCourt("court_prosecution", "prosecution"); return c; } }

[System.Serializable]
public sealed class CourtAudioStation
{
    public string stationId;
    public Transform node;
    public bool wantToHear = true;
}

/// <summary>Courtroom audio muffler design with hear/muffle station lists.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Court Audio Card")]
public sealed class CourtAudioCard : MonoBehaviour
{
    public List<CourtAudioStation> stations = new List<CourtAudioStation>();
    public MonoBehaviour spatialNode;
    public int placementBudget = 8;
    public List<Transform> wantToHear = new List<Transform>();
    public List<Transform> wantToMuffle = new List<Transform>();
    public List<GameObject> absorbers = new List<GameObject>();
    public List<GameObject> bouncers = new List<GameObject>();

    public void AutoDesignAudio()
    {
        wantToHear.Clear();
        wantToMuffle.Clear();
        for (int i = 0; i < stations.Count; i++)
        {
            CourtAudioStation station = stations[i];
            if (station == null || station.node == null)
                continue;
            if (station.wantToHear)
                wantToHear.Add(station.node);
            else
                wantToMuffle.Add(station.node);
        }
        Bounds bounds = new Bounds(transform.position, Vector3.one * 8f);
        Locomotion.Audio.AudioMufflerOptimizer.Optimize(
            bounds, wantToHear, wantToMuffle, absorbers, bouncers, placementBudget);
    }
}
