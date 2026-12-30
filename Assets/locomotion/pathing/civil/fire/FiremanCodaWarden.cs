using System.Collections.Generic;
using UnityEngine;

/// <summary>On-shift coda: sober, clear conflicting schedule, availability from station distance.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Fireman Coda Warden")]
public sealed class FiremanCodaWarden : MonoBehaviour
{
    public FirehouseBioRhythm bio;
    [Range(0f, 1f)] public float availability01 = 1f;
    public List<BehaviorTreeGoal> clearedGoals = new List<BehaviorTreeGoal>();

    void Awake()
    {
        if (bio == null)
            bio = GetComponent<FirehouseBioRhythm>() ?? GetComponentInParent<FirehouseBioRhythm>();
    }

    public float Score(FireFighterCard duty, BehaviorTreeGoal goal, Vector3 stationWorld)
    {
        if (duty == null)
            return 0f;
        bool ignore = goal != null && goal.ignoreCoda;
        if (duty.onShift && !ignore)
        {
            if (duty.arrangement == FireFighterArrangement.Drunk)
            {
                duty.arrangement = FireFighterArrangement.Idle;
                duty.sober = true;
            }
            else
                duty.sober = true;
            if (goal != null && IsConflicting(goal, duty))
            {
                clearedGoals.Add(goal);
                duty.arrangement = FireFighterArrangement.Responding;
            }
        }
        float distance = Vector3.Distance(duty.worldPosition, stationWorld);
        bool interruptible = duty.arrangement != FireFighterArrangement.OnFire;
        availability01 = Mathf.Clamp01((interruptible ? 1f : 0.2f) * (1f / (1f + distance * 0.05f)));
        return availability01;
    }

    static bool IsConflicting(BehaviorTreeGoal goal, FireFighterCard duty)
    {
        if (goal == null || duty == null)
            return false;
        if (goal.type == GoalType.Eat && duty.arrangement == FireFighterArrangement.Eating)
            return true;
        if (goal.type == GoalType.Toilet && duty.arrangement == FireFighterArrangement.Pooping)
            return true;
        return duty.arrangement == FireFighterArrangement.WatchingTv || duty.arrangement == FireFighterArrangement.Drunk;
    }
}
