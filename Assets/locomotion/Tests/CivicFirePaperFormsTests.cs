using System.Collections.Generic;
using Locomotion.Narrative;
using NUnit.Framework;
using UnityEngine;
using Weather;

public sealed class CivicFirePaperFormsTests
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
    public void AlarmCallin_PreservesMealArrangement()
    {
        var go = Go("station");
        var bio = go.AddComponent<FirehouseBioRhythm>();
        var duty = FireFighterCard.Generate("ff-a", FireFighterArrangement.Eating);
        duty.mealWindowId = bio.mealCron;
        bio.firefighters.Add(duty);
        var callin = bio.CallIn("ff-a");
        Assert.AreEqual(FireFighterArrangement.Eating, callin.expectedArrangement);
        Assert.AreEqual(bio.mealCron, callin.mealCron);
    }

    [Test]
    public void LadderPrebake_SetsRequiredWhenReachShort()
    {
        var building = Go("burn");
        building.transform.position = Vector3.zero;
        var card = FiremanDispatcherCallinRequestCard.Generate("ff-a");
        card.actorReachMeters = 1f;
        FireLadderReach.Prebake(card, building, new Vector3(0f, 20f, 0f), 2f);
        Assert.IsTrue(card.ladderRequired);
        Assert.AreNotEqual(Vector3.zero, card.parkWorld);
    }

    [Test]
    public void BurningBuilding_ReceivesStations()
    {
        var stationGo = Go("station");
        var station = stationGo.AddComponent<FireStationBuildingRagdoll>();
        var truckGo = Go("truck");
        truckGo.transform.SetParent(stationGo.transform);
        var truck = truckGo.AddComponent<FireTruckVehicleRagdoll>();
        truck.waterTankLiters = 1000f;
        station.trucks.Add(truck);
        station.fireWarden.station = station;
        station.fireWarden.bio = station.firehouseBio;
        station.firehouseBio.waterReserveLiters = 3000f;
        station.firehouseBio.truckReadiness01 = 1f;
        var duty = FireFighterCard.Generate("ff-a");
        duty.onShift = true;
        station.firehouseBio.firefighters.Add(duty);
        var burning = Go("building");
        station.fireWarden.OnThreatFire(burning, 0.9f);
        var posts = burning.GetComponent<BurningBuildingStation>();
        Assert.IsNotNull(posts);
        Assert.GreaterOrEqual(posts.stations.Count, 5);
        Assert.AreEqual("ff-a", posts.stations[0].assignedPersonaKey);
    }

    [Test]
    public void Coda_KeepsOnShiftFirefighterSoberUnlessIgnored()
    {
        var go = Go("coda");
        var bio = go.AddComponent<FirehouseBioRhythm>();
        var warden = go.AddComponent<FiremanCodaWarden>();
        warden.bio = bio;
        var duty = FireFighterCard.Generate("ff-a", FireFighterArrangement.Drunk);
        duty.onShift = true;
        warden.Score(duty, new BehaviorTreeGoal(), Vector3.zero);
        Assert.IsTrue(duty.sober);
        Assert.AreNotEqual(FireFighterArrangement.Drunk, duty.arrangement);

        duty.arrangement = FireFighterArrangement.Drunk;
        duty.sober = false;
        warden.Score(duty, new BehaviorTreeGoal { ignoreCoda = true }, Vector3.zero);
        Assert.AreEqual(FireFighterArrangement.Drunk, duty.arrangement);
        Assert.IsFalse(duty.sober);
    }

    [Test]
    public void MarshallInspection_PrebakesRouteAndInspectionSteps()
    {
        var go = Go("marshall");
        var agent = go.AddComponent<FireMarshallInspectionTravelAgent>();
        agent.inspection = FireMarshallInspectionCard.Generate(go);
        agent.inspection.promptSelections.Add("blocked hydrant");
        agent.inspection.visibilityFlags.Add("exit_sign");
        var steps = agent.Prebake(new DispatchRequest { kind = "inspect", worldTarget = go.transform.position });
        Assert.IsTrue(steps.Exists(s => s is DispatchRequestRouteCard));
        Assert.IsTrue(steps.Exists(s => s is FireMarshallInspectionCard));
        Assert.GreaterOrEqual(steps.Count, 4);
        var calendarGo = Go("cal");
        var calendar = calendarGo.AddComponent<NarrativeCalendarAsset>();
        var events = FireMarshallInspectionNarrativeSchedulerEvents.Write(calendar, agent.inspection, 0f);
        Assert.Greater(events.Count, 1);
        Assert.AreEqual(events.Count, calendar.events.Count);
    }

    [Test]
    public void PromptSearch_SubjectAndActionRankDifferently()
    {
        var search = new LocationPromptSearch();
        search.corpus.Add(new LocationPromptHit { sentence = "a woman who licks fruit at the store", world = Vector3.zero, timeSeconds = 1f });
        search.corpus.Add(new LocationPromptHit { sentence = "a mighty lick", world = Vector3.zero, timeSeconds = 1f });
        var subjectHits = search.Search("a woman who licks fruit at the store", Vector3.zero, 1f, LocationPromptMode.Subject);
        var actionHits = search.Search("a mighty lick", Vector3.zero, 1f, LocationPromptMode.Action);
        Assert.AreEqual("woman", subjectHits[0].subject);
        Assert.AreEqual("lick", actionHits[0].action);
        Assert.AreNotEqual(subjectHits[0].sentence, actionHits[0].sentence);
    }

    [Test]
    public void FormTemplate_ExpandsNestedPropertiesAndRecordsHistory()
    {
        var go = Go("form");
        var form = go.AddComponent<FormDocument>();
        form.markdown = "Hello {{name}} from {{address.city}}";
        string expanded = form.Expand(new FormTemplateSample
        {
            name = "Ada",
            address = new FormTemplateAddress { city = "Oak" }
        }, 12f);
        Assert.IsTrue(expanded.Contains("Ada"));
        Assert.IsTrue(expanded.Contains("Oak"));
        Assert.AreEqual(1, form.history.Count);
        Assert.AreEqual(12f, form.history[0].narrativeSeconds);
        Assert.IsTrue(form.CloseOverlay());
        Assert.IsFalse(form.overlayOpen);
    }

    [Test]
    public void SpatialGenerator2D_PlacesFormSlots()
    {
        var go = Go("page");
        var form = go.AddComponent<FormDocument>();
        form.markdown = "Body\n<Drawing id=\"ink\">";
        var layout = go.AddComponent<SpatialGenerator2D>();
        var slots = layout.Layout(form);
        Assert.AreEqual(SpatialGenerator.GenerationMode.TwoDimensional, layout.generator.mode);
        Assert.IsTrue(slots.Exists(s => s.slotId == "header"));
        Assert.IsTrue(slots.Exists(s => s.slotId == "drawing"));
    }

    [Test]
    public void ClueAndEvidenceFinds_AppendToCase()
    {
        var go = Go("case");
        var file = go.AddComponent<CaseFile>();
        var form = go.AddComponent<FormDocument>();
        var clue = new ClueFindNarrativeEvent { caseFile = file, clue = "ink stain", form = form };
        var evidence = new EvidenceFindNarrativeEvent { caseFile = file, evidence = "burned scrap", form = form };
        Assert.AreEqual(Locomotion.Narrative.BehaviorTreeStatus.Success, clue.Execute(null, null));
        Assert.AreEqual(Locomotion.Narrative.BehaviorTreeStatus.Success, evidence.Execute(null, null));
        Assert.Contains("ink stain", file.clues);
        Assert.Contains("burned scrap", file.evidence);
    }

    [Test]
    public void PaperTear_RecordsTimestampAndReverseRestoresSection()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 1, 2 });
        Assert.IsTrue(sheet.Tear(9f, new[] { 1 }));
        Assert.AreEqual(9f, sheet.history[0].narrativeSeconds);
        Assert.IsTrue(sheet.sections[0].torn);
        Assert.IsTrue(sheet.RestoreLast());
        Assert.IsFalse(sheet.sections[0].torn);
    }

    [Test]
    public void Fold_KeepsVerticesOnPlanarLimit()
    {
        var go = Go("fold");
        var travel = go.AddComponent<PaperTravelAgent>();
        travel.planarLimitPoint = Vector3.zero;
        travel.planarLimitNormal = Vector3.up;
        travel.AddFold("fold_a", new[] { Vector3.zero, Vector3.right, Vector3.right + Vector3.forward });
        Vector3 kept = travel.KeepOnPlanarLimit(new Vector3(0.2f, -0.4f, 0.1f));
        Assert.GreaterOrEqual(kept.y, -0.0001f);
        Assert.IsFalse(travel.WouldCrossLimit(kept));
    }

    [Test]
    public void Burn_AddsLocationAndLowersStrength()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 0 });
        sheet.weatherManifold = null;
        var manifoldGo = Go("manifold");
        var manifold = manifoldGo.AddComponent<PhysicsManifold>();
        manifold.temperature = 400f;
        manifold.velocity = new Vector3(1f, 0f, 0f);
        sheet.physicsManifold = manifold;
        var burn = sheet.TryBurn(Vector3.zero, 3f);
        Assert.IsNotNull(burn);
        Assert.AreEqual(1, sheet.burnLocations.Count);
        Assert.Less(sheet.sections[0].strength01, 0.1f);
    }

    [Test]
    public void ThicknessMeasurement_DelaysBurnWhenCheckboxOn()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 0 });
        sheet.thicknessM = 0.002f;
        sheet.measureThicknessForFlammability = true;
        sheet.weatherManifold = null;
        var manifoldGo = Go("manifold");
        var manifold = manifoldGo.AddComponent<PhysicsManifold>();
        manifold.temperature = 400f;
        sheet.physicsManifold = manifold;
        Assert.IsNull(sheet.TryBurn(Vector3.zero, 1f));
        sheet.measureThicknessForFlammability = false;
        Assert.IsNotNull(sheet.TryBurn(Vector3.zero, 1f));
    }

    [Test]
    public void ParticleFlake_StaysOnParticlePath()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 4 });
        sheet.ForceFlake(4, 2f);
        Assert.AreEqual(1, sheet.flakeParticles.Count);
        Assert.AreEqual(0, sheet.releasedChunks.Count);
        Assert.AreEqual(PaperHistoryKind.Flake, sheet.history[sheet.history.Count - 1].kind);
    }

    [Test]
    public void WholeChunk_BecomesSeparatePaperAndStaysOnHistory()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 7 });
        sheet.ForceChunkRelease(7, 5f);
        Assert.AreEqual(1, sheet.releasedChunks.Count);
        Assert.IsNotNull(sheet.releasedChunks[0]);
        Own(sheet.releasedChunks[0].gameObject);
        Assert.AreEqual(PaperHistoryKind.Chunk, sheet.history[sheet.history.Count - 1].kind);
        Assert.AreEqual(sheet.releasedChunks[0], sheet.history[sheet.history.Count - 1].chunk);
    }

    [Test]
    public void Unburn_RestoresSectionAndClearsLaterOpacity()
    {
        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.AssignBakedSections(new[] { 0 });
        sheet.weatherManifold = null;
        var manifoldGo = Go("manifold");
        var manifold = manifoldGo.AddComponent<PhysicsManifold>();
        manifold.temperature = 500f;
        sheet.physicsManifold = manifold;
        sheet.TryBurn(Vector3.zero, 4f);
        sheet.shaderTextures.Add(new PaperShaderTextureRange
        {
            startNarrativeTime = 10f,
            endNarrativeTime = 20f,
            opacity = AnimationCurve.Linear(10f, 1f, 20f, 1f)
        });
        Assert.Greater(sheet.SampleOpacity(10f), 0.5f);
        sheet.Unburn(4f);
        Assert.IsFalse(sheet.sections[0].burned);
        Assert.AreEqual(0f, sheet.SampleOpacity(10f));
    }

    [Test]
    public void ShaderCurves_AndLights_SampleAsSpecified()
    {
        var range = new PaperShaderTextureRange
        {
            startNarrativeTime = 0f,
            endNarrativeTime = 10f,
            opacity = AnimationCurve.Linear(0f, 0.2f, 10f, 0.8f),
            light = new PaperDirectionalLight
            {
                luminance = AnimationCurve.Linear(0f, 0.1f, 10f, 0.9f),
                directionality = Vector3.zero
            }
        };
        Assert.AreEqual(0.5f, range.SampleOpacity(5f), 0.05f);
        Assert.AreEqual(0.5f, range.light.Sample(5f, Vector3.zero).luminance, 0.05f);

        var go = Go("paper");
        var sheet = go.AddComponent<PaperSheet>();
        sheet.weatherManifold = null;
        var manifoldGo = Go("manifold");
        var manifold = manifoldGo.AddComponent<PhysicsManifold>();
        manifold.velocity = new Vector3(0f, 0f, 2f);
        sheet.physicsManifold = manifold;
        sheet.shaderTextures.Add(range);
        sheet.ApplyShader(5f, Vector3.zero);
        Assert.AreEqual(2f, sheet.lastDirection.z, 0.001f);

        var point = new PaperPointLight { worldPosition = Vector3.zero, rangeMeters = 10f };
        PaperLightSample aimed = point.Sample(0f, new Vector3(3f, 0f, 0f));
        Assert.Greater(aimed.direction.x, 0.9f);

        var spot = new PaperSpotLight
        {
            worldPosition = Vector3.zero,
            spotForward = Vector3.forward,
            spotAngleDegrees = 15f,
            rangeMeters = 10f
        };
        Assert.AreEqual(0f, spot.Sample(0f, new Vector3(4f, 0f, 0.2f)).luminance);
        Assert.Greater(spot.Sample(0f, new Vector3(0f, 0f, 2f)).luminance, 0f);
    }

    public sealed class FormTemplateSample
    {
        public string name;
        public FormTemplateAddress address;
    }

    public sealed class FormTemplateAddress
    {
        public string city;
    }
}
