using System;
using System.Collections.Generic;
using Planetary.TimeTravel;
using UnityEngine;

public enum MonitaryKind
{
    PayrollRemit = 0,
    CompanyTax = 1
}

[Serializable]
public sealed class MonitaryTransaction
{
    public string fromParty;
    public string toParty;
    public float amount;
    public float narrativeSeconds;
    public MonitaryKind kind;
    public PayrollAccount account;
}

[Serializable]
public sealed class MonitaryObligation
{
    public string fromParty;
    public string toParty;
    public PayrollAccount account;
    public float original = 0f;
    public float remaining;
    public float narrativeSeconds;
    public MonitaryKind kind;
}

[AddComponentMenu("Locomotion/Civil/Central Monitary Index")]
public sealed class CentralMonitaryIndex : MonoBehaviour
{
    public EconomicReviewPlatform platform;
    public List<MonitaryTransaction> transactions = new List<MonitaryTransaction>();
    public List<MonitaryObligation> obligations = new List<MonitaryObligation>();
    public List<PartyCash> partyCash = new List<PartyCash>();

    [Serializable]
    public sealed class PartyCash
    {
        public string partyId;
        public float cash;
    }

    public float CashOf(string partyId)
    {
        PartyCash row = Find(partyId);
        return row != null ? row.cash : 0f;
    }

    public bool Remit(
        PayrollBook book,
        string fromParty,
        string toParty,
        IList<PayrollAccount> accounts,
        float narrativeSeconds,
        MonitaryKind kind)
    {
        if (book == null || accounts == null)
            return false;
        PlatformSafeguards gate = platform != null ? platform.safeguards : null;
        bool wrong = platform != null && (!platform.IsCompany(fromParty) || !platform.IsGovernment(toParty));
        if (wrong && (gate == null || gate.On(gate.refuseWrongParty)))
            return false;

        for (int i = 0; i < accounts.Count; i++)
        {
            float owed = book.Get(accounts[i]);
            float already = OpenRemaining(accounts[i], fromParty);
            float fresh = owed - already;
            if (fresh > 0.001f)
                obligations.Add(new MonitaryObligation
                {
                    fromParty = fromParty,
                    toParty = toParty,
                    account = accounts[i],
                    original = fresh,
                    remaining = fresh,
                    narrativeSeconds = narrativeSeconds,
                    kind = kind
                });
        }
        Settle(book, narrativeSeconds);
        return true;
    }

    public void RestoreTo(float narrativeSeconds)
    {
        var prior = transactions;
        transactions = new List<MonitaryTransaction>();
        obligations = new List<MonitaryObligation>();
        partyCash = new List<PartyCash>();
        if (prior == null)
            return;
        TemporalFold.ApplyInOrder(
            prior,
            narrativeSeconds,
            tx => tx.narrativeSeconds,
            tx =>
            {
                transactions.Add(tx);
                AddCash(tx.toParty, tx.amount);
                return true;
            },
            Comparer<float>.Default);
    }

    void Settle(PayrollBook book, float narrativeSeconds)
    {
        obligations.Sort((a, b) => a.narrativeSeconds.CompareTo(b.narrativeSeconds));
        for (int i = 0; i < obligations.Count; i++)
        {
            MonitaryObligation obligation = obligations[i];
            if (obligation == null || obligation.remaining <= 0.001f)
                continue;
            float cash = book.Cash;
            if (cash <= 0.001f)
                break;
            float paid = Mathf.Min(obligation.remaining, cash);
            var lines = new List<PayrollLine>
            {
                new PayrollLine { account = obligation.account, debit = paid, memo = "remit" },
                new PayrollLine { account = PayrollAccount.Cash, credit = paid, memo = "remit" }
            };
            if (!book.PostLines(lines, narrativeSeconds, out _))
                break;
            obligation.remaining -= paid;
            AddCash(obligation.toParty, paid);
            transactions.Add(new MonitaryTransaction
            {
                fromParty = obligation.fromParty,
                toParty = obligation.toParty,
                amount = paid,
                narrativeSeconds = narrativeSeconds,
                kind = obligation.kind,
                account = obligation.account
            });
        }
        for (int i = obligations.Count - 1; i >= 0; i--)
            if (obligations[i] == null || obligations[i].remaining <= 0.001f)
                obligations.RemoveAt(i);
    }

    float OpenRemaining(PayrollAccount account, string fromParty)
    {
        float sum = 0f;
        for (int i = 0; i < obligations.Count; i++)
        {
            MonitaryObligation obligation = obligations[i];
            if (obligation != null && obligation.account == account && obligation.fromParty == fromParty)
                sum += obligation.remaining;
        }
        return sum;
    }

    void AddCash(string partyId, float amount)
    {
        PartyCash row = Find(partyId);
        if (row == null)
        {
            row = new PartyCash { partyId = partyId };
            partyCash.Add(row);
        }
        row.cash += amount;
    }

    PartyCash Find(string partyId)
    {
        if (partyCash == null)
            partyCash = new List<PartyCash>();
        for (int i = 0; i < partyCash.Count; i++)
            if (partyCash[i] != null && partyCash[i].partyId == partyId)
                return partyCash[i];
        return null;
    }
}
