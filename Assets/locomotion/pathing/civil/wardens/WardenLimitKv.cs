using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Key/value row for ConversationBus / LawTravelAgent <c>new+!</c> limit tables.</summary>
[Serializable]
public sealed class WardenLimitKv
{
    public string key;
    [Range(0f, 1f)] public float value01 = 0.5f;

    public static bool TryRead(List<WardenLimitKv> limits, string key, out float value01)
    {
        value01 = 0f;
        if (limits == null || string.IsNullOrEmpty(key))
            return false;
        for (int i = 0; i < limits.Count; i++)
        {
            WardenLimitKv row = limits[i];
            if (row != null && string.Equals(row.key, key, StringComparison.OrdinalIgnoreCase))
            {
                value01 = row.value01;
                return true;
            }
        }
        return false;
    }

    public static void Write(List<WardenLimitKv> limits, string key, float value01)
    {
        if (limits == null || string.IsNullOrEmpty(key))
            return;
        for (int i = 0; i < limits.Count; i++)
        {
            WardenLimitKv row = limits[i];
            if (row != null && string.Equals(row.key, key, StringComparison.OrdinalIgnoreCase))
            {
                row.value01 = Mathf.Clamp01(value01);
                return;
            }
        }
        limits.Add(new WardenLimitKv { key = key, value01 = Mathf.Clamp01(value01) });
    }
}
