using System;
using System.Collections.Generic;
using UnityEngine;

public enum RatingStandard
{
    Esrb = 0,
    Tv = 1,
    Movie = 2
}

/// <summary>
/// Content rating warden. Selects ESRB, TV, or Movie, and one rating on that ladder.
/// Unrated sits after AO, TV-MA, and NC-17 and warns instead of entering error mode.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Ratings Warden")]
public sealed class RatingsWarden : MonoBehaviour
{
    public const string UnratedPrefix = "OH QUACK, unrated content warning: ";

    public RatingStandard standard = RatingStandard.Esrb;
    public string rating = "T";
    public bool errorMode = true;
    public bool inError;
    public bool inUnrated;
    [Range(0f, 1f)] public float violence01;
    [Range(0f, 1f)] public float language01;
    [Range(0f, 1f)] public float sexual01;
    [Range(0f, 1f)] public float substances01;
    [Range(0f, 1f)] public float fear01;
    [Range(0f, 1f)] public float lastScore01 = 1f;
    public string lastMessage;
    public List<WardenLimitKv> limits = new List<WardenLimitKv>();

    public string[] Ladder()
    {
        switch (standard)
        {
            case RatingStandard.Tv:
                return new[] { "TV-Y", "TV-Y7", "TV-G", "TV-PG", "TV-14", "TV-MA", "Unrated" };
            case RatingStandard.Movie:
                return new[] { "G", "PG", "PG-13", "R", "NC-17", "Unrated" };
            default:
                return new[] { "E", "E10", "T", "M", "AO", "Unrated" };
        }
    }

    public float CeilingFor(string ratingName, string axis)
    {
        if (WardenLimitKv.TryRead(limits, axis, out float custom))
            return custom;
        int index = IndexOf(ratingName);
        float[] ceilings = Ceilings();
        if (index < 0)
            index = 0;
        if (index >= ceilings.Length)
            return 1f;
        return ceilings[index];
    }

    float[] Ceilings()
    {
        switch (standard)
        {
            case RatingStandard.Tv:
                return new[] { 0.10f, 0.20f, 0.30f, 0.45f, 0.65f, 0.90f, 1f };
            case RatingStandard.Movie:
                return new[] { 0.15f, 0.35f, 0.55f, 0.80f, 0.90f, 1f };
            default:
                return new[] { 0.15f, 0.30f, 0.50f, 0.75f, 0.90f, 1f };
        }
    }

    public float Allow01()
    {
        Evaluate();
        return lastScore01;
    }

    public float Evaluate()
    {
        inError = false;
        inUnrated = false;
        lastMessage = null;
        string selected = string.IsNullOrEmpty(rating) ? Ladder()[0] : rating;
        bool unratedSelected = string.Equals(selected, "Unrated", StringComparison.OrdinalIgnoreCase);
        string boundRating = unratedSelected ? TopRated() : selected;
        string axis;
        float measured;
        bool overRated = FirstOver(boundRating, out axis, out measured);
        bool overTop = FirstOver(TopRated(), out string topAxis, out float topMeasured);

        if (unratedSelected || overTop)
        {
            inUnrated = true;
            string useAxis = overTop ? topAxis : "rating";
            float useMeasured = overTop ? topMeasured : 0f;
            lastMessage = UnratedPrefix + standard + " " + useAxis + " " + useMeasured.ToString("0.###");
            lastScore01 = 1f;
            return lastScore01;
        }

        if (overRated)
        {
            lastMessage = standard + " " + selected + " " + axis + " " + measured.ToString("0.###");
            if (errorMode)
            {
                inError = true;
                lastScore01 = 0f;
                return 0f;
            }
            lastScore01 = 0.5f;
            return lastScore01;
        }

        lastScore01 = 1f;
        return lastScore01;
    }

    public string TopRated()
    {
        string[] ladder = Ladder();
        return ladder[ladder.Length - 2];
    }

    bool FirstOver(string ratingName, out string axis, out float measured)
    {
        axis = null;
        measured = 0f;
        return Over("violence01", violence01, ratingName, ref axis, ref measured)
            || Over("language01", language01, ratingName, ref axis, ref measured)
            || Over("sexual01", sexual01, ratingName, ref axis, ref measured)
            || Over("substances01", substances01, ratingName, ref axis, ref measured)
            || Over("fear01", fear01, ratingName, ref axis, ref measured);
    }

    bool Over(string axisName, float value, string ratingName, ref string axis, ref float measured)
    {
        if (value <= CeilingFor(ratingName, axisName) + 0.0001f)
            return false;
        axis = axisName;
        measured = value;
        return true;
    }

    int IndexOf(string ratingName)
    {
        string[] ladder = Ladder();
        for (int i = 0; i < ladder.Length; i++)
        {
            if (string.Equals(ladder[i], ratingName, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }
}
