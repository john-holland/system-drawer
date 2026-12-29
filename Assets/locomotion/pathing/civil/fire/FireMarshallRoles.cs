public static class FireMarshallRoles
{
    public const string Marshall = "fire_marshall";
    public const string Aide = "fire_marshall_aide";
    public const string EgressMain = "egress_main";
    public const string EgressFire = "egress_fire";
}

[System.Serializable]
public sealed class FireEgressDefinition
{
    public string egressId = FireMarshallRoles.EgressMain;
    public float requiredClearWidth = 1.2f;
    public float measuredClearWidth = 1.2f;
    public bool blocked;

    public bool IsClear => !blocked && measuredClearWidth + 0.001f >= requiredClearWidth;
}
