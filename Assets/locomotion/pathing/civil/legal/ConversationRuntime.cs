using System.Collections.Generic;
using UnityEngine;

/// <summary>Runtime conversation with dialogue tree id and success measures.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Conversation")]
public sealed class Conversation : MonoBehaviour
{
    public ConversationCard card;
    public string dialogTreeSetId;
    public List<string> spoken = new List<string>();
    [Range(0f, 1f)] public float audibility01 = 0.8f;
    [Range(0f, 1f)] public float comprehension01 = 0.75f;
    [Range(0f, 1f)] public float timeliness01 = 0.7f;
    [Range(0f, 1f)] public float desiredOutcome01 = 0.5f;

    public void Bind(ConversationCard source)
    {
        card = source;
        if (source == null)
            return;
        dialogTreeSetId = source.dialogTreeSetId;
        audibility01 = source.audibility01;
        comprehension01 = source.comprehension01;
        timeliness01 = source.timeliness01;
        if (!string.IsNullOrEmpty(source.line))
            spoken.Add(source.line);
    }

    public float Success01()
    {
        return Mathf.Clamp01((audibility01 + comprehension01 + timeliness01 + desiredOutcome01) * 0.25f);
    }

    public float[] Diamond01()
    {
        return new[] { audibility01, comprehension01, timeliness01, desiredOutcome01 };
    }
}
