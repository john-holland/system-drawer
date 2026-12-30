#if UNITY_EDITOR
using System.Collections.Generic;
using SdfMax;
using UnityEditor;
using UnityEngine;

public sealed class SpeedBumpEditorWindow : EditorWindow
{
    SpeedBump _bump;
    PixelLightGridMountGameObject _mount;
    SdfMaxCompositionPreviewDrawer _preview = new SdfMaxCompositionPreviewDrawer();
    Vector2 _scroll;
    int _ortho = 0;
    static readonly string[] OrthoNames = { "XY", "XZ", "YZ" };

    [MenuItem("Window/System Drawer/Speed Bump Editor")]
    public static void Open()
    {
        var w = GetWindow<SpeedBumpEditorWindow>("Speed Bump");
        w.minSize = new Vector2(520, 640);
    }

    void OnDisable()
    {
        _preview?.Dispose();
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.LabelField("Speed Bump Editor", EditorStyles.boldLabel);
        _bump = (SpeedBump)EditorGUILayout.ObjectField("Bump", _bump, typeof(SpeedBump), true);
        if (GUILayout.Button("Create Speed Bump"))
        {
            var go = new GameObject("SpeedBump");
            _bump = go.AddComponent<SpeedBump>();
            Undo.RegisterCreatedObjectUndo(go, "Create Speed Bump");
            Selection.activeGameObject = go;
        }

        if (_bump == null)
        {
            EditorGUILayout.EndScrollView();
            return;
        }

        EditorGUI.BeginChangeCheck();
        _bump.lengthM = EditorGUILayout.FloatField("Length", _bump.lengthM);
        _bump.widthM = EditorGUILayout.FloatField("Width", _bump.widthM);
        _bump.heightM = EditorGUILayout.FloatField("Height", _bump.heightM);
        _bump.speedLimitMs = EditorGUILayout.FloatField("Speed limit m/s", _bump.speedLimitMs);
        _bump.observeMarginM = EditorGUILayout.FloatField("Observe margin", _bump.observeMarginM);
        _bump.hardness01 = EditorGUILayout.Slider("Hardness", _bump.hardness01, 0f, 1f);
        if (_bump.profileCurve == null)
            _bump.profileCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        _bump.profileCurve = EditorGUILayout.CurveField("Profile curve", _bump.profileCurve);
        DrawTextureLayers();
        bool changed = EditorGUI.EndChangeCheck();
        if (changed || GUILayout.Button("Rebuild SDF"))
        {
            _bump.RebuildComposition();
            _preview.Invalidate();
            EditorUtility.SetDirty(_bump);
        }

        _preview.Draw(_bump.composition, 220f);
        DrawOrthoViews();
        DrawHardware();
        EditorGUILayout.LabelField("Damage records", _bump.damage != null ? _bump.damage.Count.ToString() : "0");
        EditorGUILayout.EndScrollView();
    }

    void DrawTextureLayers()
    {
        EditorGUILayout.LabelField("Texture layers", EditorStyles.boldLabel);
        if (_bump.textureLayers == null)
            _bump.textureLayers = new List<SpeedBumpTextureLayer>();
        for (int i = 0; i < _bump.textureLayers.Count; i++)
        {
            var layer = _bump.textureLayers[i] ?? new SpeedBumpTextureLayer();
            _bump.textureLayers[i] = layer;
            EditorGUILayout.BeginHorizontal();
            layer.feature = (SpeedBumpTextureFeature)EditorGUILayout.EnumPopup(layer.feature);
            layer.texture = (Texture2D)EditorGUILayout.ObjectField(layer.texture, typeof(Texture2D), false);
            layer.tint = EditorGUILayout.ColorField(layer.tint);
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                _bump.textureLayers.RemoveAt(i);
                i--;
            }
            EditorGUILayout.EndHorizontal();
        }
        if (GUILayout.Button("Add texture layer"))
            _bump.textureLayers.Add(new SpeedBumpTextureLayer());
    }

    void DrawOrthoViews()
    {
        EditorGUILayout.LabelField("PixelLight XYZ orthographic views", EditorStyles.boldLabel);
        _ortho = GUILayout.Toolbar(_ortho, OrthoNames);
        Rect rect = GUILayoutUtility.GetRect(220f, 140f, GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(rect, new Color(0.08f, 0.09f, 0.1f));
            Vector2 c = rect.center;
            Handles.color = new Color(0.95f, 0.75f, 0.15f);
            float w = Mathf.Max(8f, _bump.lengthM * 18f);
            float h = Mathf.Max(6f, (_ortho == 1 ? _bump.widthM : _bump.heightM) * 40f);
            if (_ortho == 2)
                w = Mathf.Max(8f, _bump.widthM * 40f);
            Handles.DrawWireCube(c, new Vector3(w, h, 0f));
            Handles.Label(new Vector3(rect.xMin + 6f, rect.yMin + 8f, 0f), OrthoNames[_ortho]);
        }
    }

    void DrawHardware()
    {
        EditorGUILayout.LabelField("Hardware mounts", EditorStyles.boldLabel);
        _mount = (PixelLightGridMountGameObject)EditorGUILayout.ObjectField(
            "Mount", _mount, typeof(PixelLightGridMountGameObject), true);
        if (GUILayout.Button("Add hardware mount"))
        {
            var go = new GameObject("SpeedBumpHardware");
            go.transform.SetParent(_bump.transform, false);
            _mount = go.AddComponent<PixelLightGridMountGameObject>();
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            var box = go.AddComponent<BoxCollider>();
            box.size = Vector3.one * 0.12f;
            box.material = new PhysicsMaterial("SpeedBumpHardware")
            {
                dynamicFriction = 0.6f,
                staticFriction = 0.7f,
                bounciness = 0.05f
            };
            Undo.RegisterCreatedObjectUndo(go, "Add speed bump hardware");
        }
        if (_mount != null && GUILayout.Button("Cut sealed-skin hole"))
        {
            SpeedBumpComposition.ReplicateHardwareSkin(_mount);
            if (_bump.composition == null)
                _bump.RebuildComposition();
            SpeedBumpComposition.SubtractHardwareHoles(_bump.composition, new[] { _mount });
            _preview.Invalidate();
        }
    }
}
#endif
