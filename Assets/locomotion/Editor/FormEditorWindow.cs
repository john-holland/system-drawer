using UnityEditor;
using UnityEngine;

public sealed class FormEditorWindow : EditorWindow
{
    FormDocument _form;
    Vector2 _scroll;
    string _assisted = "";

    [MenuItem("Window/System Drawer/Form Editor")]
    public static void Open()
    {
        GetWindow<FormEditorWindow>("Form Editor");
    }

    public static void Open(FormDocument form)
    {
        var window = GetWindow<FormEditorWindow>("Form Editor");
        window._form = form;
    }

    void OnGUI()
    {
        if (Event.current != null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            if (_form != null)
                _form.CloseOverlay();
            Close();
            Event.current.Use();
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        _form = (FormDocument)EditorGUILayout.ObjectField("Form", _form, typeof(FormDocument), true);
        if (_form == null)
        {
            EditorGUILayout.EndScrollView();
            return;
        }

        _form.header = EditorGUILayout.TextField("Header", _form.header);
        _form.footer = EditorGUILayout.TextField("Footer", _form.footer);
        _form.markdown = EditorGUILayout.TextArea(_form.markdown, GUILayout.MinHeight(160f));
        _form.isNotepad = EditorGUILayout.Toggle("Notepad", _form.isNotepad);
        _assisted = EditorGUILayout.TextField("Assisted writing", _assisted);
        if (GUILayout.Button("Stamp assisted writing") && _form.AcceptStroke(true))
            _form.StampProxy(_assisted);
        if (GUILayout.Button("Expand empty template"))
            _form.Expand(new object(), 0f);
        EditorGUILayout.EndScrollView();
    }
}
