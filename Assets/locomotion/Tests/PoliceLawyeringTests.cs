using System.Collections.Generic;
using NUnit.Framework;
using SdfMax;
using UnityEngine;

public sealed class PoliceLawyeringTests
{
    readonly List<Object> _owned = new List<Object>();

    T Own<T>(T obj) where T : Object
    {
        _owned.Add(obj);
        return obj;
    }

    GameObject Go(string name)
    {
        return Own(new GameObject(name));
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
        {
            if (_owned[i] != null)
                Object.DestroyImmediate(_owned[i]);
        }
        _owned.Clear();
    }

    [Test]
    public void PoliceCoda_KeepsOnShiftOfficerSoberUnlessIgnored()
    {
        var go = Go("station");
        var coda = go.AddComponent<PoliceCodaWarden>();
        var duty = PoliceOfficerCard.Generate("cop-a", PoliceOfficerArrangement.Drunk);
        var goal = new BehaviorTreeGoal { type = GoalType.Eat };
        coda.Score(duty, goal, Vector3.zero);
        Assert.AreEqual(PoliceOfficerArrangement.Idle, duty.arrangement);
        Assert.IsTrue(duty.sober);

        duty.arrangement = PoliceOfficerArrangement.Drunk;
        duty.sober = false;
        goal.ignoreCoda = true;
        coda.Score(duty, goal, Vector3.zero);
        Assert.AreEqual(PoliceOfficerArrangement.Drunk, duty.arrangement);
        Assert.IsFalse(duty.sober);
    }

    [Test]
    public void CivicPolice_StuckUpSkipsDrinkingAndAlwaysPullsLeftTurn()
    {
        var go = Go("rules");
        var host = go.AddComponent<CivicRulesHost>();
        host.officerStuckUp01 = 0.85f;
        host.publicDrinkingObserved = true;
        host.illegalLeftTurnObserved = true;
        host.Tune();
        Assert.IsTrue(host.skipPublicDrinkingBust);
        Assert.IsTrue(host.emitLeftTurnPullOver);

        host.officerStuckUp01 = 0.2f;
        host.Tune();
        Assert.IsFalse(host.skipPublicDrinkingBust);
        Assert.IsTrue(host.emitLeftTurnPullOver);
    }

    [Test]
    public void FireMarshallJustice_GenerateCoversSixModes_AndBlockedEgressPrebakes()
    {
        var building = Go("hall");
        foreach (FireMarshallJusticeMode mode in System.Enum.GetValues(typeof(FireMarshallJusticeMode)))
        {
            var card = FireMarshallJusticeCard.Generate(mode, building);
            Assert.AreEqual(mode, card.mode);
            Assert.IsTrue(card.isJusticeGoal);
        }

        var agentGo = Go("marshall");
        var agent = agentGo.AddComponent<FireMarshallInspectionTravelAgent>();
        agent.inspection = FireMarshallInspectionCard.Generate(building);
        agent.egress.Add(new FireEgressDefinition { blocked = true, measuredClearWidth = 0.4f });
        var steps = agent.Prebake(null);
        bool yell = false;
        bool confiscate = false;
        for (int i = 0; i < steps.Count; i++)
        {
            var justice = steps[i] as FireMarshallJusticeCard;
            if (justice == null)
                continue;
            if (justice.mode == FireMarshallJusticeMode.Yell)
                yell = true;
            if (justice.mode == FireMarshallJusticeMode.Confiscate)
                confiscate = true;
        }
        Assert.IsTrue(yell);
        Assert.IsTrue(confiscate);
    }

    [Test]
    public void InvestigateSteps_RunOnBothAgents_CaseStepsStayExclusive()
    {
        var invGo = Go("inv");
        var investigate = invGo.AddComponent<InvestigateTravelAgent>();
        var invSteps = investigate.Prebake();
        var caseGo = Go("case");
        var caseAgent = caseGo.AddComponent<CaseTravelAgent>();
        var caseSteps = caseAgent.Prebake();

        int invOnInvestigate = 0;
        int caseOnInvestigate = 0;
        for (int i = 0; i < invSteps.Count; i++)
        {
            Assert.IsInstanceOf<InvestigateCard>(invSteps[i]);
            invOnInvestigate++;
            if (invSteps[i] is CaseCard)
                caseOnInvestigate++;
        }
        Assert.AreEqual(0, caseOnInvestigate);
        Assert.Greater(invOnInvestigate, 0);

        int invOnCase = 0;
        int exclusive = 0;
        for (int i = 0; i < caseSteps.Count; i++)
        {
            if (caseSteps[i] is InvestigateCard)
                invOnCase++;
            if (caseSteps[i] is CaseCard)
                exclusive++;
        }
        Assert.AreEqual(invOnInvestigate, invOnCase);
        Assert.Greater(exclusive, 0);
    }

    [Test]
    public void Chalk_SubtractShrinksStick_AndDrawOutlineHonorsDepositMode()
    {
        var go = Go("chalk");
        var chalk = go.AddComponent<Chalk>();
        chalk.EnsureComposition();
        int before = chalk.composition.nodes.Count;
        float remaining = chalk.remaining01;
        chalk.Use(go.transform.position, 0.2f);
        Assert.Greater(chalk.composition.nodes.Count, before);
        Assert.Less(chalk.remaining01, remaining);
        Assert.AreEqual(SdfMaxOp.Subtract, chalk.composition.nodes[chalk.composition.rootNodeIndex].op);

        var canvasGo = Go("canvas");
        var canvas = canvasGo.AddComponent<PaintCanvas>();
        var outline = go.AddComponent<DrawOutlineNode>();
        outline.canvas = canvas;
        outline.chalk = chalk;
        outline.outline.Add(canvasGo.transform.position);
        outline.sphDust = true;
        outline.Execute(null);
        Assert.AreEqual(PaintDepositMode.SphDust, canvas.depositMode);
        outline.sphDust = false;
        outline.Execute(null);
        Assert.AreEqual(PaintDepositMode.DecalMergedTexture, canvas.depositMode);
    }

    [Test]
    public void LawOffice_MapsAsLawOffice_AndOshaRejectsBadCafe()
    {
        Assert.AreEqual(CivilSystemKind.LawOffice, CivilSystemLattice.KindFromBuildingType("law_office"));
        Assert.AreEqual(CivilSystemKind.LawOffice, CivilSystemLattice.KindFromBuildingType("lawyer"));
        Assert.AreNotEqual(CivilSystemKind.PrivateIndustry, CivilSystemLattice.KindFromBuildingType("law_office"));

        var go = Go("office");
        var bio = go.AddComponent<LawyerBioRhythm>();
        var osha = go.AddComponent<OshaWorkplaceWarden>();
        bio.osha = osha;
        bio.search.corpus.Add(new LocationPromptHit
        {
            sentence = "cafe coffee",
            subject = "cafe",
            action = "work",
            world = Vector3.zero
        });
        osha.lighting01 = 0.05f;
        osha.weather01 = 0.05f;
        osha.temperatureC = 40f;
        Assert.IsNull(bio.FindWorkVenue(System.DateTime.UtcNow));
        osha.lighting01 = 0.9f;
        osha.weather01 = 0.9f;
        osha.temperatureC = 21f;
        Assert.IsNotNull(bio.FindWorkVenue(System.DateTime.UtcNow));
    }

    [Test]
    public void MeetingSeat_RecordsHistory_ConversationScores_TrialAndMufflerPrebake()
    {
        var seat = MeetingSeatCard.Generate("ada", null);
        seat.RecordSit(10f);
        seat.RecordLeave(25f);
        Assert.AreEqual(1, seat.satHistory.Count);
        Assert.AreEqual(25f, seat.satHistory[0].leaveSeconds);

        var convGo = Go("conv");
        var conversation = convGo.AddComponent<Conversation>();
        conversation.audibility01 = 1f;
        conversation.comprehension01 = 1f;
        conversation.timeliness01 = 1f;
        conversation.desiredOutcome01 = 1f;
        var convAgent = convGo.AddComponent<ConversationTravelAgent>();
        convAgent.conversation = conversation;
        Assert.AreEqual(1f, convAgent.Success01(), 0.001f);

        var trialGo = Go("trial");
        var trial = trialGo.AddComponent<TrialTravelAgent>();
        var trialSteps = trial.Prebake();
        Assert.Greater(trialSteps.Count, 0);

        var audioGo = Go("audio");
        var hear = Go("bench");
        var mute = Go("gallery");
        var audio = audioGo.AddComponent<CourtAudioCard>();
        audio.stations.Add(new CourtAudioStation { stationId = "bench", node = hear.transform, wantToHear = true });
        audio.stations.Add(new CourtAudioStation { stationId = "gallery", node = mute.transform, wantToHear = false });
        audio.AutoDesignAudio();
        Assert.AreEqual(1, audio.wantToHear.Count);
        Assert.AreEqual(1, audio.wantToMuffle.Count);
        Assert.Greater(audio.absorbers.Count + audio.bouncers.Count, 0);
    }
}
