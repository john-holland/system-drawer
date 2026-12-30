using System;
using System.Collections.Generic;
using System.Reflection;

public sealed class PersistenceReviewHit
{
    public string assemblyName;
    public string ns;
    public string typeName;
    public string memberName;
    public string kind;
    public string storageHint;
}

public static class PersistenceReviewScanner
{
    static readonly string[] Tokens =
    {
        "save", "load", "persist", "checkpoint", "rollback", "history", "merge",
        "persistentdatapath", "playerprefs"
    };

    public static List<PersistenceReviewHit> Scan()
    {
        var hits = new List<PersistenceReviewHit>();
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int a = 0; a < assemblies.Length; a++)
        {
            Assembly assembly = assemblies[a];
            string asmName = assembly.GetName().Name;
            if (string.IsNullOrEmpty(asmName) || SkipAssembly(asmName))
                continue;
            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = ex.Types; }
            if (types == null)
                continue;
            for (int t = 0; t < types.Length; t++)
            {
                Type type = types[t];
                if (type == null)
                    continue;
                Consider(hits, asmName, type, type.Name, type.Name);
                MemberInfo[] members;
                try { members = type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); }
                catch { continue; }
                for (int m = 0; m < members.Length; m++)
                    Consider(hits, asmName, type, members[m].Name, type.Name + "." + members[m].Name);
            }
        }
        return hits;
    }

    static bool SkipAssembly(string asmName)
    {
        return asmName.StartsWith("Unity", StringComparison.Ordinal)
            || asmName.StartsWith("System.", StringComparison.Ordinal)
            || asmName == "System"
            || asmName == "mscorlib"
            || asmName == "netstandard"
            || asmName.StartsWith("Mono.", StringComparison.Ordinal)
            || asmName.StartsWith("nunit", StringComparison.OrdinalIgnoreCase);
    }

    static void Consider(List<PersistenceReviewHit> hits, string asmName, Type type, string memberName, string hay)
    {
        string lower = (hay + " " + type.Name).ToLowerInvariant();
        string kind = KindOf(lower);
        if (kind == null)
            return;
        hits.Add(new PersistenceReviewHit
        {
            assemblyName = asmName,
            ns = string.IsNullOrEmpty(type.Namespace) ? "(global)" : type.Namespace,
            typeName = type.FullName,
            memberName = memberName,
            kind = kind,
            storageHint = StorageHint(lower)
        });
    }

    public static string KindOf(string lower)
    {
        if (string.IsNullOrEmpty(lower))
            return null;
        if (lower.Contains("votesave") || lower.Contains("voteledger") || lower.Contains("certified"))
            return "vote save";
        if (lower.Contains("instance") && (lower.Contains("save") || lower.Contains("load")))
            return "instance save";
        if (lower.Contains("checkpoint"))
            return "checkpoint";
        if (lower.Contains("rollback") || lower.Contains("rewind"))
            return "rollback";
        if (lower.Contains("history"))
            return "history";
        if (lower.Contains("merge"))
            return "merge";
        if (lower.Contains("server") && lower.Contains("save"))
            return "server save";
        if (lower.Contains("localsave") || lower.Contains("gamesessionlocalsave") || lower.Contains("save") || lower.Contains("persist") || lower.Contains("playerprefs") || lower.Contains("persistentdatapath"))
            return "local save";
        if (lower.Contains("load"))
            return "local save";
        for (int i = 0; i < Tokens.Length; i++)
        {
            if (lower.Contains(Tokens[i]))
                return "other";
        }
        return null;
    }

    static string StorageHint(string lower)
    {
        if (lower.Contains("playerprefs"))
            return "PlayerPrefs";
        if (lower.Contains("persistentdatapath") || lower.Contains("gamesession") || lower.Contains("instance"))
            return "persistentDataPath";
        if (lower.Contains("checkpoint") || lower.Contains("server"))
            return "network payload";
        return "runtime";
    }
}
