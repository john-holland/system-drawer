using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class CivicRulesEditorWizardWindow : EditorWindow
{
    CivicRulesHost _host;
    int _step;
    Vector2 _scroll;

    static readonly string[] Steps =
    {
        "Host",
        "Civic bindings",
        "Payroll bindings",
        "Retinues and rules",
        "Traffic",
        "Tune"
    };

    [MenuItem("Window/System Drawer/Civic Rules Editor Wizard")]
    public static void Open()
    {
        GetWindow<CivicRulesEditorWizardWindow>("Civic Rules Editor Wizard");
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.LabelField(Steps[_step], EditorStyles.boldLabel);
        switch (_step)
        {
            case 0:
                DrawHost();
                break;
            case 1:
                DrawCivic();
                break;
            case 2:
                DrawPayroll();
                break;
            case 3:
                DrawRules();
                break;
            case 4:
                DrawTraffic();
                break;
            default:
                DrawTune();
                break;
        }

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = _step > 0;
        if (GUILayout.Button("Back"))
            _step--;
        GUI.enabled = _step < Steps.Length - 1 && _host != null;
        if (GUILayout.Button("Next"))
            _step++;
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndScrollView();
    }

    void DrawHost()
    {
        _host = (CivicRulesHost)EditorGUILayout.ObjectField("Host", _host, typeof(CivicRulesHost), true);
        if (GUILayout.Button("Create Civic Rules"))
        {
            var go = new GameObject("Civic Rules");
            _host = go.AddComponent<CivicRulesHost>();
            Undo.RegisterCreatedObjectUndo(go, "Create Civic Rules");
            Selection.activeGameObject = go;
        }
    }

    void DrawCivic()
    {
        if (_host == null)
            return;
        _host.geneva = (GenevaConventionWarden)EditorGUILayout.ObjectField("Geneva", _host.geneva, typeof(GenevaConventionWarden), true);
        _host.consent = (ConsentWarden)EditorGUILayout.ObjectField("Consent", _host.consent, typeof(ConsentWarden), true);
        _host.justice = (JusticeWarden)EditorGUILayout.ObjectField("Justice", _host.justice, typeof(JusticeWarden), true);
        _host.theocratic = (TheocraticWarden)EditorGUILayout.ObjectField("Doctrine", _host.theocratic, typeof(TheocraticWarden), true);
        _host.constitution = (ConstitutionWarden)EditorGUILayout.ObjectField("Constitution", _host.constitution, typeof(ConstitutionWarden), true);
        _host.rights = (RightsWarden)EditorGUILayout.ObjectField("Rights", _host.rights, typeof(RightsWarden), true);
        _host.ratings = (RatingsWarden)EditorGUILayout.ObjectField("Ratings", _host.ratings, typeof(RatingsWarden), true);
        _host.health = (LifeSystemsSheet)EditorGUILayout.ObjectField("Health", _host.health, typeof(LifeSystemsSheet), true);
        if (_host.food == null)
            _host.food = new FoodPreference();
        _host.food.personaKey = EditorGUILayout.TextField("Food persona", _host.food.personaKey);
        if (_host.fee == null)
            _host.fee = new CivicFee();
        _host.fee.feeId = EditorGUILayout.TextField("Fee id", _host.fee.feeId);
        _host.fee.amount = EditorGUILayout.FloatField("Fee amount", _host.fee.amount);
        _host.fee.cap = EditorGUILayout.FloatField("Fee cap", _host.fee.cap);
    }

    void DrawPayroll()
    {
        if (_host == null)
            return;
        _host.payroll = (PayrollBook)EditorGUILayout.ObjectField("Payroll book", _host.payroll, typeof(PayrollBook), true);
        _host.review = (EconomicReviewPlatform)EditorGUILayout.ObjectField("Review platform", _host.review, typeof(EconomicReviewPlatform), true);
        _host.index = (CentralMonitaryIndex)EditorGUILayout.ObjectField("Monetary index", _host.index, typeof(CentralMonitaryIndex), true);
        _host.cashFloor = EditorGUILayout.FloatField("Cash floor", _host.cashFloor);
    }

    void DrawRules()
    {
        if (_host == null)
            return;
        _host.EnsurePack();
        if (_host.retinueIds == null)
            _host.retinueIds = new List<string>();
        for (int i = 0; i < _host.retinueIds.Count; i++)
            _host.retinueIds[i] = EditorGUILayout.TextField("Retinue " + i, _host.retinueIds[i]);
        if (GUILayout.Button("Add retinue"))
            _host.retinueIds.Add("");
        EditorGUILayout.LabelField("Installed rules", EditorStyles.boldLabel);
        for (int i = 0; i < _host.engine.rules.Count; i++)
        {
            PredicateRule rule = _host.engine.rules[i];
            if (rule != null)
                EditorGUILayout.LabelField(rule.ruleId ?? "rule");
        }
        if (GUILayout.Button("Open Rules Engine"))
            PredicateRulesWindow.Open(_host);
    }

    void DrawTraffic()
    {
        if (_host == null)
            return;
        _host.ticketsIfYellowInIntersection = EditorGUILayout.Toggle(
            "Tickets if yellow in intersection", _host.ticketsIfYellowInIntersection);
        _host.speedTrapThresholdMs = EditorGUILayout.FloatField("Speed trap threshold m/s", _host.speedTrapThresholdMs);
        _host.trafficObserveMarginM = EditorGUILayout.FloatField("Observe margin", _host.trafficObserveMarginM);
        _host.overspeedObserved = EditorGUILayout.Toggle("Overspeed observed", _host.overspeedObserved);
        _host.ranStopSignObserved = EditorGUILayout.Toggle("Ran stop sign", _host.ranStopSignObserved);
        _host.ranRedObserved = EditorGUILayout.Toggle("Ran red", _host.ranRedObserved);
        _host.yellowUnsafeObserved = EditorGUILayout.Toggle("Yellow unsafe", _host.yellowUnsafeObserved);
        _host.yellowInIntersectionObserved = EditorGUILayout.Toggle("Yellow in intersection", _host.yellowInIntersectionObserved);
    }

    void DrawTune()
    {
        if (_host == null)
            return;
        if (GUILayout.Button("Tune"))
            _host.Tune();
        for (int i = 0; i < _host.warnings.Count; i++)
        {
            RuleWarning warning = _host.warnings[i];
            if (warning == null)
                continue;
            EditorGUILayout.LabelField(warning.severity + " " + warning.ruleId, warning.message);
        }
    }
}
