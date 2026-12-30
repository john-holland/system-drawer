using UnityEngine;

public enum FireMarshallJusticeMode
{
    Subdue = 0,
    StopFire = 1,
    Yell = 2,
    Requisition = 3,
    Confiscate = 4,
    Convince = 5
}

/// <summary>Fire marshall justice action during inspection or suppression.</summary>
[System.Serializable]
public class FireMarshallJusticeCard : JusticeCard
{
    public FireMarshallJusticeMode mode = FireMarshallJusticeMode.Yell;
    public GameObject building;
    public GameObject target;
    public string itemId;
    public string promptSelection;
    public float fineAmount;
    public string formId;

    public FireMarshallJusticeCard()
    {
        isJusticeGoal = true;
        isCivilGoal = true;
        physicalPathingTag = "fire_marshall";
        traversabilityTag = "fire_marshall";
        defaultFleeUnlessTriggered = false;
    }

    public static FireMarshallJusticeCard Generate(FireMarshallJusticeMode mode, GameObject building)
    {
        var card = new FireMarshallJusticeCard
        {
            mode = mode,
            building = building,
            hazardTarget = building,
            sectionName = "fire_marshall_justice",
            description = mode.ToString(),
            isJusticeGoal = true,
            isCivilGoal = true
        };
        card.ApplyMode();
        return card;
    }

    public void ApplyMode()
    {
        switch (mode)
        {
            case FireMarshallJusticeMode.Subdue:
                justiceAction = JusticeAction.Arrest;
                violenceThreshold01 = 0.4f;
                break;
            case FireMarshallJusticeMode.StopFire:
                justiceAction = JusticeAction.ShutOffHeat;
                violenceThreshold01 = 0.85f;
                break;
            case FireMarshallJusticeMode.Yell:
                justiceAction = JusticeAction.CallAuthorities;
                violenceThreshold01 = 0.95f;
                break;
            case FireMarshallJusticeMode.Requisition:
                justiceAction = JusticeAction.SecureArea;
                violenceThreshold01 = 0.8f;
                break;
            case FireMarshallJusticeMode.Confiscate:
                justiceAction = JusticeAction.Evict;
                violenceThreshold01 = 0.7f;
                if (string.IsNullOrEmpty(formId))
                    formId = "fire_marshall_notice";
                break;
            default:
                justiceAction = JusticeAction.Deescalate;
                violenceThreshold01 = 0.9f;
                break;
        }
    }

    public static FireMarshallJusticeMode ParseMode(string mode)
    {
        if (string.IsNullOrEmpty(mode))
            return FireMarshallJusticeMode.Yell;
        if (System.Enum.TryParse(mode, true, out FireMarshallJusticeMode parsed))
            return parsed;
        return FireMarshallJusticeMode.Yell;
    }
}
