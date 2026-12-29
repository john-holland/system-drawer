using System;
using UnityEditor;
using UnityEngine;

public sealed class ScheduleWindow : EditorWindow
{
    ScheduleBook _book;
    int _tab;
    int _year = 2026;
    int _month = 12;
    int _weekStartDay = 28;
    string _selectedShiftId;
    Vector2 _scroll;
    Vector2 _propScroll;
    int _staffPerShift = 1;
    string _timeOffEdit = "";
    string _staffEdit = "";

    static readonly string[] Tabs = { "Week", "Month", "Round robin auto fill" };
    static readonly string[] DayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

    [MenuItem("Window/System Drawer/Schedule")]
    public static void Open()
    {
        GetWindow<ScheduleWindow>("Schedule");
    }

    void OnGUI()
    {
        _book = (ScheduleBook)EditorGUILayout.ObjectField("Schedule Book", _book, typeof(ScheduleBook), true);
        if (_book == null)
            return;
        _tab = GUILayout.Toolbar(_tab, Tabs);
        EditorGUILayout.BeginHorizontal();
        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandWidth(true));
        if (_tab == 0)
            DrawWeek();
        else if (_tab == 1)
            DrawMonth();
        else
            DrawRoundRobin();
        EditorGUILayout.EndScrollView();
        DrawPropertyPanel();
        EditorGUILayout.EndHorizontal();
    }

    void DrawWeek()
    {
        DateTime start = new DateTime(_year, _month, Mathf.Clamp(_weekStartDay, 1, DateTime.DaysInMonth(_year, _month)));
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(48);
        for (int d = 0; d < 7; d++)
            GUILayout.Label(DayNames[(int)start.AddDays(d).DayOfWeek], GUILayout.Width(90));
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("+", GUILayout.Width(24)))
            AddAt(start, 8 * 60);

        for (int hour = 0; hour < 24; hour++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(hour.ToString("00") + ":00", GUILayout.Width(48));
            for (int d = 0; d < 7; d++)
            {
                DateTime day = start.AddDays(d);
                DrawHourCell(day, hour);
            }
            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("+", GUILayout.Width(24)))
            AddAt(start, 17 * 60);
    }

    void DrawHourCell(DateTime day, int hour)
    {
        int minute = hour * 60;
        ScheduleShift shift = _book.FindAt(day.Year, day.Month, day.Day, minute);
        Rect rect = GUILayoutUtility.GetRect(90, 36);
        Color prev = GUI.color;
        if (shift != null && shift.shiftId == _selectedShiftId)
            GUI.color = new Color(0.6f, 0.8f, 1f);
        GUI.Box(rect, shift != null ? FormatMinute(shift.startMinute) + " " + shift.name : "");
        GUI.color = prev;
        if (shift != null)
        {
            Rect top = new Rect(rect.xMax - 10, rect.y, 8, 8);
            Rect bot = new Rect(rect.xMax - 10, rect.yMax - 8, 8, 8);
            GUI.Box(top, "");
            GUI.Box(bot, "");
            HandleGrab(shift, top, true);
            HandleGrab(shift, bot, false);
        }
        if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition) && shift != null)
        {
            _selectedShiftId = shift.shiftId;
            Event.current.Use();
            Repaint();
        }
    }

    void HandleGrab(ScheduleShift shift, Rect grab, bool top)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDrag && grab.Contains(e.mousePosition))
        {
            int delta = e.delta.y > 0 ? 5 : e.delta.y < 0 ? -5 : 0;
            if (delta == 0)
                return;
            if (top)
                _book.SetHours(shift.shiftId, shift.startMinute + delta, shift.endMinute, 0f);
            else
                _book.SetHours(shift.shiftId, shift.startMinute, shift.endMinute + delta, 0f);
            e.Use();
        }
    }

    void DrawMonth()
    {
        int days = DateTime.DaysInMonth(_year, _month);
        int first = (int)new DateTime(_year, _month, 1).DayOfWeek;
        for (int r = 0; r < 6; r++)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < 7; c++)
            {
                int dayNum = r * 7 + c - first + 1;
                EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.MinHeight(70), GUILayout.Width(90));
                if (dayNum >= 1 && dayNum <= days)
                {
                    EditorGUILayout.LabelField(dayNum.ToString());
                    if (GUILayout.Button("+", GUILayout.Width(24)))
                        _book.AddShift(_year, _month, dayNum, 9 * 60, 17 * 60, "shift", 0f);
                    for (int i = 0; i < _book.shifts.Count; i++)
                    {
                        ScheduleShift s = _book.shifts[i];
                        if (s == null || s.day != dayNum || s.month != _month || s.year != _year)
                            continue;
                        if (GUILayout.Button(s.name))
                            _selectedShiftId = s.shiftId;
                        string edited = EditorGUILayout.TextField(s.name);
                        if (edited != s.name)
                        {
                            s.name = edited;
                            _book.Record(0f, "month-edit", s.shiftId, s.name);
                        }
                    }
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    void DrawRoundRobin()
    {
        _staffPerShift = EditorGUILayout.IntField("Staff per shift", _staffPerShift);
        _staffEdit = EditorGUILayout.TextField("Add staff", _staffEdit);
        if (GUILayout.Button("Add staff") && !string.IsNullOrEmpty(_staffEdit))
        {
            _book.staffPool.Add(_staffEdit);
            _staffEdit = "";
        }
        _timeOffEdit = EditorGUILayout.TextField("Time off", _timeOffEdit);
        if (GUILayout.Button("Add time off") && !string.IsNullOrEmpty(_timeOffEdit))
        {
            _book.timeOff.Add(_timeOffEdit);
            _timeOffEdit = "";
        }
        EditorGUILayout.LabelField("Time-off personnel");
        for (int i = 0; i < _book.timeOff.Count; i++)
            EditorGUILayout.LabelField(_book.timeOff[i]);
        if (GUILayout.Button("Round robin auto fill"))
            _book.RoundRobinFill(_staffPerShift, 0f);
    }

    void DrawPropertyPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(240));
        _propScroll = EditorGUILayout.BeginScrollView(_propScroll);
        EditorGUILayout.LabelField("Shift", EditorStyles.boldLabel);
        ScheduleShift selected = _book.Find(_selectedShiftId);
        if (selected == null)
        {
            EditorGUILayout.HelpBox("Select an hour component.", MessageType.Info);
        }
        else
        {
            selected.name = EditorGUILayout.TextField("Name", selected.name);
            int start = EditorGUILayout.IntField("Start minute", selected.startMinute);
            int end = EditorGUILayout.IntField("End minute", selected.endMinute);
            if (start != selected.startMinute || end != selected.endMinute)
                _book.SetHours(selected.shiftId, start, end, 0f);
            EditorGUILayout.LabelField("Staff");
            for (int i = 0; i < selected.staff.Count; i++)
                selected.staff[i] = EditorGUILayout.TextField(selected.staff[i]);
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    void AddAt(DateTime day, int minute)
    {
        ScheduleShift shift = _book.AddShift(day.Year, day.Month, day.Day, minute, minute + 60, "shift", 0f);
        _selectedShiftId = shift.shiftId;
    }

    static string FormatMinute(int minute)
    {
        return (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
    }
}
