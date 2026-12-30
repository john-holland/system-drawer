using UnityEngine;

/// <summary>Stop on yellow when the safe-stop score says stopping is safe; otherwise proceed.</summary>
public sealed class TrafficYellowStopNode : BehaviorTreeNode
{
    public float safeStopThreshold01 = 0.55f;
    public string lastHint;

    void Awake()
    {
        nodeType = NodeType.Action;
    }

    public override BehaviorTreeStatus Execute(BehaviorTree tree)
    {
        var ta = GetComponentInParent<TravelAgent>();
        if (ta == null)
        {
            lastHint = "no-agent";
            status = BehaviorTreeStatus.Failure;
            return status;
        }

        lastHint = (ta.trafficLightColor ?? "") + " safe=" + ta.yellowSafeStop01.ToString("0.00");
        if (ta.trafficLightColor == "red")
        {
            ta.travelSpeedScale = 0f;
            ta.holdUntilUnscaledTime = Time.unscaledTime + 0.5f;
            status = BehaviorTreeStatus.Success;
            return status;
        }

        if (ta.trafficLightColor == "yellow" && ta.yellowSafeStop01 >= safeStopThreshold01)
        {
            ta.travelSpeedScale = 0f;
            ta.holdUntilUnscaledTime = Time.unscaledTime + 0.35f;
            lastHint = "stop if you're safe";
            status = BehaviorTreeStatus.Success;
            return status;
        }

        status = BehaviorTreeStatus.Failure;
        return status;
    }
}
