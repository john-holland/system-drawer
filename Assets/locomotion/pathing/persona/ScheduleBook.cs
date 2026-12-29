using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ScheduleShift
{
    public string shiftId;
    public string name;
    public int year = 2025;
    public int month = 1;
    public int day = 1;
    public int startMinute;
    public int endMinute = 60;
    public List<string> staff = new List<string>();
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
            year = year,
            month = month,
            day = day,
            startMinute = SnapFive(startMinute),
            endMinute = SnapFive(Mathf.Max(endMinute, startMinute + 5))
        };
        shifts.Add(shift);
        Record(narrativeSeconds, "add", shift.shiftId, shift.name);
        Persist();
        return shift;
    }

    public void SetHours(string shiftId, int startMinute, int endMinute, float narrativeSeconds)
    {
        ScheduleShift shift = Find(shiftId);
        if (shift == null)
            return;
        shift.startMinute = SnapFive(startMinute);
        shift.endMinute = SnapFive(Mathf.Max(endMinute, shift.startMinute + 5));
        Record(narrativeSeconds, "hours", shiftId, shift.startMinute + "-" + shift.endMinute);
        Persist();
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
        int snapped = SnapFive(minute);
        for (int i = 0; i < shifts.Count; i++)
        {
            ScheduleShift s = shifts[i];
            if (s == null)
                continue;
            if (s.year == year && s.month == month && s.day == day && snapped >= s.startMinute && snapped < s.endMinute)
                return s;
        }
        return null;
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
            if (shift == null)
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
