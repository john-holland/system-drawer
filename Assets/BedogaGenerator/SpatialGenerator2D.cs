using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class FormPaperSlot
{
    public string slotId;
    public Vector2 min;
    public Vector2 max;
}

/// <summary>Places form header, body, footer, and drawing slots in SpatialGenerator two-dimensional mode.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bedoga/Spatial Generator 2D")]
public sealed class SpatialGenerator2D : MonoBehaviour
{
    public SpatialGenerator generator;
    public FormDocument form;
    public List<FormPaperSlot> slots = new List<FormPaperSlot>();

    void Awake()
    {
        EnsureGenerator();
    }

    public void EnsureGenerator()
    {
        if (generator == null)
            generator = GetComponent<SpatialGenerator>() ?? gameObject.AddComponent<SpatialGenerator>();
        generator.mode = SpatialGenerator.GenerationMode.TwoDimensional;
        generator.generationSize = new Vector3(1f, 1.414f, 0.01f);
    }

    public List<FormPaperSlot> Layout(FormDocument document)
    {
        form = document != null ? document : form;
        EnsureGenerator();
        slots.Clear();
        float left = form != null ? form.marginLeft : 0.08f;
        float right = 1f - (form != null ? form.marginRight : 0.08f);
        float top = 1.414f - (form != null ? form.marginTop : 0.08f);
        float bottom = form != null ? form.marginBottom : 0.08f;
        slots.Add(new FormPaperSlot { slotId = "header", min = new Vector2(left, top - 0.12f), max = new Vector2(right, top) });
        slots.Add(new FormPaperSlot { slotId = "body", min = new Vector2(left, bottom + 0.12f), max = new Vector2(right, top - 0.14f) });
        slots.Add(new FormPaperSlot { slotId = "footer", min = new Vector2(left, bottom), max = new Vector2(right, bottom + 0.1f) });
        if (form != null && form.markdown != null && form.markdown.IndexOf("<Drawing", StringComparison.OrdinalIgnoreCase) >= 0)
            slots.Add(new FormPaperSlot { slotId = "drawing", min = new Vector2(left, bottom + 0.14f), max = new Vector2(right, bottom + 0.4f) });
        generator.Initialize();
        return slots;
    }
}
