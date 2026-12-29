#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class ScheduleShaderMufflerTests
{
    string _dir;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "instance-save-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        GameInstanceStore.RootOverride = _dir;
    }

    [TearDown]
    public void TearDown()
    {
        GameInstanceStore.RootOverride = null;
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, true);
    }

    [Test]
    public void WeekGrabbers_SnapToFiveMinutes()
    {
        Assert.AreEqual(10, ScheduleBook.SnapFive(12));
        Assert.AreEqual(15, ScheduleBook.SnapFive(15));
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        var shift = book.AddShift(2026, 12, 1, 12, 67, "open", 0f);
        Assert.AreEqual(10, shift.startMinute);
        Assert.AreEqual(55, shift.DurationMinutes);
        Assert.AreEqual(65, shift.EndMinute);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void SelectingHour_FillsStaff()
    {
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        var shift = book.AddShift(2026, 12, 1, 480, 540, "desk", 0f);
        shift.staff.Add("ada");
        var viewer = go.AddComponent<ScheduleViewer>();
        viewer.book = book;
        ScheduleShift selected = viewer.SelectHour(2026, 12, 1, 500);
        Assert.IsNotNull(selected);
        Assert.Contains("ada", selected.staff);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void MonthPlus_AddsShiftWithoutGrabbers()
    {
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        book.AddShift(2026, 12, 4, 540, 1020, "month", 0f);
        Assert.AreEqual(1, book.shifts.Count);
        Assert.AreEqual(4, book.shifts[0].day);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void RoundRobin_SkipsTimeOff()
    {
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        book.staffPool.Add("ada");
        book.staffPool.Add("bea");
        book.timeOff.Add("ada");
        book.AddShift(2026, 12, 1, 480, 540, "a", 0f);
        book.AddShift(2026, 12, 1, 540, 600, "b", 0f);
        book.RoundRobinFill(1, 0f);
        Assert.AreEqual("bea", book.shifts[0].staff[0]);
        Assert.AreEqual("bea", book.shifts[1].staff[0]);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void ConversationTravelAgent_MapsTravelAndMeetingsToShifts()
    {
        var go = new GameObject("cta");
        var agent = go.AddComponent<ConversationTravelAgent>();
        agent.agentId = "agent-a";
        agent.steps.Add(new ConversationTravelStep
        {
            kind = ConversationTravelStepKind.Travel,
            year = 2026,
            month = 12,
            day = 28,
            startMinute = 8 * 60,
            endMinute = 9 * 60
        });
        agent.steps.Add(new ConversationTravelStep
        {
            kind = ConversationTravelStepKind.Dialogue,
            year = 2026,
            month = 12,
            day = 28,
            startMinute = 10 * 60,
            endMinute = 11 * 60
        });
        var shifts = agent.ToScheduleShifts();
        Assert.AreEqual(2, shifts.Count);
        Assert.AreEqual("travel", shifts[0].kind);
        Assert.AreEqual("meeting", shifts[1].kind);
        var bookGo = new GameObject("book");
        var book = bookGo.AddComponent<ScheduleBook>();
        book.staffPool.Add("bea");
        book.AddShift(2026, 12, 28, 480, 540, "desk", 0f);
        book.MergeConversationShifts(shifts);
        book.RoundRobinFill(1, 0f);
        Assert.AreEqual("bea", book.FindAt(2026, 12, 28, 500, "shift").staff[0]);
        Assert.AreEqual("travel", book.FindAt(2026, 12, 28, 8 * 60, "travel").kind);
        Assert.AreEqual("meeting", book.FindAt(2026, 12, 28, 10 * 60, "meeting").kind);
        Object.DestroyImmediate(bookGo);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void TimeChange_ReordersDayColumnAndMarksOverlapLane()
    {
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        var later = book.AddShift(2026, 12, 28, 600, 720, "late", 0f);
        var earlier = book.AddShift(2026, 12, 28, 480, 540, "early", 0f);
        Assert.AreEqual("early", book.shifts[0].name);
        Assert.AreEqual("late", book.shifts[1].name);
        Assert.AreEqual(0, book.OverlapLane(earlier));
        book.SetSpan(earlier.shiftId, 630, 70, 0f);
        Assert.AreEqual("late", book.shifts[0].name);
        Assert.AreEqual("early", book.shifts[1].name);
        Assert.IsTrue(ScheduleBook.Overlaps(later, earlier));
        Assert.AreEqual(0, book.OverlapLane(later));
        Assert.AreEqual(1, book.OverlapLane(earlier));
        Assert.AreEqual(2, book.FindAllAt(2026, 12, 28, 660, "all").Count);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void SpatialGenerator2D_SplitsOverlapAndKeepsExposedStrip()
    {
        var go = new GameObject("sg2d");
        var overlay = go.AddComponent<SpatialGenerator2D>();
        overlay.SetInvisibleOverlay(new Rect(0f, 0f, 90f, 864f), new List<SpatialUiButton>
        {
            new SpatialUiButton { buttonId = "early", bounds = new Rect(0f, 0f, 90f, 72f), order = 0 },
            new SpatialUiButton { buttonId = "late", bounds = new Rect(0f, 36f, 90f, 72f), order = 1 }
        });
        Assert.IsTrue(overlay.invisibleOverlay);
        Assert.AreEqual("early", overlay.ForwardEvent(new Vector2(4f, 18f)));
        Assert.AreEqual("early", overlay.ForwardEvent(new Vector2(4f, 50f)));
        Assert.AreEqual("late", overlay.ForwardEvent(new Vector2(40f, 50f)));
        Assert.AreEqual("late", overlay.ForwardEvent(new Vector2(40f, 90f)));
        Rect earlyCoverage;
        Rect lateCoverage;
        Assert.IsTrue(overlay.TryGetCoverage("early", out earlyCoverage));
        Assert.IsTrue(overlay.TryGetCoverage("late", out lateCoverage));
        Assert.AreEqual(0f, earlyCoverage.yMin, 0.01f);
        Assert.AreEqual(72f, earlyCoverage.yMax, 0.01f);
        Assert.AreEqual(36f, lateCoverage.yMin, 0.01f);
        Assert.AreEqual(108f, lateCoverage.yMax, 0.01f);
        overlay.SetInvisibleOverlay(new Rect(0f, 0f, 90f, 864f), new List<SpatialUiButton>
        {
            new SpatialUiButton { buttonId = "early", bounds = new Rect(0f, 0f, 90f, 36f), order = 0 },
            new SpatialUiButton { buttonId = "late", bounds = new Rect(0f, 36f, 90f, 36f), order = 0 }
        });
        Assert.AreEqual("early", overlay.ForwardEvent(new Vector2(40f, 18f)));
        Assert.AreEqual("late", overlay.ForwardEvent(new Vector2(40f, 50f)));
        overlay.SetInvisibleOverlay(new Rect(48f, 12f, 90f, 864f), new List<SpatialUiButton>
        {
            new SpatialUiButton { buttonId = "early", bounds = new Rect(48f, 12f, 90f, 72f), order = 0 },
            new SpatialUiButton { buttonId = "late", bounds = new Rect(48f, 48f, 90f, 72f), order = 1 }
        });
        Assert.AreEqual("early", overlay.ForwardEvent(new Vector2(52f, 30f)));
        Assert.AreEqual("late", overlay.ForwardEvent(new Vector2(88f, 62f)));
        Assert.IsNull(overlay.ForwardEvent(new Vector2(4f, 30f)));
        Rect placed;
        Assert.IsTrue(overlay.TryGetCoverage("early", out placed));
        Assert.AreEqual(48f, placed.xMin, 0.01f);
        Assert.AreEqual(138f, placed.xMax, 0.01f);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void Duration_NormalizesOldEndMinuteAndKeepsSpan()
    {
        var go = new GameObject("book");
        var book = go.AddComponent<ScheduleBook>();
        var shift = book.AddShift(2026, 12, 28, 480, 600, "span", 0f);
        Assert.AreEqual(120, shift.DurationMinutes);
        book.SetSpan(shift.shiftId, 480, 90, 0f);
        Assert.AreEqual(90, shift.DurationMinutes);
        Assert.AreEqual(570, shift.EndMinute);
        var legacy = new ScheduleShift { startMinute = 600, endMinute = 720, durationMinutes = 0 };
        legacy.EnsureTiming();
        Assert.AreEqual(120, legacy.DurationMinutes);
        Assert.AreEqual(720, legacy.EndMinute);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void ClientInstanceSave_RoundTripsScheduleEdit()
    {
        var storeGo = new GameObject("store");
        var store = storeGo.AddComponent<GameInstanceStore>();
        var bookGo = new GameObject("book");
        var book = bookGo.AddComponent<ScheduleBook>();
        book.AddShift(2026, 12, 2, 600, 660, "saved", 1f);
        store.StorePayload("schedule", JsonUtility.ToJson(new ScheduleBookDto { shifts = book.shifts, history = book.history }));
        string path = store.SaveClientGameInstance("client-a", GameSaveMode.Full);
        Assert.IsTrue(File.Exists(path));
        var loaded = store.LoadClientGameInstance("client-a");
        Assert.IsNotNull(loaded);
        Assert.Greater(loaded.instances.Count, 0);
        bool sawSchedule = false;
        for (int i = 0; i < loaded.instances.Count; i++)
        {
            if (loaded.instances[i] != null && !string.IsNullOrEmpty(loaded.instances[i].payloadJson)
                && loaded.instances[i].payloadJson.IndexOf("saved", System.StringComparison.Ordinal) >= 0)
                sawSchedule = true;
        }
        Assert.IsTrue(sawSchedule);
        Object.DestroyImmediate(bookGo);
        Object.DestroyImmediate(storeGo);
    }

    [Test]
    public void SubsaveReload_FastForwardsHostCausalTime()
    {
        var storeGo = new GameObject("store");
        var store = storeGo.AddComponent<GameInstanceStore>();
        store.hostCausalTime = 10f;
        store.Ensure("client-a").savedNarrativeTime = 10f;
        store.SaveClientGameInstance("client-a", GameSaveMode.Subsave);
        var blob = store.LoadClientGameInstance("client-a");
        store.Reload(blob, 40f);
        Assert.AreEqual(40f, store.hostCausalTime);
        var sgGo = new GameObject("sg4");
        var sg = sgGo.AddComponent<SpatialGenerator4D>();
        sg.tMin = 0f;
        sg.tMax = 100f;
        sg.FastForwardCausalTrees(store.hostCausalTime);
        Assert.AreEqual(40f, sg.hostCausalTime);
        Object.DestroyImmediate(sgGo);
        Object.DestroyImmediate(storeGo);
    }

    [Test]
    public void InstanceMaskXor_HidesBucketWithoutThrowing()
    {
        var storeGo = new GameObject("store");
        var store = storeGo.AddComponent<GameInstanceStore>();
        store.Ensure("a");
        store.Ensure("b");
        store.maskChecks.Clear();
        store.maskChecks.Add("a");
        store.maskChecks.Add("b");
        store.maskOp = InstanceMaskOp.Xor;
        Assert.DoesNotThrow(() => store.RebuildMasksNow());
        Assert.AreEqual(1, store.activeInstanceIds.Count);
        Object.DestroyImmediate(storeGo);
    }

    [Test]
    public void MufflerOptimize_WritesAbsorberAndBouncerLists()
    {
        var design = ScriptableObject.CreateInstance<AudioMufflerDesignScriptableObject>();
        var hear = new GameObject("hear");
        var muff = new GameObject("muff");
        design.wantToHear.Add(hear.transform);
        design.wantToMuffle.Add(muff.transform);
        Locomotion.Audio.AudioMufflerOptimizer.Optimize(
            new Bounds(Vector3.zero, Vector3.one * 10f),
            design.wantToHear,
            design.wantToMuffle,
            design.absorbers,
            design.bouncers,
            design.placementBudget);
        Assert.Greater(design.absorbers.Count, 0);
        Assert.Greater(design.bouncers.Count, 0);
        Object.DestroyImmediate(design.absorbers[0]);
        Object.DestroyImmediate(design.bouncers[0]);
        Object.DestroyImmediate(hear);
        Object.DestroyImmediate(muff);
        Object.DestroyImmediate(design);
    }

    [Test]
    public void SemiGlossMerge_KeepsHardEdgePastLimitAndBlursWithin()
    {
        float hard = SemiGlossMerge.Merge(0f, 0.9f, 0.2f, 0.1f, 0.04f, 0.35f);
        Assert.AreEqual(0.9f, hard, 0.001f);
        float soft = SemiGlossMerge.Merge(0f, 0.6f, 0.01f, 0.55f, 0.04f, 0.35f);
        Assert.AreNotEqual(0.6f, soft);
        Assert.Greater(soft, 0.4f);
    }
}
#endif

