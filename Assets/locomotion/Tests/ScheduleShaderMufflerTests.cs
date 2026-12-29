#if UNITY_EDITOR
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
        Assert.AreEqual(65, shift.endMinute);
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

