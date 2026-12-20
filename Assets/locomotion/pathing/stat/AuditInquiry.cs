using System;
using System.Collections.Generic;

[Serializable]
public sealed class AuditItem
{
    public string id;
    public float actual;
    public float allowed;
}

public static class AuditInquiry
{
    public static List<TItem> Overages<TItem, TAmount>(
        IList<TItem> items,
        Func<TItem, TAmount> actual,
        Func<TItem, TAmount> allowed,
        IComparer<TAmount> order)
    {
        var kept = new List<TItem>();
        if (items == null || actual == null || allowed == null)
            return kept;
        order ??= Comparer<TAmount>.Default;
        for (int i = 0; i < items.Count; i++)
        {
            TItem item = items[i];
            if (item == null)
                continue;
            if (order.Compare(actual(item), allowed(item)) > 0)
                kept.Add(item);
        }
        return kept;
    }

    public static int SelectWhere<TItem>(IList<TItem> items, Func<TItem, bool> predicate, IList<TItem> into)
    {
        if (items == null || predicate == null || into == null)
            return 0;
        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            TItem item = items[i];
            if (item != null && predicate(item))
            {
                into.Add(item);
                count++;
            }
        }
        return count;
    }

    public static float Sum(IList<AuditItem> items, Func<AuditItem, bool> predicate)
    {
        float sum = 0f;
        if (items == null)
            return 0f;
        predicate ??= (_ => true);
        for (int i = 0; i < items.Count; i++)
        {
            AuditItem item = items[i];
            if (item != null && predicate(item))
                sum += item.actual;
        }
        return sum;
    }

    public static int Count<TItem>(IList<TItem> items, Func<TItem, bool> predicate)
    {
        if (items == null || predicate == null)
            return 0;
        int count = 0;
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null && predicate(items[i]))
                count++;
        return count;
    }
}
