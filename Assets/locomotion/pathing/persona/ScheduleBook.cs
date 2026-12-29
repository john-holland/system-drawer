using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ScheduleShift
{
    public string shiftId;
    public string name;
    public string kind = "shift";
    public int year = 2025;
    public int month = 1;
    public int day = 1;
    public int startMinute;
    public int durationMinutes;
    public int endMinute = 60;
    public List<string> staff = new List<string>();

    public int EndMinute
    {
        get { return startMinute + DurationMinutes; }
    }

    public int DurationMinutes
    {
        get
        {
            if (durationMinutes > 0)
                return durationMinutes;
            return Mathf.Max(5, endMinute - startMinute);
        }
    }

    public void EnsureTiming()
    {
        startMinute = ScheduleBook.SnapFive(startMinute);
        int duration = durationMinutes > 0 ? durationMinutes : Mathf.Max(5, endMinute - startMinute);
        durationMinutes = ScheduleBook.SnapFive(Mathf.Max(5, duration));
        if (startMinute + durationMinutes > 24 * 60)
            durationMinutes = Mathf.Max(5, 24 * 60 - startMinute);
        endMinute = startMinute + durationMinutes;
    }
}

[Serializable]
public sealed class ScheduleHistoryStamp
{
    public float narrativeSeconds;
    public string action;
    public string shiftId;
    public string detail;
}

/// <summary>Staff schedule with 5-minute times, time-off exclusions, and edit history.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Persona/Schedule Book")]
public sealed class ScheduleBook : MonoBehaviour
{
    public List<ScheduleShift> shifts = new List<ScheduleShift>();
    public List<string> staffPool = new List<string>();
    public List<string> timeOff = new List<string>();
    public List<ScheduleHistoryStamp> history = new List<ScheduleHistoryStamp>();
    public int roundRobinCursor;

    public static int SnapFive(int minute)
    {
        int snapped = Mathf.RoundToInt(minute / 5f) * 5;
        return Mathf.Clamp(snapped, 0, 24 * 60);
    }

    public ScheduleShift AddShift(int year, int month, int day, int startMinute, int endMinute, string name, float narrativeSeconds)
    {
        var shift = new ScheduleShift
        {
            shiftId = Guid.NewGuid().ToString("N"),
            name = string.IsNullOrEmpty(name) ? "shift" : name,
            kind = "shift",
            year = year,
            month = month,
            day = day,
            startMinute = SnapFive(startMinute),
            durationMinutes = SnapFive(Mathf.Max(5, endMinute - startMinute)),
            endMinute = SnapFive(Mathf.Max(endMinute, startMinute + 5))
        };
        shift.EnsureTiming();
        shifts.Add(shift);
        SortByTime();
        Record(narrativeSeconds, "add", shift.shiftId, shift.name);
        Persist();
        return shift;
    }

    public void SetHours(string shiftId, int startMinute, int endMinute, float narrativeSeconds)
    {
        SetHours(shiftId, startMinute, endMinute, narrativeSeconds, true);
    }

    public void SetHours(string shiftId, int startMinute, int endMinute, float narrativeSeconds, bool persist)
    {
        ScheduleShift shift = Find(shiftId);
        if (shift == null)
            return;
        shift.startMinute = SnapFive(startMinute);
        shift.durationMinutes = SnapFive(Mathf.Max(5, endMinute - shift.startMinute));
        shift.endMinute = shift.startMinute + shift.durationMinutes;
        shift.EnsureTiming();
        SortByTime();
        Record(narrativeSeconds, "hours", shiftId, shift.startMinute + "+" + shift.durationMinutes);
        if (persist)
            Persist();
    }

    public void SetSpan(string shiftId, int startMinute, int durationMinutes, float narrativeSeconds)
    {
        SetSpan(shiftId, startMinute, durationMinutes, narrativeSeconds, true);
    }

    public void SetSpan(string shiftId, int startMinute, int durationMinutes, float narrativeSeconds, bool persist)
    {
        ScheduleShift shift = Find(shiftId);
        if (shift == null)
            return;
        shift.startMinute = SnapFive(startMinute);
        shift.durationMinutes = SnapFive(Mathf.Max(5, durationMinutes));
        shift.EnsureTiming();
        SortByTime();
        Record(narrativeSeconds, "hours", shiftId, shift.startMinute + "+" + shift.durationMinutes);
        if (persist)
            Persist();
    }

    public void NormalizeShifts()
    {
        for (int i = 0; i < shifts.Count; i++)
        {
            if (shifts[i] != null)
                shifts[i].EnsureTiming();
        }
        SortByTime();
    }

    public ScheduleShift Find(string shiftId)
    {
        for (int i = 0; i < shifts.Count; i++)
        {
            if (shifts[i] != null && shifts[i].shiftId == shiftId)
                return shifts[i];
        }
        return null;
    }

    public ScheduleShift FindAt(int year, int month, int day, int minute)
    {
        return FindAt(year, month, day, minute, null);
    }

    public ScheduleShift FindAt(int year, int month, int day, int minute, string kind)
    {
        int snapped = SnapFive(minute);
        ScheduleShift fallback = null;
        for (int i = 0; i < shifts.Count; i++)
        {
            ScheduleShift s = shifts[i];
            if (s == null)
                continue;
            s.EnsureTiming();
            if (s.year != year || s.month != month || s.day != day || snapped < s.startMinute || snapped >= s.EndMinute)
                continue;
            string shiftKind = string.IsNullOrEmpty(s.kind) ? "shift" : s.kind;
            if (!string.IsNullOrEmpty(kind) && kind != "all" && shiftKind != kind)
                continue;
            if (shiftKind == "shift")
                return s;
            if (fallback == null)
                fallback = s;
        }
        return fallback;
    }

    public List<ScheduleShift> FindAllAt(int year, int month, int day, int minute, string kind)
    {
        var found = new List<ScheduleShift>();
        int snapped = SnapFive(minute);
        for (int i = 0; i < shifts.Count; i++)
        {
            ScheduleShift s = shifts[i];
            if (s == null)
                continue;
            s.EnsureTiming();
            if (s.year != year || s.month != month || s.day != day || snapped < s.startMinute || snapped >= s.EndMinute)
                continue;
            string shiftKind = string.IsNullOrEmpty(s.kind) ? "shift" : s.kind;
            if (!string.IsNullOrEmpty(kind) && kind != "all" && shiftKind != kind)
                continue;
            found.Add(s);
        }
        found.Sort(CompareShiftTime);
        return found;
    }

    public static bool Overlaps(ScheduleShift a, ScheduleShift b)
    {
        if (a == null || b == null || a.shiftId == b.shiftId)
            return false;
        if (a.year != b.year || a.month != b.month || a.day != b.day)
            return false;
        a.EnsureTiming();
        b.EnsureTiming();
        return a.startMinute < b.EndMinute && b.startMinute < a.EndMinute;
    }

    public int OverlapLane(ScheduleShift shift)
    {
        if (shift == null)
            return 0;
        var day = new List<ScheduleShift>();
        for (int i = 0; i < shifts.Count; i++)
        {
            ScheduleShift s = shifts[i];
            if (s != null && s.year == shift.year && s.month == shift.month && s.day == shift.day)
                day.Add(s);
        }
        day.Sort(CompareShiftTime);
        var lanes = new Dictionary<string, int>();
        for (int i = 0; i < day.Count; i++)
        {
            int lane = 0;
            for (int j = 0; j < i; j++)
            {
                if (!Overlaps(day[i], day[j]))
                    continue;
                int prev = 0;
                lanes.TryGetValue(day[j].shiftId, out prev);
                lane = Mathf.Max(lane, prev + 1);
            }
            lanes[day[i].shiftId] = lane;
        }
        int result;
        return lanes.TryGetValue(shift.shiftId, out result) ? result : 0;
    }

    public void SortByTime()
    {
        shifts.Sort(CompareShiftTime);
    }

    static int CompareShiftTime(ScheduleShift a, ScheduleShift b)
    {
        if (a == null && b == null)
            return 0;
        if (a == null)
            return 1;
        if (b == null)
            return -1;
        int cmp = a.year.CompareTo(b.year);
        if (cmp != 0)
            return cmp;
        cmp = a.month.CompareTo(b.month);
        if (cmp != 0)
            return cmp;
        cmp = a.day.CompareTo(b.day);
        if (cmp != 0)
            return cmp;
        cmp = a.startMinute.CompareTo(b.startMinute);
        if (cmp != 0)
            return cmp;
        return a.DurationMinutes.CompareTo(b.DurationMinutes);
    }

    public static bool IsStaffShift(ScheduleShift shift)
    {
        return shift != null && (string.IsNullOrEmpty(shift.kind) || shift.kind == "shift");
    }

    public void MergeConversationShifts(List<ScheduleShift> conversationShifts)
    {
        for (int i = shifts.Count - 1; i >= 0; i--)
        {
            ScheduleShift s = shifts[i];
            if (s != null && !string.IsNullOrEmpty(s.shiftId) && s.shiftId.StartsWith("cta:", StringComparison.Ordinal))
                shifts.RemoveAt(i);
        }
        if (conversationShifts == null)
            return;
        for (int i = 0; i < conversationShifts.Count; i++)
        {
            if (conversationShifts[i] != null)
                shifts.Add(conversationShifts[i]);
        }
        SortByTime();
    }

    public bool IsTimeOff(string personaKey)
    {
        if (string.IsNullOrEmpty(personaKey))
            return false;
        for (int i = 0; i < timeOff.Count; i++)
        {
            if (string.Equals(timeOff[i], personaKey, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public void RoundRobinFill(int staffPerShift, float narrativeSeconds)
    {
        var eligible = new List<string>();
        for (int i = 0; i < staffPool.Count; i++)
        {
            if (!IsTimeOff(staffPool[i]))
                eligible.Add(staffPool[i]);
        }
        if (eligible.Count == 0)
            return;
        int need = Mathf.Max(1, staffPerShift);
        for (int s = 0; s < shifts.Count; s++)
        {
            ScheduleShift shift = shifts[s];
            if (!IsStaffShift(shift))
                continue;
            shift.staff.Clear();
            for (int n = 0; n < need; n++)
            {
                string pick = eligible[roundRobinCursor % eligible.Count];
                roundRobinCursor++;
                if (!shift.staff.Contains(pick))
                    shift.staff.Add(pick);
            }
            Record(narrativeSeconds, "round-robin", shift.shiftId, string.Join(",", shift.staff));
        }
        Persist();
    }

    public void Record(float narrativeSeconds, string action, string shiftId, string detail)
    {
        history.Add(new ScheduleHistoryStamp
        {
            narrativeSeconds = narrativeSeconds,
            action = action,
            shiftId = shiftId,
            detail = detail
        });
    }

    public string ToJson() => JsonUtility.ToJson(this);

    public void Persist()
    {
        GameInstanceStore store = GameInstanceStore.Instance;
        if (store == null)
            return;
        store.StorePayload("schedule", JsonUtility.ToJson(new ScheduleBookDto
        {
            shifts = shifts,
            staffPool = staffPool,
            timeOff = timeOff,
            history = history,
            roundRobinCursor = roundRobinCursor
        }));
        store.SaveClientGameInstance("schedule", store.saveMode);
    }

    public void LoadFromStore()
    {
        GameInstanceStore store = GameInstanceStore.Instance;
        if (store == null)
            return;
        GameInstanceRecord rec = store.Find("schedule");
        if (rec == null || string.IsNullOrEmpty(rec.payloadJson))
            return;
        ScheduleBookDto dto = JsonUtility.FromJson<ScheduleBookDto>(rec.payloadJson);
        if (dto == null)
            return;
        shifts = dto.shifts ?? new List<ScheduleShift>();
        staffPool = dto.staffPool ?? new List<string>();
        timeOff = dto.timeOff ?? new List<string>();
        history = dto.history ?? new List<ScheduleHistoryStamp>();
        roundRobinCursor = dto.roundRobinCursor;
        NormalizeShifts();
    }
}

[Serializable]
public sealed class ScheduleBookDto
{
    public List<ScheduleShift> shifts = new List<ScheduleShift>();
    public List<string> staffPool = new List<string>();
    public List<string> timeOff = new List<string>();
    public List<ScheduleHistoryStamp> history = new List<ScheduleHistoryStamp>();
    public int roundRobinCursor;
}
