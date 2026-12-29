using UnityEngine;

/// <summary>Assesses parking pose, opening distance, and whether a ladder truck must stay on the pullout.</summary>
public static class FireLadderReach
{
    public static Vector3 AssessParkWorld(GameObject burningBuilding, Vector3 fallback)
    {
        if (burningBuilding == null)
            return fallback;
        return burningBuilding.transform.position - burningBuilding.transform.forward * 8f;
    }

    public static float OpeningDistance(Vector3 parkWorld, Vector3 openingWorld)
    {
        return Vector3.Distance(parkWorld, openingWorld);
    }

    public static bool LadderRequired(float actorReachMeters, float ladderLengthMeters, float distanceMeters)
    {
        return distanceMeters > actorReachMeters + Mathf.Max(0f, ladderLengthMeters);
    }

    public static FiremanDispatcherCallinRequestCard Prebake(
        FiremanDispatcherCallinRequestCard card,
        GameObject burningBuilding,
        Vector3 openingWorld,
        float ladderLengthMeters)
    {
        if (card == null)
            card = FiremanDispatcherCallinRequestCard.Generate(null);
        card.parkWorld = AssessParkWorld(burningBuilding, openingWorld);
        float distance = OpeningDistance(card.parkWorld, openingWorld);
        card.ladderRequired = LadderRequired(card.actorReachMeters, ladderLengthMeters, distance);
        return card;
    }
}
