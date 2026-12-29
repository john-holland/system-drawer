using UnityEngine;

public enum PoliceOfficerArrangement
{
    Idle = 0,
    Pooping = 1,
    Eating = 2,
    WatchingTv = 3,
    Drunk = 4,
    OnPatrol = 5,
    Responding = 6
}

/// <summary>Per-officer duty card with shift, arrangement, and paper-doll aptitudes.</summary>
[System.Serializable]
public class PoliceOfficerCard : PoliceCard
{
    public string personaKey;
    public PoliceOfficerArrangement arrangement = PoliceOfficerArrangement.Idle;
    public string mealWindowId;
    public float mealStartSeconds;
    public float mealEndSeconds;
    public bool onShift = true;
    public bool sober = true;
    public string assignedStationId;
    public Vector3 worldPosition;
    public CivilianPaperDoll paperDoll;
    [Range(0f, 1f)] public float stuckUp01 = 0.5f;

    public static PoliceOfficerCard Generate(string personaKey, PoliceOfficerArrangement arrangement = PoliceOfficerArrangement.Idle)
    {
        return new PoliceOfficerCard
        {
            duty = "officer",
            personaKey = personaKey,
            arrangement = arrangement,
            sober = arrangement != PoliceOfficerArrangement.Drunk,
            sectionName = "police_officer",
            description = arrangement.ToString(),
            isCivilGoal = true
        };
    }

    public float Axis01(int axis, float fallback = 0.55f)
    {
        if (paperDoll == null)
            return fallback;
        float[] axes = paperDoll.Expected01();
        if (axes == null || axis < 0 || axis >= axes.Length)
            return fallback;
        return axes[axis];
    }

    public float Conduct01 => Axis01(1);
    public float Authority01 => Axis01(3, 0.4f);
}
