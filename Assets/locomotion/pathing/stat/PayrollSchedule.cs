using System;
using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEngine;

public enum PayPeriod
{
    Weekly = 0,
    Biweekly = 1,
    Semimonthly = 2,
    Monthly = 3
}

[AddComponentMenu("Locomotion/Civil/Payroll Schedule")]
public sealed class PayrollSchedule : MonoBehaviour
{
    public PayrollBook book;
    public NarrativeCalendarAsset calendar;
    public TaxRetinue retinue;
    public CentralMonitaryIndex index;
    public EconomicReviewPlatform platform;
    public string governmentPartyId = "irs";
    public NarrativeDateTime anchor = new NarrativeDateTime(2026, 1, 1, 9, 0, 0);
    public NarrativeDateTime through = new NarrativeDateTime(2026, 1, 31, 9, 0, 0);
    public PayPeriod period = PayPeriod.Biweekly;

    public static int PeriodsPerYear(PayPeriod period)
    {
        switch (period)
        {
            case PayPeriod.Weekly: return 52;
            case PayPeriod.Biweekly: return 26;
            case PayPeriod.Semimonthly: return 24;
            default: return 12;
        }
    }

    public int Arm(ICollection<string> triggered)
    {
        if (book == null || calendar == null)
            return 0;
        if (calendar.events == null)
            calendar.events = new List<NarrativeCalendarEvent>();
        bool skipFired = book.safeguards == null || book.safeguards.On(book.safeguards.skipTriggeredInstants);
        RemoveUntriggered(triggered);
        int written = 0;
        NarrativeDateTime cursor = anchor;
        int guard = 0;
        while (cursor.CompareTo(through) <= 0 && guard < 400)
        {
            guard++;
            float seconds = NarrativeCalendarMath.DateTimeToSeconds(cursor);
            string payId = "payroll:" + book.companyId + ":" + seconds.ToString("0");
            string remitId = "payroll-remit:" + book.companyId + ":" + seconds.ToString("0");
            if (!skipFired || triggered == null || !triggered.Contains(payId))
            {
                calendar.events.Add(PayEvent(payId, cursor, seconds));
                written++;
            }
            if (!skipFired || triggered == null || !triggered.Contains(remitId))
            {
                calendar.events.Add(RemitEvent(remitId, cursor.AddSeconds(86400), seconds));
                written++;
            }
            cursor = Advance(cursor);
        }
        written += ArmOneTime(triggered, skipFired);
        return written;
    }

    int ArmOneTime(ICollection<string> triggered, bool skipFired)
    {
        int written = 0;
        if (book.employees == null)
            return 0;
        for (int i = 0; i < book.employees.Count; i++)
        {
            PayrollEmployee person = book.employees[i];
            if (person?.perks == null)
                continue;
            for (int p = 0; p < person.perks.Count; p++)
            {
                PerkInpaint perk = person.perks[p];
                if (perk == null || !perk.Posts || perk.eventType != PerkEventType.OneTime)
                    continue;
                string id = "payroll-perk:" + book.companyId + ":" + perk.perkId;
                if (skipFired && triggered != null && triggered.Contains(id))
                    continue;
                if (HasEvent(id))
                    continue;
                calendar.events.Add(new NarrativeCalendarEvent
                {
                    id = id,
                    title = perk.perkId,
                    startDateTime = perk.when,
                    tags = new List<string> { "payroll-perk", book.companyId, perk.perkId },
                    actions = new List<NarrativeActionSpec>
                    {
                        new PayrollPerkAction { book = book, perk = perk.Clone(), narrativeSeconds = NarrativeCalendarMath.DateTimeToSeconds(perk.when) }
                    }
                });
                written++;
            }
        }
        return written;
    }

    NarrativeCalendarEvent PayEvent(string id, NarrativeDateTime when, float seconds)
    {
        var frozen = new List<PayrollEmployee>();
        if (book.employees != null)
            for (int i = 0; i < book.employees.Count; i++)
                if (book.employees[i] != null)
                    frozen.Add(book.employees[i].Clone());
        return new NarrativeCalendarEvent
        {
            id = id,
            title = "Payroll " + book.companyId,
            startDateTime = when,
            tags = new List<string> { "payroll", book.companyId },
            actions = new List<NarrativeActionSpec>
            {
                new PayrollPostAction
                {
                    book = book,
                    frozen = frozen,
                    narrativeSeconds = seconds,
                    periodsPerYear = PeriodsPerYear(period),
                    retinue = retinue
                }
            }
        };
    }

    NarrativeCalendarEvent RemitEvent(string id, NarrativeDateTime when, float seconds)
    {
        return new NarrativeCalendarEvent
        {
            id = id,
            title = "Remit " + book.companyId,
            startDateTime = when,
            tags = new List<string> { "payroll-remit", book.companyId },
            actions = new List<NarrativeActionSpec>
            {
                new PayrollRemitAction
                {
                    book = book,
                    index = index,
                    fromParty = book.companyId,
                    toParty = governmentPartyId,
                    narrativeSeconds = seconds + 86400f
                }
            }
        };
    }

    void RemoveUntriggered(ICollection<string> triggered)
    {
        for (int i = calendar.events.Count - 1; i >= 0; i--)
        {
            NarrativeCalendarEvent evt = calendar.events[i];
            if (evt == null || evt.tags == null)
                continue;
            bool mine = evt.tags.Contains("payroll") || evt.tags.Contains("payroll-remit") || evt.tags.Contains("payroll-perk");
            if (!mine || !evt.tags.Contains(book.companyId))
                continue;
            if (triggered != null && triggered.Contains(evt.id))
                continue;
            calendar.events.RemoveAt(i);
        }
    }

    bool HasEvent(string id)
    {
        for (int i = 0; i < calendar.events.Count; i++)
            if (calendar.events[i] != null && calendar.events[i].id == id)
                return true;
        return false;
    }

    NarrativeDateTime Advance(NarrativeDateTime cursor)
    {
        if (period == PayPeriod.Monthly)
            return NarrativeDateTime.FromDateTimeUtc(cursor.ToDateTimeUtc().AddMonths(1));
        int days = period == PayPeriod.Weekly ? 7 : period == PayPeriod.Biweekly ? 14 : 15;
        return cursor.AddSeconds(days * 86400d);
    }
}
