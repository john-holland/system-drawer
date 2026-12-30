using System;
using System.Collections.Generic;
using System.Reflection;
using Locomotion.Narrative;
using UnityEngine;

public enum PredicateCompare
{
    LessThan = 0,
    LessThanOrEqual = 1,
    GreaterThan = 2,
    GreaterThanOrEqual = 3,
    Equal = 4,
    NotEqual = 5
}

public enum MutationOp
{
    Set = 0,
    Add = 1,
    Scale = 2,
    ClampMin = 3,
    ClampMax = 4,
    WarnOnly = 5
}

public enum RuleSeverity
{
    Warn = 0,
    Error = 1
}

[Serializable]
public sealed class PredicateTuple
{
    public string targetKey;
    public string memberName;
    public PredicateCompare compare = PredicateCompare.Equal;
    public float numberValue;
    public string textValue;
    public bool useText;
}

[Serializable]
public sealed class RuleMutation
{
    public string targetKey;
    public string memberName;
    public MutationOp op = MutationOp.Set;
    public float amount;
    public string text;
}

[Serializable]
public sealed class RuleAdjustment
{
    public string targetRuleId;
    public bool setPredicateValue;
    public float predicateValue;
    public bool addMutationAmount;
    public float mutationAmountDelta;
}

[Serializable]
public sealed class PredicateRule
{
    public string ruleId;
    public int priority;
    public bool enabled = true;
    public List<string> retinueIds = new List<string>();
    public float predicateValue;
    public List<PredicateTuple> predicates = new List<PredicateTuple>();
    public RuleMutation mutation = new RuleMutation();
    public List<string> vetoRuleIds = new List<string>();
    public List<RuleAdjustment> adjustments = new List<RuleAdjustment>();
    public string behaviorTreeNodeName;
    public string dialogueNodeId;
    public string dialogueOption;
    public List<string> filterWords = new List<string>();
}

[Serializable]
public sealed class RuleWarning
{
    public string ruleId;
    public RuleSeverity severity = RuleSeverity.Warn;
    public string message;
}

[Serializable]
public sealed class WordMutationEntry
{
    public string word;
    public string functionName;
}

public sealed class WordMutationMap
{
    public readonly List<WordMutationEntry> entries = new List<WordMutationEntry>();

    public void Set(string word, string functionName)
    {
        if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(functionName))
            return;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && string.Equals(entries[i].word, word, StringComparison.OrdinalIgnoreCase))
            {
                entries[i].functionName = functionName;
                return;
            }
        }
        entries.Add(new WordMutationEntry { word = word, functionName = functionName });
    }

    public string Find(string word)
    {
        if (string.IsNullOrEmpty(word))
            return null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && string.Equals(entries[i].word, word, StringComparison.OrdinalIgnoreCase))
                return entries[i].functionName;
        }
        return null;
    }
}

public sealed class RuleInspectContext
{
    public string behaviorTreeNodeName;
    public string dialogueNodeId;
    public string dialogueOption;
    public int slice = -1;
    public string path;
    public int objectCount;
}

/// <summary>
/// Predicate and mutation rules scoped to retinues. Other rules can adjust or veto a rule before it mutates.
/// </summary>
public sealed class PredicateRulesEngine
{
    public readonly List<PredicateRule> rules = new List<PredicateRule>();
    public readonly List<RuleWarning> warnings = new List<RuleWarning>();
    public readonly WordMutationMap wordMap = new WordMutationMap();
    public RuleInspectContext inspect;

    public void AddRule(PredicateRule rule)
    {
        if (rule != null)
            rules.Add(rule);
    }

    public void ClearWarnings()
    {
        warnings.Clear();
    }

    public List<RuleWarning> Evaluate(IList<string> retinueIds, IDictionary<string, object> targets)
    {
        var matched = new List<PredicateRule>();
        for (int i = 0; i < rules.Count; i++)
        {
            PredicateRule rule = rules[i];
            if (rule == null || !rule.enabled || !RetinueMatches(rule, retinueIds) || !ContextMatches(rule))
                continue;
            if (!PredicatesHold(rule, targets))
                continue;
            matched.Add(rule);
        }

        matched.Sort((a, b) => b.priority.CompareTo(a.priority));
        var vetoed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < matched.Count; i++)
        {
            PredicateRule rule = matched[i];
            ApplyAdjustments(rule, matched);
        }
        for (int i = 0; i < matched.Count; i++)
        {
            PredicateRule rule = matched[i];
            if (rule.vetoRuleIds == null)
                continue;
            for (int v = 0; v < rule.vetoRuleIds.Count; v++)
            {
                string id = rule.vetoRuleIds[v];
                if (string.IsNullOrEmpty(id))
                    continue;
                vetoed.Add(id);
                warnings.Add(new RuleWarning
                {
                    ruleId = rule.ruleId,
                    severity = RuleSeverity.Warn,
                    message = "vetoed " + id
                });
            }
        }
        for (int i = 0; i < matched.Count; i++)
        {
            PredicateRule rule = matched[i];
            if (!string.IsNullOrEmpty(rule.ruleId) && vetoed.Contains(rule.ruleId))
                continue;
            ApplyMutation(rule, targets);
        }
        return warnings;
    }

    public void InspectNode(int slice, string path, int objectCount, IList<string> retinueIds, IDictionary<string, object> targets)
    {
        inspect = new RuleInspectContext
        {
            slice = slice,
            path = path,
            objectCount = objectCount
        };
        if (targets != null)
        {
            targets["node"] = new RuleNodeSample
            {
                slice = slice,
                path = path,
                objectCount = objectCount
            };
        }
        Evaluate(retinueIds, targets);
        inspect = null;
    }

    public void Warn(string ruleId, string message, RuleSeverity severity = RuleSeverity.Warn)
    {
        warnings.Add(new RuleWarning { ruleId = ruleId, severity = severity, message = message });
    }

    static bool RetinueMatches(PredicateRule rule, IList<string> retinueIds)
    {
        if (rule.retinueIds == null || rule.retinueIds.Count == 0)
            return true;
        if (retinueIds == null || retinueIds.Count == 0)
            return false;
        for (int i = 0; i < rule.retinueIds.Count; i++)
        {
            string id = rule.retinueIds[i];
            if (string.IsNullOrEmpty(id))
                continue;
            for (int j = 0; j < retinueIds.Count; j++)
            {
                if (string.Equals(id, retinueIds[j], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    bool ContextMatches(PredicateRule rule)
    {
        if (!string.IsNullOrEmpty(rule.behaviorTreeNodeName))
        {
            if (inspect == null || !string.Equals(rule.behaviorTreeNodeName, inspect.behaviorTreeNodeName, StringComparison.Ordinal))
                return false;
        }
        if (!string.IsNullOrEmpty(rule.dialogueNodeId))
        {
            if (inspect == null || !string.Equals(rule.dialogueNodeId, inspect.dialogueNodeId, StringComparison.Ordinal))
                return false;
        }
        if (!string.IsNullOrEmpty(rule.dialogueOption))
        {
            if (inspect == null || !string.Equals(rule.dialogueOption, inspect.dialogueOption, StringComparison.Ordinal))
                return false;
        }
        return true;
    }

    bool PredicatesHold(PredicateRule rule, IDictionary<string, object> targets)
    {
        if (rule.predicates == null || rule.predicates.Count == 0)
            return true;
        bool wrote = false;
        for (int i = 0; i < rule.predicates.Count; i++)
        {
            PredicateTuple tuple = rule.predicates[i];
            if (tuple == null || !TryRead(targets, tuple.targetKey, tuple.memberName, out object value))
                return false;
            if (!wrote && TryNumber(value, out float number))
            {
                rule.predicateValue = number;
                wrote = true;
            }
            if (!Compare(value, tuple))
                return false;
        }
        return true;
    }

    static void ApplyAdjustments(PredicateRule source, List<PredicateRule> matched)
    {
        if (source.adjustments == null)
            return;
        for (int i = 0; i < source.adjustments.Count; i++)
        {
            RuleAdjustment adjustment = source.adjustments[i];
            if (adjustment == null || string.IsNullOrEmpty(adjustment.targetRuleId))
                continue;
            for (int j = 0; j < matched.Count; j++)
            {
                PredicateRule target = matched[j];
                if (target == null || !string.Equals(target.ruleId, adjustment.targetRuleId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (adjustment.setPredicateValue)
                    target.predicateValue = adjustment.predicateValue;
                if (adjustment.addMutationAmount && target.mutation != null)
                    target.mutation.amount += adjustment.mutationAmountDelta;
            }
        }
    }

    void ApplyMutation(PredicateRule rule, IDictionary<string, object> targets)
    {
        RuleMutation mutation = rule.mutation;
        if (mutation == null || mutation.op == MutationOp.WarnOnly)
        {
            if (mutation != null && mutation.op == MutationOp.WarnOnly)
                Warn(rule.ruleId, string.IsNullOrEmpty(mutation.text) ? rule.ruleId : mutation.text);
            return;
        }
        if (string.IsNullOrEmpty(mutation.targetKey) || string.IsNullOrEmpty(mutation.memberName))
            return;
        if (!TryRead(targets, mutation.targetKey, mutation.memberName, out object current))
            return;
        if (!string.IsNullOrEmpty(mutation.text) && mutation.op == MutationOp.Set)
        {
            TryWrite(targets, mutation.targetKey, mutation.memberName, mutation.text);
            return;
        }
        if (!TryNumber(current, out float number))
            return;
        float next = number;
        switch (mutation.op)
        {
            case MutationOp.Set:
                next = mutation.amount;
                break;
            case MutationOp.Add:
                next = number + mutation.amount;
                break;
            case MutationOp.Scale:
                next = number * mutation.amount;
                break;
            case MutationOp.ClampMin:
                next = Mathf.Max(number, mutation.amount);
                break;
            case MutationOp.ClampMax:
                next = Mathf.Min(number, mutation.amount);
                break;
        }
        TryWrite(targets, mutation.targetKey, mutation.memberName, next);
    }

    public static bool TryRead(IDictionary<string, object> targets, string targetKey, string memberName, out object value)
    {
        value = null;
        if (targets == null || string.IsNullOrEmpty(targetKey) || string.IsNullOrEmpty(memberName))
            return false;
        if (!targets.TryGetValue(targetKey, out object target) || target == null)
            return false;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase;
        Type type = target.GetType();
        PropertyInfo property = type.GetProperty(memberName, flags);
        if (property != null && property.GetIndexParameters().Length == 0)
        {
            value = property.GetValue(target, null);
            return true;
        }
        FieldInfo field = type.GetField(memberName, flags);
        if (field != null)
        {
            value = field.GetValue(target);
            return true;
        }
        MethodInfo method = type.GetMethod(memberName, flags, null, Type.EmptyTypes, null);
        if (method != null)
        {
            value = method.Invoke(target, null);
            return true;
        }
        return false;
    }

    public static bool TryWrite(IDictionary<string, object> targets, string targetKey, string memberName, object value)
    {
        if (targets == null || string.IsNullOrEmpty(targetKey) || string.IsNullOrEmpty(memberName))
            return false;
        if (!targets.TryGetValue(targetKey, out object target) || target == null)
            return false;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase;
        Type type = target.GetType();
        FieldInfo field = type.GetField(memberName, flags);
        if (field != null)
        {
            field.SetValue(target, ConvertValue(value, field.FieldType));
            return true;
        }
        PropertyInfo property = type.GetProperty(memberName, flags);
        if (property != null && property.CanWrite && property.GetIndexParameters().Length == 0)
        {
            property.SetValue(target, ConvertValue(value, property.PropertyType), null);
            return true;
        }
        return false;
    }

    static object ConvertValue(object value, Type type)
    {
        if (value == null)
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        if (type.IsInstanceOfType(value))
            return value;
        if (type == typeof(float))
            return Convert.ToSingle(value);
        if (type == typeof(int))
            return Convert.ToInt32(value);
        if (type == typeof(bool))
            return Convert.ToBoolean(value);
        if (type == typeof(string))
            return Convert.ToString(value);
        return value;
    }

    static bool Compare(object value, PredicateTuple tuple)
    {
        if (tuple.useText)
        {
            string text = value != null ? Convert.ToString(value) : "";
            string expected = tuple.textValue ?? "";
            int cmp = string.Compare(text, expected, StringComparison.OrdinalIgnoreCase);
            return CompareInt(cmp, tuple.compare);
        }
        if (!TryNumber(value, out float number))
            return false;
        return CompareFloat(number, tuple.numberValue, tuple.compare);
    }

    static bool CompareFloat(float value, float expected, PredicateCompare compare)
    {
        switch (compare)
        {
            case PredicateCompare.LessThan: return value < expected;
            case PredicateCompare.LessThanOrEqual: return value <= expected;
            case PredicateCompare.GreaterThan: return value > expected;
            case PredicateCompare.GreaterThanOrEqual: return value >= expected;
            case PredicateCompare.NotEqual: return Mathf.Abs(value - expected) > 0.0001f;
            default: return Mathf.Abs(value - expected) <= 0.0001f;
        }
    }

    static bool CompareInt(int cmp, PredicateCompare compare)
    {
        switch (compare)
        {
            case PredicateCompare.LessThan: return cmp < 0;
            case PredicateCompare.LessThanOrEqual: return cmp <= 0;
            case PredicateCompare.GreaterThan: return cmp > 0;
            case PredicateCompare.GreaterThanOrEqual: return cmp >= 0;
            case PredicateCompare.NotEqual: return cmp != 0;
            default: return cmp == 0;
        }
    }

    static bool TryNumber(object value, out float number)
    {
        number = 0f;
        if (value == null)
            return false;
        if (value is float f) { number = f; return true; }
        if (value is int i) { number = i; return true; }
        if (value is double d) { number = (float)d; return true; }
        if (value is bool b) { number = b ? 1f : 0f; return true; }
        if (value is Enum) { number = Convert.ToInt32(value); return true; }
        return float.TryParse(Convert.ToString(value), out number);
    }
}

public sealed class RuleNodeSample
{
    public int slice;
    public string path;
    public int objectCount;
}

/// <summary>Depth-first inspection of behavior trees, dialogue, and narrative trees.</summary>
public static class RuleInspection
{
    public static int WalkBehaviorTree(BehaviorTree tree, PredicateRulesEngine engine, IList<string> retinueIds, IDictionary<string, object> targets)
    {
        if (tree == null || tree.rootNode == null || engine == null)
            return 0;
        int visited = 0;
        var stack = new Stack<BehaviorTreeNode>();
        stack.Push(tree.rootNode);
        while (stack.Count > 0)
        {
            BehaviorTreeNode node = stack.Pop();
            if (node == null)
                continue;
            visited++;
            engine.inspect = new RuleInspectContext { behaviorTreeNodeName = node.gameObject != null ? node.gameObject.name : node.name };
            engine.Evaluate(retinueIds, targets);
            engine.inspect = null;
            if (node.children == null)
                continue;
            for (int i = node.children.Count - 1; i >= 0; i--)
            {
                if (node.children[i] != null)
                    stack.Push(node.children[i]);
            }
        }
        return visited;
    }

    public static List<DialogueNodeDto> WalkDialogue(IList<DialogueNodeDto> roots, WordMutationMap map, List<RuleWarning> warnings)
    {
        var copies = new List<DialogueNodeDto>();
        if (roots == null)
            return copies;
        for (int i = 0; i < roots.Count; i++)
            copies.Add(CopyDialogue(roots[i]));
        int visited = 0;
        for (int i = 0; i < copies.Count; i++)
            visited += WalkDialogueNode(copies[i], map, warnings);
        return copies;
    }

    public static int CountDialogue(IList<DialogueNodeDto> roots)
    {
        int visited = 0;
        if (roots == null)
            return 0;
        var stack = new Stack<DialogueNodeDto>();
        for (int i = roots.Count - 1; i >= 0; i--)
            if (roots[i] != null)
                stack.Push(roots[i]);
        while (stack.Count > 0)
        {
            DialogueNodeDto node = stack.Pop();
            visited++;
            if (node.children == null)
                continue;
            for (int i = node.children.Count - 1; i >= 0; i--)
                if (node.children[i] != null)
                    stack.Push(node.children[i]);
        }
        return visited;
    }

    public static int WalkNarrative(NarrativeNode root, Action<NarrativeNode> visit)
    {
        if (root == null)
            return 0;
        int visited = 0;
        var stack = new Stack<NarrativeNode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            NarrativeNode node = stack.Pop();
            if (node == null)
                continue;
            visited++;
            visit?.Invoke(node);
            List<NarrativeNode> children = null;
            if (node is NarrativeSequenceNode sequence)
                children = sequence.children;
            else if (node is NarrativeSelectorNode selector)
                children = selector.children;
            if (children == null)
                continue;
            for (int i = children.Count - 1; i >= 0; i--)
                if (children[i] != null)
                    stack.Push(children[i]);
        }
        return visited;
    }

    static int WalkDialogueNode(DialogueNodeDto node, WordMutationMap map, List<RuleWarning> warnings)
    {
        if (node == null)
            return 0;
        ApplyWords(node, map, warnings);
        int visited = 1;
        if (node.children == null)
            return visited;
        for (int i = 0; i < node.children.Count; i++)
            visited += WalkDialogueNode(node.children[i], map, warnings);
        return visited;
    }

    static void ApplyWords(DialogueNodeDto node, WordMutationMap map, List<RuleWarning> warnings)
    {
        if (map == null)
            return;
        ApplyWordText(node.text, node, map, warnings, false);
        if (node.options == null)
            return;
        for (int i = node.options.Count - 1; i >= 0; i--)
            ApplyWordText(node.options[i], node, map, warnings, true, i);
    }

    static void ApplyWordText(string text, DialogueNodeDto node, WordMutationMap map, List<RuleWarning> warnings, bool option, int optionIndex = -1)
    {
        if (string.IsNullOrEmpty(text))
            return;
        for (int i = 0; i < map.entries.Count; i++)
        {
            WordMutationEntry entry = map.entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.word))
                continue;
            if (text.IndexOf(entry.word, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            string fn = entry.functionName ?? "";
            if (string.Equals(fn, "dropOption", StringComparison.OrdinalIgnoreCase) && option && optionIndex >= 0)
                node.options.RemoveAt(optionIndex);
            else if (string.Equals(fn, "forbid", StringComparison.OrdinalIgnoreCase) && option && optionIndex >= 0)
                node.options.RemoveAt(optionIndex);
            if (warnings != null && (string.Equals(fn, "warn", StringComparison.OrdinalIgnoreCase) || string.Equals(fn, "forbid", StringComparison.OrdinalIgnoreCase)))
            {
                warnings.Add(new RuleWarning
                {
                    ruleId = "dialogue." + entry.word,
                    severity = RuleSeverity.Warn,
                    message = fn + " " + entry.word
                });
            }
            if (string.Equals(fn, "dropOption", StringComparison.OrdinalIgnoreCase) || string.Equals(fn, "forbid", StringComparison.OrdinalIgnoreCase))
                break;
        }
    }

    static DialogueNodeDto CopyDialogue(DialogueNodeDto source)
    {
        if (source == null)
            return null;
        var copy = new DialogueNodeDto
        {
            id = source.id,
            kind = source.kind,
            text = source.text,
            presentation = source.presentation,
            answerId = source.answerId,
            goal = source.goal,
            predicate4d = source.predicate4d,
            completion4d = source.completion4d,
            continueWithDialogue = source.continueWithDialogue,
            speakerKey = source.speakerKey,
            visMode = source.visMode,
            audioRef = source.audioRef,
            dialogActorId = source.dialogActorId,
            charStart = source.charStart,
            charEnd = source.charEnd,
            seconds = source.seconds,
            options = source.options != null ? new List<string>(source.options) : new List<string>(),
            children = new List<DialogueNodeDto>()
        };
        if (source.children != null)
        {
            for (int i = 0; i < source.children.Count; i++)
                copy.children.Add(CopyDialogue(source.children[i]));
        }
        return copy;
    }
}
