using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEngine;

/// <summary>Writes one calendar event per inspection step.</summary>
public static class FireMarshallInspectionNarrativeSchedulerEvents
{
    public static List<NarrativeCalendarEvent> Write(NarrativeCalendarAsset calendar, FireMarshallInspectionCard card, float startSeconds)
    {
        var written = new List<NarrativeCalendarEvent>();
        if (card == null)
            return written;
        Add(written, calendar, card, "route", startSeconds);
        for (int i = 0; i < card.promptSelections.Count; i++)
            Add(written, calendar, card, "prompt:" + card.promptSelections[i], startSeconds + 30f * (i + 1));
        for (int i = 0; i < card.visibilityFlags.Count; i++)
            Add(written, calendar, card, "visibility:" + card.visibilityFlags[i], startSeconds + 30f * (card.promptSelections.Count + i + 1));
        for (int i = 0; i < card.egressIds.Count; i++)
            Add(written, calendar, card, "egress:" + card.egressIds[i], startSeconds + 30f * (card.promptSelections.Count + card.visibilityFlags.Count + i + 1));
        return written;
    }

    static void Add(List<NarrativeCalendarEvent> written, NarrativeCalendarAsset calendar, FireMarshallInspectionCard card, string step, float seconds)
    {
        var ev = new NarrativeCalendarEvent
        {
            title = "fire_marshall_" + step,
            notes = card.formId,
            durationSeconds = 30
        };
        written.Add(ev);
        if (calendar != null)
            calendar.events.Add(ev);
    }
}
