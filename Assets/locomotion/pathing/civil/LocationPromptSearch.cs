using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public enum LocationPromptMode
{
    Subject = 0,
    Action = 1,
    Either = 2
}

[Serializable]
public sealed class LocationPromptHit
{
    public string sentence;
    public string subject;
    public string action;
    public Vector3 world;
    public float timeSeconds;
    public GameObject source;
    public float rank;
}

/// <summary>Location prompt search. Interpreter titles are optional; local parse always runs.</summary>
[Serializable]
public sealed class LocationPromptSearch
{
    public MonoBehaviour interpreter;
    public List<LocationPromptHit> corpus = new List<LocationPromptHit>();

    static readonly HashSet<string> Stop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "who", "at", "in", "on", "of", "to", "and", "or", "with"
    };

    public LocationPromptParse Parse(string sentence)
    {
        var parse = new LocationPromptParse { sentence = sentence ?? "" };
        TryInterpret(sentence, parse);
        LocalParse(sentence, parse);
        return parse;
    }

    public List<LocationPromptHit> Search(string prompt, Vector3 location, float timeSeconds, LocationPromptMode mode, IList<LocationPromptHit> extra = null)
    {
        var query = Parse(prompt);
        var hits = new List<LocationPromptHit>();
        Collect(hits, corpus);
        Collect(hits, extra);
        for (int i = 0; i < hits.Count; i++)
        {
            LocationPromptHit hit = hits[i];
            if (string.IsNullOrEmpty(hit.subject) || string.IsNullOrEmpty(hit.action))
            {
                var parsed = Parse(hit.sentence);
                if (string.IsNullOrEmpty(hit.subject))
                    hit.subject = parsed.subject;
                if (string.IsNullOrEmpty(hit.action))
                    hit.action = parsed.action;
            }
            hit.rank = Score(query, hit, mode) * 1000f
                - Vector3.Distance(location, hit.world)
                - Mathf.Abs(timeSeconds - hit.timeSeconds) * 0.01f;
        }
        hits.Sort((a, b) => b.rank.CompareTo(a.rank));
        return hits;
    }

    public LocationPromptHit SearchBest(string prompt, Vector3 location, float timeSeconds, LocationPromptMode mode, IList<LocationPromptHit> extra = null)
    {
        var hits = Search(prompt, location, timeSeconds, mode, extra);
        return hits.Count > 0 ? hits[0] : null;
    }

    static void Collect(List<LocationPromptHit> hits, IList<LocationPromptHit> source)
    {
        if (source == null)
            return;
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] != null)
                hits.Add(source[i]);
        }
    }

    static float Score(LocationPromptParse query, LocationPromptHit hit, LocationPromptMode mode)
    {
        float subject = Same(query.subject, hit.subject) ? 3f : ContainsWord(hit.sentence, query.subject) ? 1f : 0f;
        float action = Same(query.action, hit.action) ? 3f : ContainsWord(hit.sentence, query.action) ? 1f : 0f;
        if (mode == LocationPromptMode.Action && Same(hit.subject, hit.action))
            action += 1.5f;
        if (mode == LocationPromptMode.Subject && !Same(hit.subject, hit.action))
            subject += 1.5f;
        if (mode == LocationPromptMode.Subject)
            return subject * 2f + action * 0.25f;
        if (mode == LocationPromptMode.Action)
            return action * 2f + subject * 0.25f;
        return subject + action;
    }

    static bool Same(string a, string b)
    {
        return !string.IsNullOrEmpty(a)
            && string.Equals(BuiltInSynonyms.CanonicalizeToken(a), BuiltInSynonyms.CanonicalizeToken(b), StringComparison.OrdinalIgnoreCase);
    }

    static bool ContainsWord(string sentence, string word)
    {
        return !string.IsNullOrEmpty(sentence) && !string.IsNullOrEmpty(word)
            && (sentence.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0
                || sentence.IndexOf(BuiltInSynonyms.CanonicalizeToken(word), StringComparison.OrdinalIgnoreCase) >= 0);
    }

    void TryInterpret(string sentence, LocationPromptParse parse)
    {
        if (interpreter == null || interpreter.GetType().Name != "NarrativeLSTMPromptInterpreter")
            return;
        MethodInfo method = interpreter.GetType().GetMethod("Interpret", new[] { typeof(string) });
        if (method == null)
            return;
        object result = method.Invoke(interpreter, new object[] { sentence ?? "" });
        var list = result as System.Collections.IList;
        if (list == null || list.Count == 0)
            return;
        object first = list[0];
        if (first == null)
            return;
        FieldInfo title = first.GetType().GetField("title");
        if (title != null)
            parse.interpreterTitle = title.GetValue(first) as string;
    }

    static void LocalParse(string sentence, LocationPromptParse parse)
    {
        string[] tokens = Tokenize(sentence);
        string subject = null;
        string action = null;
        string lastContent = null;
        bool sawWho = false;
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (string.Equals(token, "who", StringComparison.OrdinalIgnoreCase))
            {
                sawWho = true;
                continue;
            }
            if (Stop.Contains(token))
                continue;
            string stem = Stem(BuiltInSynonyms.CanonicalizeToken(token));
            lastContent = stem;
            if (subject == null && !sawWho)
                subject = stem;
            if (LooksLikeVerb(token) && action == null)
                action = stem;
        }
        if (action == null)
            action = lastContent;
        if (string.IsNullOrEmpty(parse.subject))
            parse.subject = subject ?? "";
        if (string.IsNullOrEmpty(parse.action))
            parse.action = action ?? subject ?? "";
        if (!string.IsNullOrEmpty(parse.interpreterTitle) && string.IsNullOrEmpty(parse.subject))
            parse.subject = parse.interpreterTitle;
    }

    static bool LooksLikeVerb(string token)
    {
        if (string.IsNullOrEmpty(token) || token.Length < 3)
            return false;
        return token.EndsWith("s", StringComparison.OrdinalIgnoreCase)
            || token.EndsWith("ed", StringComparison.OrdinalIgnoreCase)
            || token.EndsWith("ing", StringComparison.OrdinalIgnoreCase);
    }

    static string Stem(string token)
    {
        if (string.IsNullOrEmpty(token))
            return "";
        string t = token.ToLowerInvariant();
        if (t.EndsWith("ing") && t.Length > 5)
            return t.Substring(0, t.Length - 3);
        if (t.EndsWith("ed") && t.Length > 4)
            return t.Substring(0, t.Length - 2);
        if (t.EndsWith("s") && !t.EndsWith("ss") && t.Length > 3)
            return t.Substring(0, t.Length - 1);
        return t;
    }

    static string[] Tokenize(string sentence)
    {
        if (string.IsNullOrWhiteSpace(sentence))
            return Array.Empty<string>();
        return sentence.Split(new[] { ' ', '\t', ',', '.', '?', '!', ';', ':' }, StringSplitOptions.RemoveEmptyEntries);
    }
}

[Serializable]
public sealed class LocationPromptParse
{
    public string sentence;
    public string subject;
    public string action;
    public string interpreterTitle;
}
