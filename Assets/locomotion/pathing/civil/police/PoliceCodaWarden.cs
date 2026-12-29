using System.Collections.Generic;
using UnityEngine;

/// <summary>On-shift coda: sober, clear conflicting schedule, availability weighted by Conduct/Authority.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Police Coda Warden")]
public sealed class PoliceCodaWarden : MonoBehaviour
{
    public PoliceStationBioRhythm bio;
    [Range(0f, 1f)] public float availability01 = 1f;
    public List<BehaviorTreeGoal> clearedGoals = new List<BehaviorTreeGoal>();

    void Awake()
    {
        if (bio == null)
            bio = GetComponent<PoliceStationBioRhythm>() ?? GetComponentInParent<PoliceStationBioRhythm>();
    }

    public float Score(PoliceOfficerCard duty, BehaviorTreeGoal goal, Vector3 stationWorld)
    {
        if (duty == null)
            return 0f;
        bool ignore = goal != null && goal.ignoreCoda;
        if (duty.onShift && !ignore)
        {
            if (duty.arrangement == PoliceOfficerArrangement.Drunk)
            {
                duty.arrangement = PoliceOfficerArrangement.Idle;
                duty.sober = true;
            }
            else
                duty.sober = true;
            if (goal != null && IsConflicting(goal, duty))
            {
                clearedGoals.Add(goal);
                duty.arrangement = PoliceOfficerArrangement.Responding;
            }
        }
        float distance = Vector3.Distance(duty.worldPosition, stationWorld);
        bool interruptible = duty.arrangement != PoliceOfficerArrangement.OnPatrol
                             || duty.stuckUp01 < 0.65f
                             || duty.Conduct01 < 0.45f;
        float aptitude = Mathf.Clamp01(0.45f + duty.Conduct01 * 0.3f + duty.Authority01 * 0.25f);
        if (duty.stuckUp01 >= 0.7f && duty.Authority01 >= 0.6f)
            aptitude *= 0.85f;
        availability01 = Mathf.Clamp01((interruptible ? 1f : 0.35f) * aptitude * (1f / (1f + distance * 0.05f)));
        return availability01;
    }

    static bool IsConflicting(BehaviorTreeGoal goal, PoliceOfficerCard duty)
    {
        if (goal == null || duty == null)
            return false;
        if (goal.type == GoalType.Eat && duty.arrangement == PoliceOfficerArrangement.Eating)
            return true;
        if (goal.type == GoalType.Toilet && duty.arrangement == PoliceOfficerArrangement.Pooping)
            return true;
        return duty.arrangement == PoliceOfficerArrangement.WatchingTv || duty.arrangement == PoliceOfficerArrangement.Drunk;
    }
}
