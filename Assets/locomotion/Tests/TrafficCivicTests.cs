using System.Collections.Generic;
using Locomotion.Narrative;
using NUnit.Framework;
using SdfMax;
using UnityEngine;

public sealed class TrafficCivicTests
{
    readonly List<Object> _owned = new List<Object>();

    T Own<T>(T obj) where T : Object
    {
        _owned.Add(obj);
        return obj;
    }

    GameObject Go(string name) => Own(new GameObject(name));

    [TearDown]
    public void TearDown()
    {
        VehicleSealedSkinCache.Clear();
        for (int i = _owned.Count - 1; i >= 0; i--)
        {
            if (_owned[i] != null)
                Object.DestroyImmediate(_owned[i]);
        }
        _owned.Clear();
    }

    [Test]
    public void Overspeed_RequiresLineOfSightOrTrap()
    {
        var host = Go("rules").AddComponent<CivicRulesHost>();
        var runtime = Go("traffic").AddComponent<TrafficControlRuntime>();
        runtime.civic = host;
        var officer = Go("officer");
        officer.transform.position = new Vector3(0f, 0f, -40f);
        officer.transform.rotation = Quaternion.LookRotation(Vector3.back);
        runtime.justiceActor = officer;

        var vehicle = Go("car");
        vehicle.transform.position = Vector3.zero;
        var rb = vehicle.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = Vector3.forward * 20f;
        var zone = Go("zone").AddComponent<SpeedZone>();
        zone.speedLimitMs = 8f;
        zone.observeMarginM = 12f;
        zone.zone = Bounds4.FromBoundsAndTime(new Bounds(Vector3.zero, new Vector3(20f, 8f, 20f)), 0f, 1e6f);

        var unseen = runtime.EvaluateVehicle(vehicle, 1f);
        Assert.IsFalse(unseen.overspeedObserved);

        var trap = zone.gameObject.AddComponent<SpeedTrapVolume>();
        trap.speedLimitMs = 8f;
        zone.trap = trap;
        var seen = runtime.EvaluateVehicle(vehicle, 1f);
        Assert.IsTrue(seen.overspeedObserved);
        host.Tune();
        Assert.IsTrue(host.emitOverspeedPullOver);
    }

    [Test]
    public void ExitBounds4_IsSubtractedFromSpeedZone()
    {
        var zone = Go("zone").AddComponent<SpeedZone>();
        zone.zone = Bounds4.FromBoundsAndTime(new Bounds(Vector3.zero, new Vector3(20f, 6f, 20f)), 0f, 1e6f);
        var exitGo = Go("exit");
        var exit = exitGo.AddComponent<TrafficExitVolume>();
        exit.volume = Bounds4.FromBoundsAndTime(new Bounds(new Vector3(4f, 0f, 0f), new Vector3(4f, 4f, 4f)), 0f, 1e6f);
        zone.exits.Add(exit);
        Assert.IsTrue(zone.ContainsVehicle(new Vector3(-6f, 0f, 0f), 1f));
        Assert.IsFalse(zone.ContainsVehicle(new Vector3(4f, 0f, 0f), 1f));
    }

    [Test]
    public void OneWayStopZone_CoversFullRoad()
    {
        var stop = Go("stop").AddComponent<StopSignZone>();
        stop.roadWidthM = 8f;
        stop.oneWay = false;
        float half = stop.CurrentZone().size.x;
        stop.oneWay = true;
        float full = stop.CurrentZone().size.x;
        Assert.Greater(full, half - 0.01f);
        Assert.AreEqual(8f, full, 0.01f);
    }

    [Test]
    public void YellowInIntersection_IsLegalUntilRuleReverses()
    {
        var lights = Go("lights").AddComponent<TrafficLightController>();
        lights.Enter(TrafficSignalPhase.MainYellow);
        var zones = lights.gameObject.AddComponent<StopLightZones>();
        zones.lights = lights;
        zones.intersection = Bounds4.FromBoundsAndTime(new Bounds(Vector3.zero, new Vector3(8f, 4f, 8f)), 0f, 1e6f);
        zones.approach = Bounds4.FromBoundsAndTime(new Bounds(new Vector3(0f, 0f, -10f), new Vector3(6f, 4f, 6f)), 0f, 1e6f);
        var vehicle = Go("car");
        vehicle.transform.position = Vector3.zero;
        var legal = zones.EvaluateVehicle(vehicle, 1f, false);
        Assert.IsTrue(legal.legalYellowEntry);
        Assert.IsFalse(legal.yellowInIntersection);

        var ticket = zones.EvaluateVehicle(vehicle, 1f, true);
        Assert.IsTrue(ticket.yellowInIntersection);

        var host = Go("rules").AddComponent<CivicRulesHost>();
        host.ticketsIfYellowInIntersection = true;
        host.yellowInIntersectionObserved = true;
        host.Tune();
        Assert.IsTrue(host.emitYellowChase);
    }

    [Test]
    public void RunningYellowIntoRedInFront_IsTicketed()
    {
        var lights = Go("lights").AddComponent<TrafficLightController>();
        var zones = lights.gameObject.AddComponent<StopLightZones>();
        zones.lights = lights;
        zones.intersection = Bounds4.FromBoundsAndTime(new Bounds(Vector3.zero, new Vector3(4f, 4f, 4f)), 0f, 1e6f);
        zones.approach = Bounds4.FromBoundsAndTime(new Bounds(new Vector3(0f, 0f, -8f), new Vector3(6f, 4f, 6f)), 0f, 1e6f);
        var vehicle = Go("car");
        lights.Enter(TrafficSignalPhase.MainYellow);
        vehicle.transform.position = Vector3.zero;
        zones.EvaluateVehicle(vehicle, 1f, false);
        lights.Enter(TrafficSignalPhase.AllRed);
        vehicle.transform.position = new Vector3(0f, 0f, -8f);
        var result = zones.EvaluateVehicle(vehicle, 2f, false);
        Assert.IsTrue(result.ranYellowToRedInFront);
    }

    [Test]
    public void Lemma_WritesSpeedLimitAndYellowRule()
    {
        var go = Go("zone");
        var zone = go.AddComponent<SpeedZone>();
        var resolver = go.AddComponent<RoadLaneLemmaResolver>();
        Assert.IsTrue(resolver.Apply(RoadLaneLemmaPropertyKeys.SpeedLimit, "13.5"));
        Assert.AreEqual(13.5f, zone.speedLimitMs, 0.01f);

        var lightGo = Go("light");
        var lights = lightGo.AddComponent<StopLightZones>();
        var lightResolver = lightGo.AddComponent<RoadLaneLemmaResolver>();
        Assert.IsTrue(lightResolver.Apply(RoadLaneLemmaPropertyKeys.TicketsIfYellowInIntersection, "true"));
        Assert.IsTrue(lights.ticketsIfYellowInIntersection);
    }

    [Test]
    public void HardwareSkin_SubtractsHoleFromBump()
    {
        var bump = Go("bump").AddComponent<SpeedBump>();
        if (bump.composition != null)
            Own(bump.composition);
        bump.composition = SpeedBumpComposition.BuildFromCurves(AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), 3f, 0.6f, 0.1f);
        Own(bump.composition);
        var mountGo = Go("bolt");
        mountGo.transform.SetParent(bump.transform, false);
        mountGo.transform.localPosition = new Vector3(0.2f, 0.05f, 0f);
        var mount = mountGo.AddComponent<PixelLightGridMountGameObject>();
        int before = bump.composition.nodes.Count;
        SpeedBumpComposition.SubtractHardwareHoles(bump.composition, new[] { mount });
        Assert.Greater(bump.composition.nodes.Count, before);
        Assert.AreEqual(SdfMaxOp.Subtract, bump.composition.nodes[bump.composition.nodes.Count - 1].op);
        Assert.IsNotNull(mountGo.GetComponent<SdfSealedClothSkin>());
    }

    [Test]
    public void ContactShear_UsesCachedSkin_AndHardnessOneLeavesBump()
    {
        var bump = Go("bump").AddComponent<SpeedBump>();
        if (bump.composition != null)
            Own(bump.composition);
        bump.hardness01 = 1f;
        var car = Go("fender");
        var col = car.AddComponent<BoxCollider>();
        col.size = new Vector3(0.4f, 0.2f, 0.8f);
        VehicleSealedSkinCache.Precache(car);
        Assert.Greater(VehicleSealedSkinCache.Count, 0);
        var none = SpeedBumpShear.Apply(bump, car, col, bump.transform.position, Vector3.down * 20f, null);
        Assert.IsNull(none);
        Assert.AreEqual(0, bump.damage.Count);

        bump.hardness01 = 0f;
        var hit = SpeedBumpShear.Apply(bump, car, col, bump.transform.position, Vector3.down * 20f, null);
        Assert.IsNotNull(hit);
        Assert.Greater(hit.sheared01, 0f);
        Assert.AreEqual(1, bump.damage.Count);
        Assert.IsNotNull(bump.composition);
        if (!_owned.Contains(bump.composition))
            Own(bump.composition);
        bool subtracted = false;
        for (int i = 0; i < bump.composition.nodes.Count; i++)
        {
            if (bump.composition.nodes[i].op == SdfMaxOp.Subtract)
                subtracted = true;
        }
        Assert.IsTrue(subtracted);
    }

    [Test]
    public void EditorBake_RebuildsCompositionAndBodyFromCurve()
    {
        var bump = Go("bump").AddComponent<SpeedBump>();
        if (bump.composition != null)
            Own(bump.composition);
        bump.profileCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        bump.RebuildComposition();
        Own(bump.composition);
        Assert.IsNotNull(bump.composition);
        Assert.Greater(bump.composition.nodes.Count, 2);
        Assert.AreEqual(SdfMaxOp.Max, bump.composition.nodes[bump.composition.rootNodeIndex].op);
        Assert.IsNotNull(bump.GetComponent<BoxCollider>());
        Assert.IsNotNull(bump.bumpMesh);
        if (bump.bumpMesh != null)
            Own(bump.bumpMesh);
    }
}
