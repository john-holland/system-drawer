using UnityEditor;
using UnityEngine;

public sealed class ConversationTravelAgentWindow : EditorWindow
{
    ConversationTravelAgent _agent;

    [MenuItem("Window/System Drawer/Conversation Travel Agent")]
    public static void Open()
    {
        GetWindow<ConversationTravelAgentWindow>("Conversation Travel Agent");
    }

    void OnGUI()
    {
        _agent = (ConversationTravelAgent)EditorGUILayout.ObjectField("Agent", _agent, typeof(ConversationTravelAgent), true);
        if (_agent == null)
            return;
        if (GUILayout.Button("Prebake"))
            _agent.Prebake();
        float[] diamond = _agent.diamond01 ?? new float[4];
        float[] red = { 1f, 1f, 1f, 1f };
        Rect rect = GUILayoutUtility.GetRect(220f, 220f);
        PowerDiamondDrawer.DrawOverlay(rect, new[] { "Audibility", "Comprehension", "Timeliness", "Outcome" }, diamond, red, diamond, 0f);
        EditorGUILayout.LabelField("Success", _agent.Success01().ToString("0.###"));
    }
}
