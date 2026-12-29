using UnityEngine;

/// <summary>In-game schedule viewer bound to a computer webtop station.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Persona/Schedule Viewer")]
public sealed class ScheduleViewer : MonoBehaviour
{
    public ComputerPeripheryStation webtop;
    public ScheduleBook book;
    public string selectedShiftId;
    public int selectedHour;
    public bool open;

    void Awake()
    {
        if (webtop == null)
            webtop = GetComponent<ComputerPeripheryStation>();
        if (book == null)
            book = GetComponent<ScheduleBook>() ?? FindFirstObjectByType<ScheduleBook>();
        Continuuuum.Telecom.TelecomUnityBridge.ScheduleHandler = HandleBridge;
    }

    void OnDestroy()
    {
        if (Continuuuum.Telecom.TelecomUnityBridge.ScheduleHandler == HandleBridge)
            Continuuuum.Telecom.TelecomUnityBridge.ScheduleHandler = null;
    }

    string HandleBridge(string payload)
    {
        if (!string.IsNullOrEmpty(payload) && payload.IndexOf("\"op\":\"save\"", System.StringComparison.Ordinal) >= 0)
            ApplyWebtopBook(payload);
        if (book == null)
            return "{}";
        return JsonUtility.ToJson(new ScheduleBookDto
        {
            shifts = book.shifts,
            staffPool = book.staffPool,
            timeOff = book.timeOff,
            history = book.history,
            roundRobinCursor = book.roundRobinCursor
        });
    }

    public void OpenViewer()
    {
        open = true;
        book?.LoadFromStore();
    }

    public ScheduleShift SelectHour(int year, int month, int day, int minute)
    {
        selectedHour = ScheduleBook.SnapFive(minute);
        ScheduleShift shift = book != null ? book.FindAt(year, month, day, selectedHour) : null;
        selectedShiftId = shift != null ? shift.shiftId : null;
        return shift;
    }

    public void ApplyWebtopEdit(string json)
    {
        ApplyWebtopBook(json);
    }

    public void ApplyWebtopBook(string json)
    {
        if (book == null || string.IsNullOrEmpty(json))
            return;
        ScheduleBridgeRequest req = JsonUtility.FromJson<ScheduleBridgeRequest>(json);
        ScheduleBookDto dto = req != null && req.book != null && req.book.shifts != null ? req.book : JsonUtility.FromJson<ScheduleBookDto>(json);
        if (dto == null)
            return;
        if (dto.shifts != null)
            book.shifts = dto.shifts;
        if (dto.staffPool != null)
            book.staffPool = dto.staffPool;
        if (dto.timeOff != null)
            book.timeOff = dto.timeOff;
        if (dto.history != null)
            book.history = dto.history;
        book.roundRobinCursor = dto.roundRobinCursor;
        book.Record(Time.time, "webtop", selectedShiftId, "save");
        book.Persist();
        GameInstanceStore.Instance?.Enqueue(new InstanceAction { kind = "schedule", payloadJson = json });
    }
}

[System.Serializable]
public sealed class ScheduleBridgeRequest
{
    public string op;
    public ScheduleBookDto book;
}
