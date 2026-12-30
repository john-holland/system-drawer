using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class PredicateRulesWindow : EditorWindow
{
    CivicRulesHost _host;
    Vector2 _scroll;

    [MenuItem("Window/System Drawer/Rules Engine")]
    public static void Open()
    {
        GetWindow<PredicateRulesWindow>("Rules Engine");
    }

    public static void Open(CivicRulesHost host)
    {
        var window = GetWindow<PredicateRulesWindow>("Rules Engine");
        window._host = host;
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        _host = (CivicRulesHost)EditorGUILayout.ObjectField("Host", _host, typeof(CivicRulesHost), true);
        if (_host == null)
        {
            EditorGUILayout.EndScrollView();
            return;
        }

        _host.EnsurePack();
        EditorGUILayout.LabelField("Retinues", EditorStyles.boldLabel);
        if (_host.retinueIds == null)
            _host.retinueIds = new List<string>();
        for (int i = 0; i < _host.retinueIds.Count; i++)
            _host.retinueIds[i] = EditorGUILayout.TextField("Retinue " + i, _host.retinueIds[i]);
        if (GUILayout.Button("Add retinue"))
            _host.retinueIds.Add("");

        EditorGUILayout.LabelField("Rules", EditorStyles.boldLabel);
        for (int i = 0; i < _host.engine.rules.Count; i++)
        {
            PredicateRule rule = _host.engine.rules[i];
            if (rule == null)
                continue;
            EditorGUILayout.BeginVertical("box");
            rule.enabled = EditorGUILayout.Toggle(rule.ruleId ?? "rule", rule.enabled);
            rule.priority = EditorGUILayout.IntField("Priority", rule.priority);
            rule.predicateValue = EditorGUILayout.FloatField("Held value", rule.predicateValue);
            rule.behaviorTreeNodeName = EditorGUILayout.TextField("BT node", rule.behaviorTreeNodeName);
            rule.dialogueNodeId = EditorGUILayout.TextField("Dialogue node", rule.dialogueNodeId);
            rule.dialogueOption = EditorGUILayout.TextField("Dialogue option", rule.dialogueOption);
            if (rule.predicates != null)
            {
                for (int p = 0; p < rule.predicates.Count; p++)
                {
                    PredicateTuple tuple = rule.predicates[p];
                    if (tuple == null)
                        continue;
                    tuple.targetKey = EditorGUILayout.TextField("Target", tuple.targetKey);
                    tuple.memberName = EditorGUILayout.TextField("Member", tuple.memberName);
                    tuple.compare = (PredicateCompare)EditorGUILayout.EnumPopup("Compare", tuple.compare);
                    tuple.numberValue = EditorGUILayout.FloatField("Number", tuple.numberValue);
                    tuple.textValue = EditorGUILayout.TextField("Text", tuple.textValue);
                }
            }
            if (rule.vetoRuleIds != null)
            {
                for (int v = 0; v < rule.vetoRuleIds.Count; v++)
                    rule.vetoRuleIds[v] = EditorGUILayout.TextField("Veto", rule.vetoRuleIds[v]);
            }
            if (rule.adjustments != null)
            {
                for (int a = 0; a < rule.adjustments.Count; a++)
                {
                    RuleAdjustment adjustment = rule.adjustments[a];
                    if (adjustment == null)
                        continue;
                    adjustment.targetRuleId = EditorGUILayout.TextField("Adjust rule", adjustment.targetRuleId);
                    adjustment.predicateValue = EditorGUILayout.FloatField("Adjust value", adjustment.predicateValue);
                    adjustment.mutationAmountDelta = EditorGUILayout.FloatField("Adjust amount", adjustment.mutationAmountDelta);
                }
            }
            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.LabelField("Word map", EditorStyles.boldLabel);
        for (int i = 0; i < _host.engine.wordMap.entries.Count; i++)
        {
            WordMutationEntry entry = _host.engine.wordMap.entries[i];
            if (entry == null)
                continue;
            entry.word = EditorGUILayout.TextField(entry.word, entry.functionName);
        }

        RatingsWarden ratings = _host.ratings;
        if (ratings != null)
        {
            EditorGUILayout.LabelField("Ratings", EditorStyles.boldLabel);
            ratings.standard = (RatingStandard)EditorGUILayout.EnumPopup("Standard", ratings.standard);
            ratings.rating = EditorGUILayout.TextField("Rating", ratings.rating);
            ratings.errorMode = EditorGUILayout.Toggle("Error mode", ratings.errorMode);
            EditorGUILayout.LabelField("Last", ratings.lastMessage ?? "");
            EditorGUILayout.LabelField("Error", ratings.inError ? "yes" : "no");
        }

        if (GUILayout.Button("Tune"))
            _host.Tune();

        EditorGUILayout.LabelField("Warnings", EditorStyles.boldLabel);
        for (int i = 0; i < _host.warnings.Count; i++)
        {
            RuleWarning warning = _host.warnings[i];
            if (warning == null)
                continue;
            EditorGUILayout.LabelField(warning.severity + " " + warning.ruleId, warning.message);
        }
        EditorGUILayout.EndScrollView();
    }
}
