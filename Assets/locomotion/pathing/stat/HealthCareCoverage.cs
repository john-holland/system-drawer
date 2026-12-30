using System;
using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEngine;

public enum HealthPlanClass
{
    Hmo = 0,
    Ppo = 1,
    Epo = 2,
    Pos = 3,
    Indemnity = 4
}

public enum DentalPlanClass
{
    Dhmo = 0,
    Dppo = 1,
    Indemnity = 2
}

[CreateAssetMenu(fileName = "HealthCareCoverageApproval", menuName = "Locomotion/Civil/Health Care Coverage Approval")]
public sealed class HealthCareCoverageApproval : ScriptableObject
{
    public HealthPlanClass planClass = HealthPlanClass.Ppo;
    public DentalPlanClass dentalClass = DentalPlanClass.Dppo;
    public bool coversHealth = true;
    public bool coversDental;
    public bool highDeductible;
    public string carrier = "carrier";
    public string planName = "plan";
    public string approvalId = "approval";
    public float copay = 20f;
    public float deductible = 100f;
    public float outOfPocketMax = 1000f;
    public float tierEmployee = 1f;
    public float tierSpouse = 1.6f;
    public float tierFamily = 2.2f;
}

public class CoverageCardVision : MonoBehaviour
{
    public bool hiddenFromVision;

    public static bool IsHidden(GameObject target)
    {
        if (target == null)
            return false;
        CoverageCardVision[] cards = target.GetComponentsInParent<CoverageCardVision>(true);
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] != null && cards[i].hiddenFromVision)
                return true;
        return false;
    }

    public static int PruneFromVision(GameObject card)
    {
        if (card == null)
            return 0;
        Sensor[] sensors = FindObjectsByType<Sensor>(FindObjectsSortMode.None);
        return PruneFromVision(card, sensors);
    }

    public static int PruneFromVision(GameObject card, IList<Sensor> sensors)
    {
        if (card == null || sensors == null)
            return 0;
        int removed = 0;
        for (int i = 0; i < sensors.Count; i++)
        {
            Sensor sensor = sensors[i];
            if (sensor == null || sensor.sensorType != SensorType.Visual || sensor.sensorData == null)
                continue;
            removed += Drop(sensor.sensorData.detectedObjects, card);
            if (sensor.sensorData.visualDetections == null)
                continue;
            for (int j = sensor.sensorData.visualDetections.Count - 1; j >= 0; j--)
            {
                SensorData.VisualDetection detection = sensor.sensorData.visualDetections[j];
                if (detection != null && detection.target != null &&
                    (detection.target == card || detection.target.transform.IsChildOf(card.transform)))
                {
                    sensor.sensorData.visualDetections.RemoveAt(j);
                    removed++;
                }
            }
        }
        return removed;
    }

    static int Drop(List<GameObject> objects, GameObject card)
    {
        if (objects == null)
            return 0;
        int removed = 0;
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            GameObject go = objects[i];
            if (go != null && (go == card || go.transform.IsChildOf(card.transform)))
            {
                objects.RemoveAt(i);
                removed++;
            }
        }
        return removed;
    }

    public void ApplyHidden(bool hidden)
    {
        hiddenFromVision = hidden;
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null)
                renderers[i].enabled = !hidden;
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null)
                colliders[i].enabled = !hidden;
        if (hidden)
            PruneFromVision(gameObject);
    }
}

[Serializable]
public class MemberCardData
{
    public string memberNumber = "member";
    public string groupNumber = "group";
    public string cardNumber = "card";
    public NarrativeDateTime printedExpiry = new NarrativeDateTime(2026, 12, 31);
    public bool expiryOverrideEnabled;
    public NarrativeDateTime overrideExpiry = new NarrativeDateTime(2027, 12, 31);
    public bool missing;
    public HealthCareCoverageApproval approval;

    public NarrativeDateTime EffectiveExpiry => expiryOverrideEnabled ? overrideExpiry : printedExpiry;

    public bool PresentAndCurrent(float narrativeSeconds)
    {
        if (missing)
            return false;
        return NarrativeCalendarMath.DateTimeToSeconds(EffectiveExpiry) > narrativeSeconds;
    }
}

[AddComponentMenu("Locomotion/Civil/Hospital Health Care Card")]
public class HospitalHealthCareCard : CoverageCardVision
{
    public MemberCardData data = new MemberCardData();

    public bool Covers(float narrativeSeconds) => data != null && data.PresentAndCurrent(narrativeSeconds);

    public void Refresh(float narrativeSeconds, bool prune)
    {
        bool hide = prune && (data == null || data.missing || !data.PresentAndCurrent(narrativeSeconds));
        ApplyHidden(hide);
    }
}

[AddComponentMenu("Locomotion/Civil/Health Care Coverage Approval Card")]
public class HealthCareCoverageApprovalCard : MonoBehaviour
{
    public HealthCareCoverageApproval approval;
    public float spentTowardDeductible;
    public float spentTowardOutOfPocket;

    public float PatientShare(float charge)
    {
        if (approval == null || charge <= 0f)
            return 0f;
        float remainingDeductible = Mathf.Max(0f, approval.deductible - spentTowardDeductible);
        float towardDeductible = Mathf.Min(charge, remainingDeductible);
        float after = charge - towardDeductible;
        float copay = after > 0f ? Mathf.Min(approval.copay, after) : 0f;
        float share = towardDeductible + copay;
        float room = Mathf.Max(0f, approval.outOfPocketMax - spentTowardOutOfPocket);
        share = Mathf.Min(share, room);
        float deductiblePaid = Mathf.Min(towardDeductible, share);
        spentTowardDeductible += deductiblePaid;
        spentTowardOutOfPocket += share;
        return share;
    }
}

[AddComponentMenu("Locomotion/Civil/Health Care Card")]
public class HealthCareCard : MonoBehaviour
{
    public HealthCareCoverageApproval approval;
    public HospitalHealthCareCard hospitalCard;

    public bool Covers(float narrativeSeconds)
    {
        return approval != null && approval.coversHealth && hospitalCard != null && hospitalCard.Covers(narrativeSeconds);
    }
}

[AddComponentMenu("Locomotion/Civil/Dental Care Card")]
public class DentalCareCard : CoverageCardVision
{
    public MemberCardData data = new MemberCardData();
    public HealthCareCoverageApproval approval;

    public bool Covers(float narrativeSeconds)
    {
        return approval != null && approval.coversDental && data != null && data.PresentAndCurrent(narrativeSeconds);
    }

    public void Refresh(float narrativeSeconds, bool prune)
    {
        bool hide = prune && (data == null || data.missing || !data.PresentAndCurrent(narrativeSeconds));
        ApplyHidden(hide);
    }
}

