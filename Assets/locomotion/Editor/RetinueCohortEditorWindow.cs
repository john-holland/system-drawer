using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Double list of distance+retinue combinations with include checkboxes, out-of-range merge, undo/redo.</summary>
public sealed class RetinueCohortEditorWindow : EditorWindow
{
    RetinueCohortEditorState _state;
    Vector2 _left;
    Vector2 _right;
    CompanyRegistration _company;

    [MenuItem("Locomotion/Retinue Cohort Selector")]
    public static void Open()
    {
        var w = GetWindow<RetinueCohortEditorWindow>("Retinue Cohort");
        w.minSize = new Vector2(720, 420);
    }

    void OnEnable()
    {
        if (_state == null)
        {
            _state = CreateInstance<RetinueCohortEditorState>();
            _state.query.mergeGradient = AnimationCurve.Linear(0f, 1f, 1f, 0.15f);
        }
        CityPixelGridDesignerUndo.BindRepaint(this, Repaint);
    }

    void OnDisable()
    {
        CityPixelGridDesignerUndo.UnbindRepaint(Repaint);
    }

    void OnGUI()
    {
        CityPixelGridDesignerUndo.DrawToolbar();
        _company = (CompanyRegistration)EditorGUILayout.ObjectField("Company", _company, typeof(CompanyRegistration), true);
        _state.query.prompt = CityPixelGridDesignerUndo.Draw(_state, "Cohort Prompt", _state.query.prompt,
            v => EditorGUILayout.TextField("Prompt", v));
        _state.query.searchRadius = CityPixelGridDesignerUndo.Draw(_state, "Cohort Radius", _state.query.searchRadius,
            v => EditorGUILayout.FloatField("Search radius", v));
        _state.query.includeOutOfRange = CityPixelGridDesignerUndo.Draw(_state, "Out Of Range", _state.query.includeOutOfRange,
            v => EditorGUILayout.Toggle("Include out of range", v));
        _state.query.mergeGradient = CityPixelGridDesignerUndo.Draw(_state, "Merge Curve", _state.query.mergeGradient,
            v => EditorGUILayout.CurveField("Merge gradient", v ?? AnimationCurve.Linear(0f, 1f, 1f, 0.15f)));
        _state.query.seed = CityPixelGridDesignerUndo.Draw(_state, "Cohort Seed", _state.query.seed,
            v => EditorGUILayout.IntField("Seed", v));

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Collect"))
            Collect();
        if (GUILayout.Button("Select cohort") && _company != null)
        {
            CityPixelGridDesignerUndo.Record(_company, "Fill Staff From Cohort");
            _company.staffingPrompt = _state.query.prompt;
            RetinueCohortSelector.FillCompany(_company, _state.query.prompt, 4, Combined());
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawList("Available", _state.available, ref _left, true);
        DrawList("Selected", _state.selected, ref _right, false);
        EditorGUILayout.EndHorizontal();
    }

    void Collect()
    {
        CityPixelGridDesignerUndo.RecordComplete(_state, "Collect Cohort");
        if (_company != null)
            _state.query.origin = _company.transform.position;
        _state.available = RetinueCohortSelector.Collect(_state.query);
        _state.selected.Clear();
        for (int i = 0; i < _state.available.Count; i++)
        {
            if (_state.available[i] != null && _state.available[i].included && (_state.available[i].inRange || _state.query.includeOutOfRange))
                _state.selected.Add(_state.available[i]);
        }
    }

    List<RetinueCohortCandidate> Combined()
    {
        var list = new List<RetinueCohortCandidate>();
        list.AddRange(_state.available);
        return list;
    }

    void DrawList(string title, List<RetinueCohortCandidate> rows, ref Vector2 scroll, bool available)
    {
        EditorGUILayout.BeginVertical("box", GUILayout.Width(position.width * 0.48f));
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (rows != null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                RetinueCohortCandidate c = rows[i];
                if (c == null)
                    continue;
                EditorGUILayout.BeginHorizontal();
                bool included = EditorGUILayout.Toggle(c.included, GUILayout.Width(18));
                if (included != c.included)
                {
                    CityPixelGridDesignerUndo.Record(_state, "Toggle Cohort Include");
                    c.included = included;
                }
                EditorGUILayout.LabelField((c.distance.ToString("0.0") + "m  " + (c.personaKey ?? c.retinueId) + "  " + (c.role ?? "") + (c.inRange ? "" : "  out")));
                if (available && GUILayout.Button(">", GUILayout.Width(24)))
                {
                    CityPixelGridDesignerUndo.RecordComplete(_state, "Move Cohort Row");
                    _state.selected.Add(c);
                    rows.RemoveAt(i);
                    i--;
                }
                else if (!available && GUILayout.Button("<", GUILayout.Width(24)))
                {
                    CityPixelGridDesignerUndo.RecordComplete(_state, "Move Cohort Row");
                    _state.available.Add(c);
                    rows.RemoveAt(i);
                    i--;
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }
}
