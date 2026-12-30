using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class PersistenceReviewWizardWindow : EditorWindow
{
    List<PersistenceReviewHit> _hits = new List<PersistenceReviewHit>();
    Vector2 _scroll;
    string _assemblyFilter = "";
    string _namespaceFilter = "";
    string _kindFilter = "";

    [MenuItem("Window/System Drawer/Persistence Review Wizard")]
    public static void Open()
    {
        GetWindow<PersistenceReviewWizardWindow>("Persistence Review Wizard");
    }

    void OnEnable()
    {
        _hits = PersistenceReviewScanner.Scan();
    }

    void OnGUI()
    {
        if (GUILayout.Button("Rescan"))
            _hits = PersistenceReviewScanner.Scan();
        _assemblyFilter = EditorGUILayout.TextField("Assembly", _assemblyFilter);
        _namespaceFilter = EditorGUILayout.TextField("Namespace", _namespaceFilter);
        _kindFilter = EditorGUILayout.TextField("Kind", _kindFilter);
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        string lastGroup = null;
        for (int i = 0; i < _hits.Count; i++)
        {
            PersistenceReviewHit hit = _hits[i];
            if (!Pass(hit.assemblyName, _assemblyFilter) || !Pass(hit.ns, _namespaceFilter) || !Pass(hit.kind, _kindFilter))
                continue;
            string group = hit.assemblyName + " / " + hit.ns;
            if (group != lastGroup)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
                lastGroup = group;
            }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(hit.kind, GUILayout.Width(90));
            EditorGUILayout.LabelField(hit.memberName);
            EditorGUILayout.LabelField(hit.storageHint, GUILayout.Width(120));
            if (GUILayout.Button("Open", GUILayout.Width(50)))
                OpenScript(hit);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    static bool Pass(string value, string filter)
    {
        return string.IsNullOrEmpty(filter) || (!string.IsNullOrEmpty(value) && value.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static void OpenScript(PersistenceReviewHit hit)
    {
        string[] guids = AssetDatabase.FindAssets(hit.typeName != null ? hit.typeName.Substring(hit.typeName.LastIndexOf('.') + 1) + " t:script" : "");
        if (guids.Length == 0)
            return;
        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        if (script != null)
            AssetDatabase.OpenAsset(script);
    }
}
