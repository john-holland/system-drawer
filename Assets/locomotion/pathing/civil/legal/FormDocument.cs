using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml.Linq;
using UnityEngine;

[Serializable]
public sealed class FormHistoryStamp
{
    public float narrativeSeconds;
    public string markdown;
    public string header;
    public string footer;
}

[Serializable]
public sealed class FormMemo
{
    public string memoId;
    public string text;
}

/// <summary>Writable form: markdown, header, footer, margins, page numbers, memos, and drawing tags.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Form Document")]
public sealed class FormDocument : MonoBehaviour
{
    public string formId = "form";
    [TextArea] public string markdown = "";
    public string header;
    public string footer;
    public float marginLeft = 0.08f;
    public float marginRight = 0.08f;
    public float marginTop = 0.08f;
    public float marginBottom = 0.08f;
    public bool pageNumbers = true;
    public bool isNotepad;
    public bool overlayOpen = true;
    public List<FormMemo> memos = new List<FormMemo>();
    public List<FormHistoryStamp> history = new List<FormHistoryStamp>();
    public PenInkDrawingTarget drawing;
    public PaintStrokeStamper stamper;
    public PaintCanvas canvas;
    public XDocument xml;
    public string expandedText;

    void Awake()
    {
        if (drawing == null)
            drawing = GetComponent<PenInkDrawingTarget>() ?? GetComponentInChildren<PenInkDrawingTarget>();
        if (canvas == null)
            canvas = GetComponent<PaintCanvas>() ?? GetComponentInChildren<PaintCanvas>();
        if (stamper == null)
            stamper = GetComponent<PaintStrokeStamper>() ?? GetComponentInChildren<PaintStrokeStamper>();
    }

    public void RecordHistory(float narrativeSeconds)
    {
        history.Add(new FormHistoryStamp
        {
            narrativeSeconds = narrativeSeconds,
            markdown = markdown,
            header = header,
            footer = footer
        });
    }

    public XDocument LoadXml()
    {
        xml = FormMarkdownXml.Parse(markdown, header, footer, memos);
        return xml;
    }

    public string Expand(object template, float narrativeSeconds)
    {
        RecordHistory(narrativeSeconds);
        LoadXml();
        FormTemplateExpander.Expand(xml, template);
        FormConsumerSet.Apply(xml, this);
        expandedText = FormMarkdownXml.Flatten(xml);
        markdown = expandedText;
        return expandedText;
    }

    public bool CloseOverlay()
    {
        overlayOpen = false;
        return true;
    }

    public bool AcceptStroke(bool hasBackingSurface)
    {
        if (!isNotepad)
            return drawing != null;
        return hasBackingSurface || drawing != null;
    }

    public void StampProxy(string text)
    {
        if (drawing == null)
            return;
        drawing.sourceText = text ?? "";
        if (stamper != null && canvas != null)
            stamper.canvas = canvas;
    }
}

public static class FormMarkdownXml
{
    public static XDocument Parse(string markdown, string header, string footer, List<FormMemo> memos)
    {
        var root = new XElement("form",
            new XElement("header", header ?? ""),
            new XElement("body"),
            new XElement("footer", footer ?? ""));
        var body = root.Element("body");
        string[] lines = (markdown ?? "").Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("# "))
                body.Add(new XElement("heading", line.Substring(2)));
            else if (line.StartsWith("> "))
                body.Add(new XElement("memo", line.Substring(2)));
            else if (line.IndexOf("<Drawing", StringComparison.OrdinalIgnoreCase) >= 0)
                body.Add(new XElement("drawing", Attr(line, "id")));
            else if (!string.IsNullOrWhiteSpace(line))
                body.Add(new XElement("paragraph", line));
        }
        if (memos != null)
        {
            for (int i = 0; i < memos.Count; i++)
            {
                if (memos[i] != null)
                    body.Add(new XElement("memo", memos[i].text ?? ""));
            }
        }
        return new XDocument(root);
    }

    public static string Flatten(XDocument xml)
    {
        if (xml == null || xml.Root == null)
            return "";
        var parts = new List<string>();
        foreach (var el in xml.Root.Descendants())
        {
            if (el.Name == "heading" || el.Name == "paragraph" || el.Name == "memo" || el.Name == "field")
                parts.Add(el.Value);
        }
        return string.Join("\n", parts);
    }

    static string Attr(string line, string name)
    {
        string key = name + "=\"";
        int start = line.IndexOf(key, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return "";
        start += key.Length;
        int end = line.IndexOf('"', start);
        return end > start ? line.Substring(start, end - start) : "";
    }
}

public static class FormTemplateExpander
{
    public static readonly XName Expanded = "expanded";
    public static readonly XName Path = "path";

    public static void Expand(XDocument xml, object template)
    {
        if (xml == null || xml.Root == null || template == null)
            return;
        ExpandObject(xml.Root, template, "", true);
        ExpandObject(xml.Root, template, "", false);
    }

    static void ExpandObject(XElement root, object obj, string prefix, bool rootsOnly)
    {
        if (obj == null)
            return;
        Type type = obj.GetType();
        foreach (var prop in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            object value = prop.GetValue(obj, null);
            string path = string.IsNullOrEmpty(prefix) ? prop.Name : prefix + "." + prop.Name;
            bool nested = value != null && !(value is string) && !prop.PropertyType.IsPrimitive && !prop.PropertyType.IsEnum;
            if (rootsOnly && nested)
                continue;
            if (!rootsOnly && nested)
            {
                ExpandObject(root, value, path, false);
                continue;
            }
            if (!rootsOnly && string.IsNullOrEmpty(prefix))
                continue;
            Replace(root, path, value != null ? value.ToString() : "");
        }
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            object value = field.GetValue(obj);
            string path = string.IsNullOrEmpty(prefix) ? field.Name : prefix + "." + field.Name;
            bool nested = value != null && !(value is string) && !field.FieldType.IsPrimitive && !field.FieldType.IsEnum;
            if (rootsOnly && nested)
                continue;
            if (!rootsOnly && nested)
            {
                ExpandObject(root, value, path, false);
                continue;
            }
            if (!rootsOnly && string.IsNullOrEmpty(prefix))
                continue;
            Replace(root, path, value != null ? value.ToString() : "");
        }
    }

    static void Replace(XElement root, string path, string value)
    {
        string token = "{{" + path + "}}";
        foreach (var el in root.Descendants())
        {
            if (el.HasElements)
                continue;
            if (el.Value != null && el.Value.IndexOf(token, StringComparison.Ordinal) >= 0)
            {
                el.Value = el.Value.Replace(token, value ?? "");
                el.SetAttributeValue(Expanded, "1");
                el.SetAttributeValue(Path, path);
                el.AddAnnotation(path);
            }
        }
    }
}

public abstract class FormConsumer
{
    public abstract void Read(XDocument xml, FormDocument form);
}

public sealed class FormSectionConsumer : FormConsumer
{
    public override void Read(XDocument xml, FormDocument form)
    {
        if (xml?.Root == null)
            return;
        foreach (var heading in xml.Root.Descendants("heading"))
            heading.SetAttributeValue("consumed", "section");
    }
}

public sealed class FormFieldConsumer : FormConsumer
{
    public override void Read(XDocument xml, FormDocument form)
    {
        if (xml?.Root == null)
            return;
        foreach (var el in xml.Root.Descendants())
        {
            if ((string)el.Attribute(FormTemplateExpander.Expanded) == "1")
                el.SetAttributeValue("consumed", "field");
        }
    }
}

public sealed class FormRepeatConsumer : FormConsumer
{
    public override void Read(XDocument xml, FormDocument form)
    {
        if (xml?.Root == null)
            return;
        foreach (var el in xml.Root.Descendants("repeat"))
            el.SetAttributeValue("consumed", "repeat");
    }
}

public sealed class FormDrawingConsumer : FormConsumer
{
    public override void Read(XDocument xml, FormDocument form)
    {
        if (xml?.Root == null || form == null)
            return;
        foreach (var drawing in xml.Root.Descendants("drawing"))
        {
            drawing.SetAttributeValue("consumed", "drawing");
            if (form.drawing != null)
                form.StampProxy(drawing.Value);
        }
    }
}

public static class FormConsumerSet
{
    public static void Apply(XDocument xml, FormDocument form)
    {
        new FormSectionConsumer().Read(xml, form);
        new FormFieldConsumer().Read(xml, form);
        new FormRepeatConsumer().Read(xml, form);
        new FormDrawingConsumer().Read(xml, form);
    }
}
