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

[Serializable]
public sealed class SpatialUiButton
{
    public string buttonId;
    public Rect bounds;
    public int order;
}

[Serializable]
public sealed class SpatialUiFragment
{
    public string buttonId;
    public Rect bounds;
}

/// <summary>Places form header, body, footer, and drawing slots in SpatialGenerator two-dimensional mode.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bedoga/Spatial Generator 2D")]
public sealed class SpatialGenerator2D : MonoBehaviour
{
    public SpatialGenerator generator;
    public FormDocument form;
    public List<FormPaperSlot> slots = new List<FormPaperSlot>();
    public bool invisibleOverlay = true;
    public float exposeFraction = 0.1f;
    public Rect overlayBounds;
    public List<SpatialUiButton> overlayButtons = new List<SpatialUiButton>();
    public List<SpatialUiFragment> overlayFragments = new List<SpatialUiFragment>();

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
        if (invisibleOverlay)
        {
            generator.showTreeVisualization = false;
            generator.showPlacementSlots = false;
        }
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

    public void SetInvisibleOverlay(Rect bounds, IList<SpatialUiButton> buttons)
    {
        invisibleOverlay = true;
        overlayBounds = bounds;
        overlayButtons.Clear();
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i] != null && !string.IsNullOrEmpty(buttons[i].buttonId))
                    overlayButtons.Add(buttons[i]);
            }
        }
        RebuildOverlay();
    }

    public void RebuildOverlay()
    {
        EnsureGenerator();
        overlayFragments.Clear();
        if (overlayBounds.width <= 0f || overlayBounds.height <= 0f)
            return;
        var cuts = new List<float>();
        cuts.Add(overlayBounds.yMin);
        cuts.Add(overlayBounds.yMax);
        for (int i = 0; i < overlayButtons.Count; i++)
        {
            Rect bounds = overlayButtons[i].bounds;
            cuts.Add(Mathf.Clamp(bounds.yMin, overlayBounds.yMin, overlayBounds.yMax));
            cuts.Add(Mathf.Clamp(bounds.yMax, overlayBounds.yMin, overlayBounds.yMax));
        }
        cuts.Sort();
        for (int c = 0; c < cuts.Count - 1; c++)
        {
            float y0 = cuts[c];
            float y1 = cuts[c + 1];
            if (y1 - y0 < 0.01f)
                continue;
            float mid = (y0 + y1) * 0.5f;
            var covering = new List<SpatialUiButton>();
            for (int i = 0; i < overlayButtons.Count; i++)
            {
                SpatialUiButton button = overlayButtons[i];
                if (button.bounds.yMin < mid && button.bounds.yMax > mid)
                    covering.Add(button);
            }
            covering.Sort(CompareButtons);
            EmitSlab(covering, y0, y1);
        }
        MergeFragments();
        generator.generationSize = new Vector3(Mathf.Max(0.01f, overlayBounds.width), Mathf.Max(0.01f, overlayBounds.height), 0.01f);
        generator.Initialize();
    }

    public string ForwardEvent(Vector2 point)
    {
        for (int i = overlayFragments.Count - 1; i >= 0; i--)
        {
            SpatialUiFragment fragment = overlayFragments[i];
            if (fragment != null && fragment.bounds.Contains(point))
                return fragment.buttonId;
        }
        return null;
    }

    public bool TryGetCoverage(string buttonId, out Rect coverage)
    {
        coverage = new Rect();
        bool found = false;
        for (int i = 0; i < overlayFragments.Count; i++)
        {
            SpatialUiFragment fragment = overlayFragments[i];
            if (fragment == null || fragment.buttonId != buttonId)
                continue;
            if (!found)
            {
                coverage = fragment.bounds;
                found = true;
            }
            else
            {
                float xMin = Mathf.Min(coverage.xMin, fragment.bounds.xMin);
                float yMin = Mathf.Min(coverage.yMin, fragment.bounds.yMin);
                float xMax = Mathf.Max(coverage.xMax, fragment.bounds.xMax);
                float yMax = Mathf.Max(coverage.yMax, fragment.bounds.yMax);
                coverage = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            }
        }
        return found;
    }

    void EmitSlab(List<SpatialUiButton> covering, float y0, float y1)
    {
        int count = covering.Count;
        if (count == 0)
            return;
        if (count == 1)
        {
            overlayFragments.Add(new SpatialUiFragment
            {
                buttonId = covering[0].buttonId,
                bounds = new Rect(covering[0].bounds.x, y0, covering[0].bounds.width, y1 - y0)
            });
            return;
        }
        float expose = Mathf.Max(1f, overlayBounds.width * Mathf.Clamp01(exposeFraction));
        float used = 0f;
        for (int i = 0; i < count - 1; i++)
        {
            float width = Mathf.Min(expose, Mathf.Max(1f, overlayBounds.width - used - 1f));
            overlayFragments.Add(new SpatialUiFragment
            {
                buttonId = covering[i].buttonId,
                bounds = new Rect(overlayBounds.x + used, y0, width, y1 - y0)
            });
            used += width;
        }
        overlayFragments.Add(new SpatialUiFragment
        {
            buttonId = covering[count - 1].buttonId,
            bounds = new Rect(overlayBounds.x + used, y0, Mathf.Max(1f, overlayBounds.width - used), y1 - y0)
        });
    }

    void MergeFragments()
    {
        overlayFragments.Sort(CompareFragments);
        for (int i = overlayFragments.Count - 1; i > 0; i--)
        {
            SpatialUiFragment current = overlayFragments[i];
            SpatialUiFragment prev = overlayFragments[i - 1];
            if (current.buttonId != prev.buttonId)
                continue;
            if (Mathf.Abs(current.bounds.x - prev.bounds.x) > 0.01f || Mathf.Abs(current.bounds.width - prev.bounds.width) > 0.01f)
                continue;
            if (Mathf.Abs(current.bounds.yMin - prev.bounds.yMax) > 0.01f)
                continue;
            prev.bounds = Rect.MinMaxRect(prev.bounds.xMin, prev.bounds.yMin, prev.bounds.xMax, current.bounds.yMax);
            overlayFragments.RemoveAt(i);
        }
    }

    static int CompareButtons(SpatialUiButton a, SpatialUiButton b)
    {
        int order = a.order.CompareTo(b.order);
        if (order != 0)
            return order;
        return string.CompareOrdinal(a.buttonId, b.buttonId);
    }

    static int CompareFragments(SpatialUiFragment a, SpatialUiFragment b)
    {
        int id = string.CompareOrdinal(a.buttonId, b.buttonId);
        if (id != 0)
            return id;
        int y = a.bounds.y.CompareTo(b.bounds.y);
        if (y != 0)
            return y;
        return a.bounds.x.CompareTo(b.bounds.x);
    }
}
