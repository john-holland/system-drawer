using Locomotion.Narrative;
using UnityEngine;

public static class CityPixelStampMaterializer
{
    public static GameObject Materialize(
        CityPixelBrushStamp s,
        Vector3 world,
        Quaternion rot,
        Transform parent,
        TrafficWarden warden)
    {
        if (s == null) return null;
        GameObject go = null;
        switch (s.kind)
        {
            case CityPixelBrushKind.StreetLight:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : StreetLightPrefabFactory.CreateStreetLightPhonePole(parent);
                go.transform.SetPositionAndRotation(world, rot);
                break;
            case CityPixelBrushKind.TrafficSignal:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : StreetLightPrefabFactory.CreateTrafficSignalPhonePole(parent);
                go.transform.SetPositionAndRotation(world, rot);
                warden?.RefreshLights();
                var lightZones = go.GetComponent<StopLightZones>() ?? go.AddComponent<StopLightZones>();
                lightZones.lights = go.GetComponent<TrafficLightController>();
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = "stop-light";
                break;
            case CityPixelBrushKind.PhonePole:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : StreetLightPrefabFactory.CreatePhonePole(parent);
                go.transform.SetPositionAndRotation(world, rot);
                break;
            case CityPixelBrushKind.PedCallButton:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : StreetLightPrefabFactory.CreateStandaloneButton(parent);
                go.transform.SetPositionAndRotation(world, rot);
                var act = go.GetComponent<RoadComponentMeshActivator>();
                if (act != null)
                    act.target = Object.FindFirstObjectByType<TrafficLightController>();
                break;
            case CityPixelBrushKind.Crosswalk:
                go = new GameObject("Crosswalk");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var decal = go.AddComponent<CrosswalkDecal>();
                decal.barCount = s.barCount;
                decal.barWidthM = s.barWidthM;
                decal.acrossLanes = s.acrossLanes;
                decal.Apply();
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = RoadLaneLemmaPropertyKeys.Crosswalk;
                break;
            case CityPixelBrushKind.Sidewalk:
                go = new GameObject("Sidewalk");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var ribbon = go.AddComponent<SidewalkRibbon>();
                ribbon.widthM = s.laneConfig != null ? s.laneConfig.sidewalkWidthM : 1.8f;
                ribbon.paddingM = s.laneConfig != null ? s.laneConfig.sidewalkPaddingM : 0.2f;
                ribbon.mattingWidth01 = s.laneConfig != null ? s.laneConfig.mattingWidth01 : 0f;
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = RoadLaneLemmaPropertyKeys.Sidewalk;
                break;
            case CityPixelBrushKind.GrassStrip:
                go = new GameObject("GrassStrip");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var grass = go.AddComponent<LotGrassGrowthController>();
                grass.stripWidthM = s.stripWidthM > 0.01f ? s.stripWidthM : 0.8f;
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = RoadLaneLemmaPropertyKeys.GrassStrip;
                break;
            case CityPixelBrushKind.JerseyBarrier:
            case CityPixelBrushKind.GuardRail:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : new GameObject(s.kind.ToString());
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var bend = go.GetComponent<RoadSplineLengthBend>() ?? go.AddComponent<RoadSplineLengthBend>();
                bend.bendWithRoad = s.bendWithRoad;
                bend.laneDisabled = s.kind == CityPixelBrushKind.JerseyBarrier && s.laneDisabled;
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName =
                    s.kind == CityPixelBrushKind.JerseyBarrier
                        ? RoadLaneLemmaPropertyKeys.JerseyBarrier
                        : RoadLaneLemmaPropertyKeys.GuardRail;
                break;
            case CityPixelBrushKind.WireEnd:
                go = new GameObject("WireEnd");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var end = go.AddComponent<StreetWireEnd>();
                end.poleId = s.poleId;
                end.wireId = s.wireId;
                end.t01 = s.wireT01;
                end.kind = s.wireEndKind;
                end.Resolve();
                break;
            case CityPixelBrushKind.Debris:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : new GameObject("Debris");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                break;
            case CityPixelBrushKind.StopSign:
            case CityPixelBrushKind.Sign:
            case CityPixelBrushKind.Detour:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : new GameObject(s.kind.ToString());
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var pot = go.GetComponent<SignStopPotential>() ?? go.AddComponent<SignStopPotential>();
                pot.stopPotential01 = s.stopPotential01;
                if (s.kind == CityPixelBrushKind.StopSign && pot.stopPotential01 <= 0f)
                    pot.stopPotential01 = 1f;
                if (s.kind == CityPixelBrushKind.Sign && Mathf.Approximately(s.stopPotential01, 1f))
                    pot.stopPotential01 = 0f;
                if (s.kind == CityPixelBrushKind.Detour && Mathf.Approximately(s.stopPotential01, 1f))
                    pot.stopPotential01 = 0.85f;
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = RoadLaneLemmaPropertyKeys.RoadSign;
                if (s.kind == CityPixelBrushKind.StopSign)
                {
                    var potStop = go.GetComponent<SignStopPotential>();
                    potStop.stopCard = TAStopSignCard.Generate(world, s.yawDegrees, s.signPrefab);
                    var zone = go.GetComponent<StopSignZone>() ?? go.AddComponent<StopSignZone>();
                    zone.approachYaw = s.yawDegrees;
                    zone.oneWay = s.oneWay;
                    zone.observeMarginM = s.observeMarginM > 0.1f ? s.observeMarginM : 16f;
                    go.GetComponent<RoadLaneLemmaResolver>().placeholderName = "stop-sign";
                }
                break;
            case CityPixelBrushKind.SpeedBump:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : new GameObject("SpeedBump");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var bump = go.GetComponent<SpeedBump>() ?? go.AddComponent<SpeedBump>();
                bump.speedLimitMs = s.speedLimitMs > 0.1f ? s.speedLimitMs : 6f;
                bump.observeMarginM = s.observeMarginM > 0.1f ? s.observeMarginM : 14f;
                var bumpTrap = go.GetComponent<SpeedTrapVolume>() ?? go.AddComponent<SpeedTrapVolume>();
                bumpTrap.speedLimitMs = bump.speedLimitMs;
                bump.trap = bumpTrap;
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = "speed-bump";
                break;
            case CityPixelBrushKind.SpeedZone:
                go = new GameObject("SpeedZone");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var zoneComp = go.GetComponent<SpeedZone>() ?? go.AddComponent<SpeedZone>();
                zoneComp.speedLimitMs = s.speedLimitMs > 0.1f ? s.speedLimitMs : 11f;
                zoneComp.observeMarginM = s.observeMarginM > 0.1f ? s.observeMarginM : 18f;
                zoneComp.zone = Bounds4.FromBoundsAndTime(new Bounds(world, s.zoneSize.sqrMagnitude > 0.1f ? s.zoneSize : new Vector3(12f, 4f, 24f)), 0f, 1e6f);
                var zoneTrap = go.GetComponent<SpeedTrapVolume>() ?? go.AddComponent<SpeedTrapVolume>();
                zoneTrap.speedLimitMs = zoneComp.speedLimitMs;
                zoneTrap.volume = zoneComp.zone;
                zoneComp.trap = zoneTrap;
                if (s.signPrefab != null)
                {
                    var sign = Object.Instantiate(s.signPrefab, world + Vector3.right * 2f, rot, parent);
                    zoneComp.speedLimitSign = sign;
                    zoneComp.signCard = TASignCard.Generate(TASignKind.Custom, sign.transform.position);
                }
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = "speed-zone";
                break;
            case CityPixelBrushKind.SpeedLimitSign:
                go = s.signPrefab != null
                    ? Object.Instantiate(s.signPrefab, world, rot, parent)
                    : new GameObject("SpeedLimitSign");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var signPot = go.GetComponent<SignStopPotential>() ?? go.AddComponent<SignStopPotential>();
                signPot.stopPotential01 = 0.35f;
                signPot.signCard = TASignCard.Generate(TASignKind.Custom, world);
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = "speed-limit";
                break;
            case CityPixelBrushKind.RoadExit:
                go = new GameObject("RoadExit");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(world, rot);
                var exit = go.GetComponent<TrafficExitVolume>() ?? go.AddComponent<TrafficExitVolume>();
                exit.exitId = string.IsNullOrEmpty(s.zoneId) ? "exit" : s.zoneId;
                exit.volume = Bounds4.FromBoundsAndTime(new Bounds(world, s.zoneSize.sqrMagnitude > 0.1f ? s.zoneSize : new Vector3(6f, 3f, 8f)), 0f, 1e6f);
                go.AddComponent<RoadLaneLemmaResolver>().placeholderName = "road-exit";
                break;
            case CityPixelBrushKind.Bridge:
            case CityPixelBrushKind.BridgeAndUnderpass:
            case CityPixelBrushKind.Overpass:
            case CityPixelBrushKind.RoadLanes:
                if (s.laneConfig != null)
                    CityPixelRecipeApplier.Apply(null, s.laneConfig, s.frameIndex, s.cellX, s.cellY);
                break;
        }
        return go;
    }
}
