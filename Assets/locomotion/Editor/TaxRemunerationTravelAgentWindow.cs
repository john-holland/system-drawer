using UnityEditor;
using UnityEngine;

public sealed class TaxRemunerationTravelAgentWindow : EditorWindow
{
    TaxRemunerationTravelAgent _agent;
    Vector2 _scroll;

    [MenuItem("Window/System Drawer/Tax Remuneration")]
    public static void Open()
    {
        GetWindow<TaxRemunerationTravelAgentWindow>("Tax Remuneration");
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        _agent = (TaxRemunerationTravelAgent)EditorGUILayout.ObjectField("Agent", _agent, typeof(TaxRemunerationTravelAgent), true);
        if (_agent != null)
        {
            if (_agent.steps == null)
                _agent.steps = new System.Collections.Generic.List<TaxRemunerationStep>();
            _agent.selectedStepIndex = EditorGUILayout.IntSlider("Step", _agent.selectedStepIndex, 0, Mathf.Max(0, _agent.steps.Count - 1));
            if (GUILayout.Button("Add step"))
                _agent.steps.Add(new TaxRemunerationStep());
            TaxRemunerationStep step = _agent.Selected;
            if (step != null)
            {
                step.stage = (TaxCycleStage)EditorGUILayout.EnumPopup("Stage", step.stage);
                step.disposition = (DebtDisposition)EditorGUILayout.EnumPopup("Disposition", step.disposition);
                step.fromGoal = EditorGUILayout.TextField("From", step.fromGoal);
                step.toGoal = EditorGUILayout.TextField("To", step.toGoal);
                step.amount = EditorGUILayout.FloatField("Amount", step.amount);
                var green = TaxPowerDiamond.Green(step);
                var white = TaxPowerDiamond.White(_agent.bureau);
                PowerDiamondDrawer.DrawOverlay(GUILayoutUtility.GetRect(220f, 220f), TaxPowerDiamond.Axes, null, new[] { step.redLimit, step.redLimit, step.redLimit, step.redLimit }, white, 0f, green, 0f);
            }
            if (GUILayout.Button("Apply step"))
                _agent.ApplySelected();
        }
        EditorGUILayout.EndScrollView();
    }
}
