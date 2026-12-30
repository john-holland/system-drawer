using UnityEngine;

/// <summary>Applies lemma placeholders onto road-lane / sidewalk / wire components.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Road Lane Lemma Resolver")]
public sealed class RoadLaneLemmaResolver : MonoBehaviour
{
    public string placeholderName = RoadLaneLemmaPropertyKeys.RoadLane;
    public bool sidewalkOpen = true;
    public bool lastPressed;

    public bool Apply(string key, string value)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (key == StreetLightLemmaPropertyKeys.ChangedTo || key == "changed-to")
        {
            var lights = GetComponent<StreetLightLemmaResolver>()
                         ?? GetComponentInParent<StreetLightLemmaResolver>();
            lights?.ApplyChangedTo(value);
            return lights != null;
        }

        switch (key)
        {
            case RoadLaneLemmaPropertyKeys.Open:
                sidewalkOpen = value != "false";
                var ribbon = GetComponent<SidewalkRibbon>();
                if (ribbon != null) ribbon.walkOpen = sidewalkOpen;
                return true;
            case RoadLaneLemmaPropertyKeys.Pressed:
            case "activate":
                lastPressed = true;
                GetComponent<RoadComponentMeshActivator>()?.TryPress();
                return true;
            case RoadLaneLemmaPropertyKeys.On:
                GetComponent<EmergencyWarningBar>()?.SetOn(value != "false");
                return true;
            case RoadLaneLemmaPropertyKeys.StopPotential:
                var sign = GetComponent<SignStopPotential>();
                if (sign != null && float.TryParse(value, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float p))
                    sign.stopPotential01 = p;
                return sign != null;
            case RoadLaneLemmaPropertyKeys.SpeedLimit:
                if (!float.TryParse(value, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float limit))
                    return false;
                var zone = GetComponent<SpeedZone>();
                if (zone != null) zone.speedLimitMs = limit;
                var bump = GetComponent<SpeedBump>();
                if (bump != null) bump.speedLimitMs = limit;
                var trap = GetComponent<SpeedTrapVolume>();
                if (trap != null) trap.speedLimitMs = limit;
                return zone != null || bump != null || trap != null;
            case RoadLaneLemmaPropertyKeys.ObserveMargin:
                if (!float.TryParse(value, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float margin))
                    return false;
                var zoneMargin = GetComponent<SpeedZone>();
                if (zoneMargin != null) zoneMargin.observeMarginM = margin;
                var bumpMargin = GetComponent<SpeedBump>();
                if (bumpMargin != null) bumpMargin.observeMarginM = margin;
                return zoneMargin != null || bumpMargin != null;
            case RoadLaneLemmaPropertyKeys.OneWay:
                var stop = GetComponent<StopSignZone>();
                if (stop == null) return false;
                stop.oneWay = value != "false" && value != "0";
                return true;
            case RoadLaneLemmaPropertyKeys.TicketsIfYellowInIntersection:
                var lights = GetComponent<StopLightZones>();
                if (lights == null) return false;
                lights.ticketsIfYellowInIntersection = value != "false" && value != "0";
                return true;
            case RoadLaneLemmaPropertyKeys.Wear:
                var worn = GetComponent<SpeedBump>();
                if (worn == null) return false;
                if (worn.textureLayers == null)
                    worn.textureLayers = new System.Collections.Generic.List<SpeedBumpTextureLayer>();
                var feature = SpeedBumpTextureFeature.Chalk;
                if (value == "roadside") feature = SpeedBumpTextureFeature.Roadside;
                else if (value == "scar") feature = SpeedBumpTextureFeature.Scar;
                worn.textureLayers.Add(new SpeedBumpTextureLayer { feature = feature });
                return true;
            default:
                return false;
        }
    }
}
