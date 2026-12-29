using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CourtAudioCard))]
public sealed class CourtAudioCardEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var card = (CourtAudioCard)target;
        if (GUILayout.Button("Auto Design Audio"))
        {
            Undo.RecordObject(card, "Auto Design Court Audio");
            card.AutoDesignAudio();
            var design = ScriptableObject.CreateInstance<AudioMufflerDesignScriptableObject>();
            design.spatialNode = card.spatialNode as SpatialGenerator4D;
            design.placementBudget = card.placementBudget;
            design.wantToHear.AddRange(card.wantToHear);
            design.wantToMuffle.AddRange(card.wantToMuffle);
            design.absorbers.AddRange(card.absorbers);
            design.bouncers.AddRange(card.bouncers);
            EditorUtility.SetDirty(card);
            AudioMufflerDesignerWindow.Open(design);
        }
        if (GUILayout.Button("Open Audio Muffler Configuration Wizard"))
            AudioMufflerDesignerWindow.Open();
    }
}
