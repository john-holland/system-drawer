using Locomotion.Audio;
using UnityEditor;
using UnityEngine;

public sealed class AudioMufflerDesignerWindow : EditorWindow
{
    AudioMufflerDesignScriptableObject _design;
    Vector2 _scroll;

    [MenuItem("Window/System Drawer/Audio Muffler Designer")]
    public static void Open()
    {
        GetWindow<AudioMufflerDesignerWindow>("Audio Muffler Designer");
    }

    public static void Open(AudioMufflerDesignScriptableObject design)
    {
        var window = GetWindow<AudioMufflerDesignerWindow>("Audio Muffler Designer");
        window._design = design;
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        _design = (AudioMufflerDesignScriptableObject)EditorGUILayout.ObjectField("Design", _design, typeof(AudioMufflerDesignScriptableObject), false);
        if (GUILayout.Button("Open / Select AudioMufflerDesignScriptableObject"))
        {
            if (_design == null)
            {
                string path = EditorUtility.SaveFilePanelInProject("Audio Muffler Design", "AudioMufflerDesign", "asset", "Create muffler design");
                if (!string.IsNullOrEmpty(path))
                {
                    _design = CreateInstance<AudioMufflerDesignScriptableObject>();
                    AssetDatabase.CreateAsset(_design, path);
                    AssetDatabase.SaveAssets();
                }
            }
            if (_design != null)
            {
                Selection.activeObject = _design;
                EditorGUIUtility.PingObject(_design);
            }
        }
        if (_design == null)
        {
            EditorGUILayout.EndScrollView();
            return;
        }
        _design.spatialNode = (SpatialGenerator4D)EditorGUILayout.ObjectField("SpatialGenerator4D", _design.spatialNode, typeof(SpatialGenerator4D), true);
        DrawList("Want to hear", _design.wantToHear);
        DrawList("Want to muffle", _design.wantToMuffle);
        _design.placementBudget = EditorGUILayout.IntField("Placement budget", _design.placementBudget);
        if (GUILayout.Button("Optimize surfaces"))
            Optimize(_design);
        EditorGUILayout.LabelField("Absorbers " + _design.absorbers.Count);
        EditorGUILayout.LabelField("Bouncers " + _design.bouncers.Count);
        EditorGUILayout.EndScrollView();
    }

    static void DrawList(string label, System.Collections.Generic.List<Transform> list)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        int count = EditorGUILayout.IntField("Size", list.Count);
        while (list.Count < count)
            list.Add(null);
        while (list.Count > count)
            list.RemoveAt(list.Count - 1);
        for (int i = 0; i < list.Count; i++)
            list[i] = (Transform)EditorGUILayout.ObjectField(list[i], typeof(Transform), true);
    }

    public static void Optimize(AudioMufflerDesignScriptableObject design)
    {
        if (design == null)
            return;
        Bounds bounds = design.spatialNode != null ? design.spatialNode.GetSpatialBounds() : new Bounds(Vector3.zero, Vector3.one * 10f);
        AudioMufflerOptimizer.Optimize(bounds, design.wantToHear, design.wantToMuffle, design.absorbers, design.bouncers, design.placementBudget);
        EditorUtility.SetDirty(design);
    }
}
