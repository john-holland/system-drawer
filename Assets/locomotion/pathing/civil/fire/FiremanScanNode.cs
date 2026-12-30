using System.Collections.Generic;
using UnityEngine;

/// <summary>Reads visual sensors, keeps frustum detections, and runs location prompt search.</summary>
[AddComponentMenu("Locomotion/Civil/Fireman Scan Node")]
public sealed class FiremanScanNode : BehaviorTreeNode
{
    public List<Sensor> sensors = new List<Sensor>();
    public LocationPromptSearch search = new LocationPromptSearch();
    public string prompt;
    public LocationPromptMode mode = LocationPromptMode.Either;
    public float narrativeSeconds;
    public string matchedSubject;
    public LocationPromptHit lastHit;

    void Awake()
    {
        nodeType = NodeType.Condition;
        if (sensors.Count == 0)
            GetComponentsInChildren(true, sensors);
        if (search == null)
            search = new LocationPromptSearch();
    }

    public override BehaviorTreeStatus Execute(BehaviorTree tree)
    {
        var detections = CollectFrustum();
        lastHit = search.SearchBest(prompt, transform.position, narrativeSeconds, mode, detections);
        if (lastHit == null)
        {
            status = BehaviorTreeStatus.Failure;
            return status;
        }
        matchedSubject = lastHit.subject;
        status = BehaviorTreeStatus.Success;
        return status;
    }

    public List<LocationPromptHit> CollectFrustum()
    {
        var hits = new List<LocationPromptHit>();
        for (int i = 0; i < sensors.Count; i++)
        {
            Sensor sensor = sensors[i];
            if (sensor == null || sensor.sensorType != SensorType.Visual)
                continue;
            SensorData data = sensor.Detect();
            if (data == null || data.visualDetections == null)
                continue;
            for (int d = 0; d < data.visualDetections.Count; d++)
            {
                var vis = data.visualDetections[d];
                if (vis == null || vis.target == null)
                    continue;
                if (vis.angleFromForward > sensor.fieldOfViewDegrees * 0.5f)
                    continue;
                hits.Add(new LocationPromptHit
                {
                    sentence = vis.target.name,
                    world = vis.targetPoint,
                    timeSeconds = narrativeSeconds,
                    source = vis.target
                });
            }
        }
        return hits;
    }
}
