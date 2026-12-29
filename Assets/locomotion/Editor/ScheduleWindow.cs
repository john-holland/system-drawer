using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class ScheduleWindow : EditorWindow
{
    ScheduleBook _book;
    ConversationTravelAgent _conversationAgent;
    int _tab;
    int _year = 2026;
    int _month = 12;
    DateTime _weekStart = StartOfWeek(new DateTime(2026, 12, 28));
    string _selectedShiftId;
    Vector2 _scroll;
    Vector2 _propScroll;
    int _staffPerShift = 1;
    string _timeOffEdit = "";
    string _staffEdit = "";
    int _kindFilter;
    string _dragShiftId;
    bool _dragTop;
    float _dragStartY;
    int _dragStartMinute;
    int _dragDurationMinutes;
    string _conversationStamp;
    readonly List<SpatialUiFragment> _overlayFragments = new List<SpatialUiFragment>();
    readonly List<Rect> _dayColumns = new List<Rect>();
    readonly List<DateTime> _dayColumnDays = new List<DateTime>();
    GameObject _overlayGo;
    SpatialGenerator2D _overlay;

    static readonly string[] Tabs = { "Week", "Month", "Round robin auto fill" };
    static readonly string[] DayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    static readonly string[] KindFilters = { "All", "Shift", "Travel", "Meeting" };
    static readonly string[] ShiftTypes = { "Shift", "Travel", "Meeting" };
    static readonly string[] ShiftTypeValues = { "shift", "travel", "meeting" };
    static readonly Color ColumnLine = new Color(0xee / 255f, 0xee / 255f, 0xee / 255f, 1f);
    const float HourHeight = 36f;
    const float PixelsPerFiveMinutes = 3f;

    [MenuItem("Window/System Drawer/Schedule")]
    public static void Open()
    {
        GetWindow<ScheduleWindow>("Schedule");
    }

    void OnEnable()
    {
        wantsMouseMove = true;
        Undo.undoRedoPerformed += OnUndoRedo;
        EditorApplication.focusChanged += OnEditorFocusChanged;
        EnsureOverlay();
    }

    void OnDisable()
    {
        EndDrag(true);
        Undo.undoRedoPerformed -= OnUndoRedo;
        EditorApplication.focusChanged -= OnEditorFocusChanged;
        DestroyOverlay();
    }

    void OnLostFocus()
    {
        EndDrag(true);
    }

    void OnUndoRedo()
    {
        if (_book != null)
            _book.Persist();
        RefreshSpatialOverlay();
        Repaint();
    }

    void OnEditorFocusChanged(bool focused)
    {
        if (!focused)
            EndDrag(true);
    }

    void OnGUI()
    {
        HandleUndoHotkeys();
        HandleDragEvents();
        _book = (ScheduleBook)EditorGUILayout.ObjectField("Schedule Book", _book, typeof(ScheduleBook), true);
        _conversationAgent = (ConversationTravelAgent)EditorGUILayout.ObjectField("Conversation Agent", _conversationAgent, typeof(ConversationTravelAgent), true);
        if (_book == null)
            return;
        EnsureOverlay();
        SyncConversationShifts();
        RefreshSpatialOverlay();
        DrawUndoToolbar();
        _tab = GUILayout.Toolbar(_tab, Tabs);
        _kindFilter = EditorGUILayout.Popup("Shift type", _kindFilter, KindFilters);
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
        if (Event.current.type == EventType.MouseLeaveWindow)
            EndDrag(true);
    }

    void DrawUndoToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Undo", GUILayout.Width(64)))
            PerformUndo();
        if (GUILayout.Button("Redo", GUILayout.Width(64)))
            PerformRedo();
        GUILayout.Label("Ctrl/Cmd+Z · Ctrl+Y / Shift+Ctrl/Cmd+Z", EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
    }

    void HandleUndoHotkeys()
    {
        Event e = Event.current;
        if (e == null || e.type != EventType.KeyDown)
            return;
        bool cmd = e.command || e.control;
        if (!cmd)
            return;
        if (e.keyCode == KeyCode.Z && !e.shift)
        {
            PerformUndo();
            e.Use();
        }
        else if (e.keyCode == KeyCode.Y || (e.keyCode == KeyCode.Z && e.shift))
        {
            PerformRedo();
            e.Use();
        }
    }

    void PerformUndo()
    {
        Undo.PerformUndo();
        if (_book != null)
            _book.Persist();
        RefreshSpatialOverlay();
        Repaint();
    }

    void PerformRedo()
    {
        Undo.PerformRedo();
        if (_book != null)
            _book.Persist();
        RefreshSpatialOverlay();
        Repaint();
    }

    void RecordBook(string undoName)
    {
        if (_book == null)
            return;
        Undo.RegisterCompleteObjectUndo(_book, undoName);
        if (_conversationAgent != null)
            Undo.RegisterCompleteObjectUndo(_conversationAgent, undoName);
        EditorUtility.SetDirty(_book);
    }

    void SyncConversationShifts()
    {
        var items = new List<ScheduleShift>();
        if (_conversationAgent != null)
            items.AddRange(_conversationAgent.ToScheduleShifts());
        else
            items.AddRange(ScheduleViewer.CollectConversationShifts());
        string stamp = ConversationStamp(items);
        if (stamp == _conversationStamp)
            return;
        _conversationStamp = stamp;
        _book.MergeConversationShifts(items);
    }

    static string ConversationStamp(List<ScheduleShift> items)
    {
        if (items == null || items.Count == 0)
            return "";
        var parts = new string[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            ScheduleShift s = items[i];
            parts[i] = s == null ? "" : s.shiftId + ":" + s.kind + ":" + s.year + "-" + s.month + "-" + s.day + ":" + s.startMinute + "+" + s.DurationMinutes + ":" + s.name;
        }
        return string.Join("|", parts);
    }

    string KindFilterValue()
    {
        if (_kindFilter == 1)
            return "shift";
        if (_kindFilter == 2)
            return "travel";
        if (_kindFilter == 3)
            return "meeting";
        return "all";
    }

    void DrawWeek()
    {
        DateTime start = _weekStart;
        DrawWeekNav(start);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(48);
        for (int d = 0; d < 7; d++)
            GUILayout.Label(DayNames[(int)start.AddDays(d).DayOfWeek] + " " + start.AddDays(d).Day, GUILayout.Width(90));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(48));
        for (int hour = 0; hour < 24; hour++)
        {
            Rect hourRect = GUILayoutUtility.GetRect(48, HourHeight);
            GUI.Label(hourRect, hour.ToString("00") + ":00");
        }
        EditorGUILayout.EndVertical();
        if (Event.current.type != EventType.Layout)
        {
            _dayColumns.Clear();
            _dayColumnDays.Clear();
        }
        HandleOverlayMouse();
        var columns = new Rect[7];
        var days = new DateTime[7];
        for (int d = 0; d < 7; d++)
        {
            days[d] = start.AddDays(d);
            columns[d] = DrawDayColumnChrome(days[d]);
        }
        if (Event.current.type != EventType.Layout)
            RefreshSpatialOverlay();
        string kind = KindFilterValue();
        for (int d = 0; d < 7; d++)
            DrawDayColumnShifts(days[d], columns[d], kind);
        EditorGUILayout.EndHorizontal();
    }

    Rect DrawDayColumnChrome(DateTime day)
    {
        Rect column = GUILayoutUtility.GetRect(90, HourHeight * 24f);
        if (Event.current.type != EventType.Layout)
        {
            _dayColumns.Add(column);
            _dayColumnDays.Add(day);
        }
        EditorGUI.DrawRect(new Rect(column.x, column.y, 1f, column.height), ColumnLine);
        EditorGUI.DrawRect(new Rect(column.xMax - 1f, column.y, 1f, column.height), ColumnLine);
        for (int hour = 0; hour < 24; hour++)
        {
            Rect hourRect = new Rect(column.x, column.y + hour * HourHeight, column.width, HourHeight);
            EditorGUI.DrawRect(new Rect(hourRect.x, hourRect.yMax - 1f, hourRect.width, 1f), ColumnLine);
        }
        return column;
    }

    void DrawDayColumnShifts(DateTime day, Rect column, string kind)
    {
        List<ScheduleShift> dayShifts = DayShifts(day, kind);
        for (int i = 0; i < dayShifts.Count; i++)
        {
            ScheduleShift shift = dayShifts[i];
            Color prev = GUI.color;
            if (shift.shiftId == _selectedShiftId)
                GUI.color = new Color(0.6f, 0.8f, 1f);
            else if (shift.kind == "travel")
                GUI.color = new Color(0.75f, 0.9f, 0.7f);
            else if (shift.kind == "meeting")
                GUI.color = new Color(0.95f, 0.85f, 0.65f);
            DrawShiftFragments(shift);
            GUI.color = prev;
            Rect coverage;
            if (TryShiftCoverage(shift.shiftId, out coverage))
            {
                Rect top = GrabRect(shift.shiftId, true);
                Rect bot = GrabRect(shift.shiftId, false);
                GUI.Box(top, "");
                GUI.Box(bot, "");
            }
        }

        for (int hour = 0; hour < 24; hour++)
        {
            if (HourOccupied(day, hour, kind))
                continue;
            Rect hourRect = new Rect(column.x, column.y + hour * HourHeight, column.width, HourHeight);
            if (GUI.Button(hourRect, "+"))
                AddAt(day, hour * 60);
        }
    }

    void DrawShiftFragments(ScheduleShift shift)
    {
        if (shift == null)
            return;
        Rect labelRect = new Rect();
        float best = -1f;
        for (int i = 0; i < _overlayFragments.Count; i++)
        {
            SpatialUiFragment fragment = _overlayFragments[i];
            if (fragment == null || fragment.buttonId != shift.shiftId)
                continue;
            if (GUI.Button(fragment.bounds, ""))
                _selectedShiftId = shift.shiftId;
            float area = fragment.bounds.width * fragment.bounds.height;
            if (area > best)
            {
                best = area;
                labelRect = fragment.bounds;
            }
        }
        if (best > 0f)
            GUI.Label(labelRect, FormatMinute(shift.startMinute) + " " + shift.name);
    }

    List<ScheduleShift> DayShifts(DateTime day, string kind)
    {
        var dayShifts = new List<ScheduleShift>();
        for (int i = 0; i < _book.shifts.Count; i++)
        {
            ScheduleShift shift = _book.shifts[i];
            if (shift == null || shift.year != day.Year || shift.month != day.Month || shift.day != day.Day)
                continue;
            shift.EnsureTiming();
            string shiftKind = string.IsNullOrEmpty(shift.kind) ? "shift" : shift.kind;
            if (kind != "all" && shiftKind != kind)
                continue;
            dayShifts.Add(shift);
        }
        return dayShifts;
    }

    void EnsureOverlay()
    {
        if (_overlay != null)
            return;
        _overlayGo = EditorUtility.CreateGameObjectWithHideFlags("ScheduleSpatialOverlay", HideFlags.HideAndDontSave, typeof(SpatialGenerator2D));
        _overlay = _overlayGo.GetComponent<SpatialGenerator2D>();
        _overlay.invisibleOverlay = true;
        _overlay.exposeFraction = 0.1f;
        _overlay.EnsureGenerator();
    }

    void DestroyOverlay()
    {
        if (_overlayGo != null)
            DestroyImmediate(_overlayGo);
        _overlayGo = null;
        _overlay = null;
    }

    void RefreshSpatialOverlay()
    {
        EnsureOverlay();
        if (_overlay == null || _book == null)
            return;
        _overlayFragments.Clear();
        string kind = KindFilterValue();
        int count = Mathf.Min(_dayColumns.Count, _dayColumnDays.Count);
        for (int d = 0; d < count; d++)
        {
            Rect column = _dayColumns[d];
            DateTime day = _dayColumnDays[d];
            var buttons = new List<SpatialUiButton>();
            List<ScheduleShift> dayShifts = DayShifts(day, kind);
            for (int i = 0; i < dayShifts.Count; i++)
            {
                ScheduleShift shift = dayShifts[i];
                if (shift == null || string.IsNullOrEmpty(shift.shiftId))
                    continue;
                buttons.Add(new SpatialUiButton
                {
                    buttonId = shift.shiftId,
                    bounds = FullShiftRect(column, shift),
                    order = _book.OverlapLane(shift)
                });
            }
            _overlay.SetInvisibleOverlay(column, buttons);
            for (int i = 0; i < _overlay.overlayFragments.Count; i++)
                _overlayFragments.Add(_overlay.overlayFragments[i]);
        }
    }

    Rect FullShiftRect(Rect column, ScheduleShift shift)
    {
        float y = column.y + shift.startMinute / 60f * HourHeight;
        float height = Mathf.Max(8f, shift.DurationMinutes / 60f * HourHeight);
        return new Rect(column.x, y, column.width, height);
    }

    bool TryShiftCoverage(string shiftId, out Rect coverage)
    {
        coverage = new Rect();
        bool found = false;
        for (int i = 0; i < _overlayFragments.Count; i++)
        {
            SpatialUiFragment fragment = _overlayFragments[i];
            if (fragment == null || fragment.buttonId != shiftId)
                continue;
            if (!found)
            {
                coverage = fragment.bounds;
                found = true;
            }
            else
            {
                coverage = Rect.MinMaxRect(
                    Mathf.Min(coverage.xMin, fragment.bounds.xMin),
                    Mathf.Min(coverage.yMin, fragment.bounds.yMin),
                    Mathf.Max(coverage.xMax, fragment.bounds.xMax),
                    Mathf.Max(coverage.yMax, fragment.bounds.yMax));
            }
        }
        return found;
    }

    Rect GrabRect(string shiftId, bool top)
    {
        Rect coverage;
        if (!TryShiftCoverage(shiftId, out coverage))
            return new Rect();
        float edge = top ? coverage.yMin : coverage.yMax;
        Rect host = coverage;
        for (int i = 0; i < _overlayFragments.Count; i++)
        {
            SpatialUiFragment fragment = _overlayFragments[i];
            if (fragment == null || fragment.buttonId != shiftId)
                continue;
            if (top && Mathf.Abs(fragment.bounds.yMin - edge) <= 0.01f)
                host = fragment.bounds;
            if (!top && Mathf.Abs(fragment.bounds.yMax - edge) <= 0.01f)
                host = fragment.bounds;
        }
        if (top)
            return new Rect(host.xMax - 10, host.y, 8, 8);
        return new Rect(host.xMax - 10, host.yMax - 8, 8, 8);
    }

    void HandleOverlayMouse()
    {
        Event e = Event.current;
        if (e == null || e.type != EventType.MouseDown || _dragShiftId != null || _overlay == null)
            return;
        string buttonId = null;
        for (int i = _overlayFragments.Count - 1; i >= 0; i--)
        {
            SpatialUiFragment fragment = _overlayFragments[i];
            if (fragment != null && fragment.bounds.Contains(e.mousePosition))
            {
                buttonId = fragment.buttonId;
                break;
            }
        }
        if (string.IsNullOrEmpty(buttonId))
            buttonId = _overlay.ForwardEvent(e.mousePosition);
        if (string.IsNullOrEmpty(buttonId))
            return;
        ScheduleShift shift = _book != null ? _book.Find(buttonId) : null;
        if (shift == null)
            return;
        Rect top = GrabRect(shift.shiftId, true);
        Rect bot = GrabRect(shift.shiftId, false);
        if (top.Contains(e.mousePosition))
        {
            HandleGrabStart(shift, top, true);
            return;
        }
        if (bot.Contains(e.mousePosition))
        {
            HandleGrabStart(shift, bot, false);
            return;
        }
        _selectedShiftId = shift.shiftId;
        e.Use();
        Repaint();
    }

    bool HourOccupied(DateTime day, int hour, string kind)
    {
        int start = hour * 60;
        int end = start + 60;
        for (int i = 0; i < _book.shifts.Count; i++)
        {
            ScheduleShift shift = _book.shifts[i];
            if (shift == null || shift.year != day.Year || shift.month != day.Month || shift.day != day.Day)
                continue;
            shift.EnsureTiming();
            string shiftKind = string.IsNullOrEmpty(shift.kind) ? "shift" : shift.kind;
            if (kind != "all" && shiftKind != kind)
                continue;
            if (shift.startMinute < end && shift.EndMinute > start)
                return true;
        }
        return false;
    }

    void DrawWeekNav(DateTime start)
    {
        DateTime end = start.AddDays(6);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(FormatRange(start, end), EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("◀", GUILayout.Width(32)))
            ShiftWeek(-7);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("▶", GUILayout.Width(32)))
            ShiftWeek(7);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        Rect divider = EditorGUILayout.GetControlRect(false, 1f);
        EditorGUI.DrawRect(divider, new Color(0.35f, 0.35f, 0.35f, 1f));
        EditorGUILayout.Space(4f);
    }

    void ShiftWeek(int days)
    {
        _weekStart = _weekStart.AddDays(days);
        _year = _weekStart.Year;
        _month = _weekStart.Month;
    }

    static DateTime StartOfWeek(DateTime day)
    {
        return day.Date.AddDays(-(int)day.DayOfWeek);
    }

    static string FormatRange(DateTime start, DateTime end)
    {
        if (start.Year == end.Year)
            return start.ToString("MMM d") + " – " + end.ToString("MMM d, yyyy");
        return start.ToString("MMM d, yyyy") + " – " + end.ToString("MMM d, yyyy");
    }

    void HandleGrabStart(ScheduleShift shift, Rect grab, bool top)
    {
        Event e = Event.current;
        if (e.type != EventType.MouseDown || !grab.Contains(e.mousePosition))
            return;
        RecordBook("Schedule Hours");
        _dragShiftId = shift.shiftId;
        _dragTop = top;
        _dragStartY = e.mousePosition.y;
        shift.EnsureTiming();
        _dragStartMinute = shift.startMinute;
        _dragDurationMinutes = shift.DurationMinutes;
        _selectedShiftId = shift.shiftId;
        e.Use();
    }

    void HandleDragEvents()
    {
        if (string.IsNullOrEmpty(_dragShiftId))
            return;
        Event e = Event.current;
        if (e == null)
            return;
        if (e.type == EventType.MouseDrag || e.type == EventType.MouseMove)
        {
            ApplyDrag(e.mousePosition.y);
            e.Use();
            Repaint();
        }
        else if (e.type == EventType.MouseUp || e.rawType == EventType.MouseUp)
        {
            ApplyDrag(e.mousePosition.y);
            EndDrag(true);
            e.Use();
        }
        else if (e.type == EventType.MouseLeaveWindow || e.type == EventType.Ignore)
        {
            EndDrag(true);
        }
    }

    void ApplyDrag(float mouseY)
    {
        ScheduleShift shift = _book != null ? _book.Find(_dragShiftId) : null;
        if (shift == null)
            return;
        int steps = Mathf.RoundToInt((mouseY - _dragStartY) / PixelsPerFiveMinutes);
        int delta = steps * 5;
        if (_dragTop)
            _book.SetSpan(shift.shiftId, _dragStartMinute + delta, _dragDurationMinutes, 0f, false);
        else
            _book.SetSpan(shift.shiftId, _dragStartMinute, _dragDurationMinutes + delta, 0f, false);
        WriteConversationShift(shift);
        RefreshSpatialOverlay();
    }

    void EndDrag(bool persist)
    {
        if (string.IsNullOrEmpty(_dragShiftId))
            return;
        ScheduleShift shift = _book != null ? _book.Find(_dragShiftId) : null;
        WriteConversationShift(shift);
        _dragShiftId = null;
        if (persist && _book != null)
            _book.Persist();
        Repaint();
    }

    void WriteConversationShift(ScheduleShift shift)
    {
        if (shift == null)
            return;
        if (_conversationAgent != null && _conversationAgent.ApplyScheduleShift(shift))
            return;
        ConversationTravelAgent[] agents = FindObjectsByType<ConversationTravelAgent>(FindObjectsSortMode.None);
        for (int i = 0; i < agents.Length; i++)
        {
            if (agents[i] != null && agents[i].ApplyScheduleShift(shift))
                return;
        }
    }

    void DrawMonth()
    {
        int days = DateTime.DaysInMonth(_year, _month);
        int first = (int)new DateTime(_year, _month, 1).DayOfWeek;
        string kind = KindFilterValue();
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
                    {
                        RecordBook("Add Schedule Shift");
                        _book.AddShift(_year, _month, dayNum, 9 * 60, 17 * 60, "shift", 0f);
                    }
                    for (int i = 0; i < _book.shifts.Count; i++)
                    {
                        ScheduleShift s = _book.shifts[i];
                        if (s == null || s.day != dayNum || s.month != _month || s.year != _year)
                            continue;
                        string shiftKind = string.IsNullOrEmpty(s.kind) ? "shift" : s.kind;
                        if (kind != "all" && shiftKind != kind)
                            continue;
                        if (GUILayout.Button(s.name))
                            _selectedShiftId = s.shiftId;
                        string edited = EditorGUILayout.TextField(s.name);
                        if (edited != s.name)
                        {
                            RecordBook("Edit Schedule Shift");
                            s.name = edited;
                            _book.Record(0f, "month-edit", s.shiftId, s.name);
                            _book.Persist();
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
            RecordBook("Add Schedule Staff");
            _book.staffPool.Add(_staffEdit);
            _staffEdit = "";
            _book.Persist();
        }
        _timeOffEdit = EditorGUILayout.TextField("Time off", _timeOffEdit);
        if (GUILayout.Button("Add time off") && !string.IsNullOrEmpty(_timeOffEdit))
        {
            RecordBook("Add Schedule Time Off");
            _book.timeOff.Add(_timeOffEdit);
            _timeOffEdit = "";
            _book.Persist();
        }
        EditorGUILayout.LabelField("Time-off personnel");
        for (int i = 0; i < _book.timeOff.Count; i++)
            EditorGUILayout.LabelField(_book.timeOff[i]);
        if (GUILayout.Button("Round robin auto fill"))
        {
            RecordBook("Round Robin Fill");
            _book.RoundRobinFill(_staffPerShift, 0f);
        }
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
            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.TextField("Name", selected.name);
            selected.EnsureTiming();
            int start = EditorGUILayout.IntField("Start minute", selected.startMinute);
            int duration = EditorGUILayout.IntField("Duration minutes", selected.DurationMinutes);
            if (EditorGUI.EndChangeCheck())
            {
                RecordBook("Edit Schedule Shift");
                selected.name = name;
                _book.SetSpan(selected.shiftId, start, duration, 0f);
                WriteConversationShift(selected);
                RefreshSpatialOverlay();
            }
            int typeIndex = ShiftTypeIndex(selected.kind);
            int nextType = EditorGUILayout.Popup("Shift type", typeIndex, ShiftTypes);
            if (nextType != typeIndex)
            {
                RecordBook("Edit Schedule Shift Type");
                selected.kind = ShiftTypeValues[nextType];
                WriteConversationShift(selected);
                _book.Persist();
                RefreshSpatialOverlay();
            }
            EditorGUILayout.LabelField("Staff");
            for (int i = 0; i < selected.staff.Count; i++)
            {
                EditorGUI.BeginChangeCheck();
                string staff = EditorGUILayout.TextField(selected.staff[i]);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordBook("Edit Schedule Staff");
                    selected.staff[i] = staff;
                    _book.Persist();
                    RefreshSpatialOverlay();
                }
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    void AddAt(DateTime day, int minute)
    {
        RecordBook("Add Schedule Shift");
        ScheduleShift shift = _book.AddShift(day.Year, day.Month, day.Day, minute, minute + 60, "shift", 0f);
        _selectedShiftId = shift.shiftId;
        RefreshSpatialOverlay();
    }

    static string FormatMinute(int minute)
    {
        return (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
    }

    static int ShiftTypeIndex(string kind)
    {
        if (kind == "travel")
            return 1;
        if (kind == "meeting")
            return 2;
        return 0;
    }
}
