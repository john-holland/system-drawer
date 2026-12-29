using System;
using System.Collections.Generic;
using Locomotion.Narrative;
using Planetary.TimeTravel;
using UnityEngine;

public enum PayrollAccount
{
    Cash,
    WagesExpense,
    HealthCareExpense,
    DentalCareExpense,
    HsaExpense,
    FsaExpense,
    RetirementMatchExpense,
    RetirementNonelectiveExpense,
    RetirementPayableTraditional,
    RetirementPayableRoth,
    HsaPayable,
    FsaPayable,
    HealthPremiumPayable,
    DentalPremiumPayable,
    PerkExpense,
    PerkPayable,
    TaxWithholdingPayable,
    CompanyTaxExpense,
    CompanyTaxPayable,
    DonationIncome,
    CharitableAsset,
    DonationPayable
}

public enum PayMode
{
    Salary = 0,
    PerHour = 1,
    PerChore = 2
}

public enum CoverageTier
{
    Employee = 0,
    Spouse = 1,
    Family = 2
}

public enum PerkEventType
{
    OneTime = 0,
    Reoccuring = 1
}

[Serializable]
public sealed class PayrollSafeguards
{
    public bool safeguardsEnabled = true;
    public bool requireBalance = true;
    public bool requireCashCover = true;
    public bool refuseNegativeNet = true;
    public bool refusePercentSumOverOne = true;
    public bool requireHighDeductibleForHsa = true;
    public bool clampRates = true;
    public bool enforceMatchCap = true;
    public bool skipTriggeredInstants = true;
    public bool floorDebtAtZero = true;
    public bool pruneHiddenCards = true;
    public bool lienAtRedLimit = true;

    public bool On(bool option) => safeguardsEnabled && option;
}

[Serializable]
public sealed class PerkInpaint
{
    public string perkId = "perk";
    [TextArea] public string inpaintPrompt;
    public bool hasInpaint;
    public float employerAmount;
    public float employeeAmount;
    public bool deferToRemit;
    public PerkEventType eventType = PerkEventType.Reoccuring;
    public NarrativeDateTime when;

    public bool Posts => hasInpaint && (employerAmount > 0f || employeeAmount > 0f);

    public PerkInpaint Clone()
    {
        return new PerkInpaint
        {
            perkId = perkId,
            inpaintPrompt = inpaintPrompt,
            hasInpaint = hasInpaint,
            employerAmount = employerAmount,
            employeeAmount = employeeAmount,
            deferToRemit = deferToRemit,
            eventType = eventType,
            when = when
        };
    }
}

[Serializable]
public sealed class PayrollEmployee
{
    public string personaKey = "employee";
    public PayMode payMode = PayMode.Salary;
    public float gross = 1000f;
    public float hourlyRate = 25f;
    public float choreRate = 40f;
    public float hoursThisPeriod;
    public float choresThisPeriod;
    public CoverageTier tier = CoverageTier.Employee;
    public float employerHealth = 200f;
    public float employeeHealth = 40f;
    public float employerDental = 50f;
    public float employeeDental = 10f;
    public float traditionalRate;
    public float rothRate;
    public float hsaEmployeeRate;
    public float fsaEmployeeRate;
    public float hsaEmployerRate;
    public float fsaEmployerRate;
    public float nonelectiveRate;
    public bool matchOn;
    public bool employerContributionsRoth;
    public float matchWageCap = 0.06f;
    public float matchOfDeferral = 1f;
    public HealthCareCoverageApproval approval;
    public EmployeeTaxForm tax = new EmployeeTaxForm();
    public List<PerkInpaint> perks = new List<PerkInpaint>();

    public PayrollEmployee Clone()
    {
        var copy = new PayrollEmployee
        {
            personaKey = personaKey,
            payMode = payMode,
            gross = gross,
            hourlyRate = hourlyRate,
            choreRate = choreRate,
            hoursThisPeriod = hoursThisPeriod,
            choresThisPeriod = choresThisPeriod,
            tier = tier,
            employerHealth = employerHealth,
            employeeHealth = employeeHealth,
            employerDental = employerDental,
            employeeDental = employeeDental,
            traditionalRate = traditionalRate,
            rothRate = rothRate,
            hsaEmployeeRate = hsaEmployeeRate,
            fsaEmployeeRate = fsaEmployeeRate,
            hsaEmployerRate = hsaEmployerRate,
            fsaEmployerRate = fsaEmployerRate,
            nonelectiveRate = nonelectiveRate,
            matchOn = matchOn,
            employerContributionsRoth = employerContributionsRoth,
            matchWageCap = matchWageCap,
            matchOfDeferral = matchOfDeferral,
            approval = approval,
            tax = tax != null ? tax.Clone() : new EmployeeTaxForm()
        };
        if (perks != null)
            for (int i = 0; i < perks.Count; i++)
                if (perks[i] != null)
                    copy.perks.Add(perks[i].Clone());
        return copy;
    }

    public float PeriodGross()
    {
        if (payMode == PayMode.PerHour)
            return hourlyRate * hoursThisPeriod;
        if (payMode == PayMode.PerChore)
            return choreRate * choresThisPeriod;
        return gross;
    }
}

[Serializable]
public sealed class PayrollLine
{
    public PayrollAccount account;
    public float debit;
    public float credit;
    public string memo;
}

[Serializable]
public sealed class PayrollJournalEntry
{
    public string entryId;
    public float narrativeSeconds;
    public List<PayrollLine> lines = new List<PayrollLine>();
}

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Payroll Book")]
public sealed class PayrollBook : MonoBehaviour
{
    public string companyId = "company";
    public float openingCash = 100000f;
    public PayrollSafeguards safeguards = new PayrollSafeguards();
    public List<PayrollEmployee> employees = new List<PayrollEmployee>();
    public EconomicOverlay overlay;
    public List<PayrollJournalEntry> entries = new List<PayrollJournalEntry>();
    public float lastCashOut;
    public float lastCashBefore;

    readonly Dictionary<PayrollAccount, float> _balance = new Dictionary<PayrollAccount, float>();
    bool _open;

    public float Cash => Get(PayrollAccount.Cash);

    public float Get(PayrollAccount account)
    {
        EnsureOpen();
        return _balance.TryGetValue(account, out float value) ? value : 0f;
    }

    public void EnsureOpen()
    {
        if (_open)
            return;
        _open = true;
        _balance[PayrollAccount.Cash] = openingCash;
    }

    public bool Post(IList<PayrollEmployee> people, float narrativeSeconds, int periodsPerYear, TaxRetinue retinue, out string entryId)
    {
        entryId = null;
        EnsureOpen();
        var lines = new List<PayrollLine>();
        if (!BuildRun(people, periodsPerYear, retinue, lines))
            return false;
        entryId = Commit(lines, narrativeSeconds);
        return true;
    }

    public bool PostLines(List<PayrollLine> lines, float narrativeSeconds, out string entryId)
    {
        entryId = null;
        EnsureOpen();
        if (lines == null || !Accept(lines))
            return false;
        entryId = Commit(lines, narrativeSeconds);
        return true;
    }

    public bool PostDonation(float amount, bool incoming, float narrativeSeconds, out string entryId)
    {
        entryId = null;
        EnsureOpen();
        if (amount <= 0f)
            return false;
        var lines = new List<PayrollLine>();
        if (incoming)
        {
            Add(lines, PayrollAccount.Cash, amount, 0f, "donation-in");
            Add(lines, PayrollAccount.DonationIncome, 0f, amount, "donation-in");
        }
        else
        {
            Add(lines, PayrollAccount.DonationPayable, amount, 0f, "donation-out");
            Add(lines, PayrollAccount.Cash, 0f, amount, "donation-out");
        }
        if (!Accept(lines))
            return false;
        entryId = Commit(lines, narrativeSeconds);
        return true;
    }

    public bool PostCharitableAsset(float amount, bool incoming, float narrativeSeconds, out string entryId)
    {
        entryId = null;
        EnsureOpen();
        if (amount <= 0f)
            return false;
        var lines = new List<PayrollLine>();
        if (incoming)
        {
            Add(lines, PayrollAccount.CharitableAsset, amount, 0f, "charitable-asset-in");
            Add(lines, PayrollAccount.DonationIncome, 0f, amount, "charitable-asset-in");
        }
        else
        {
            Add(lines, PayrollAccount.DonationPayable, amount, 0f, "charitable-asset-out");
            Add(lines, PayrollAccount.CharitableAsset, 0f, amount, "charitable-asset-out");
        }
        if (!Accept(lines))
            return false;
        entryId = Commit(lines, narrativeSeconds);
        return true;
    }

    public bool PostPerk(PerkInpaint perk, float narrativeSeconds, out string entryId)
    {
        entryId = null;
        EnsureOpen();
        if (perk == null || !perk.Posts)
            return false;
        var lines = new List<PayrollLine>();
        AppendPerk(perk, lines, employerExpense: true);
        if (!Accept(lines))
            return false;
        entryId = Commit(lines, narrativeSeconds);
        return true;
    }

    public void RestoreTo(float narrativeSeconds)
    {
        _balance.Clear();
        _open = true;
        _balance[PayrollAccount.Cash] = openingCash;
        if (entries == null)
            return;
        TemporalFold.ApplyInOrder(
            entries,
            narrativeSeconds,
            entry => entry.narrativeSeconds,
            entry =>
            {
                Apply(entry);
                return true;
            },
            Comparer<float>.Default);
        Mirror();
    }

    public bool Reverse(string entryId)
    {
        if (entries == null || string.IsNullOrEmpty(entryId))
            return false;
        int removed = entries.RemoveAll(entry => entry != null && entry.entryId == entryId);
        if (removed == 0)
            return false;
        RestoreTo(float.MaxValue);
        return true;
    }

    public float SumDebit(PayrollAccount account, float fromSeconds, float toSeconds)
    {
        return SumSide(account, fromSeconds, toSeconds, debit: true);
    }

    public float SumCredit(PayrollAccount account, float fromSeconds, float toSeconds)
    {
        return SumSide(account, fromSeconds, toSeconds, debit: false);
    }

    public void DebitPayable(PayrollAccount account, float amount)
    {
        if (amount <= 0f)
            return;
        Debit(account, amount);
    }

    public void CreditCash(float amount)
    {
        if (amount > 0f)
            Credit(PayrollAccount.Cash, amount);
    }

    bool BuildRun(IList<PayrollEmployee> people, int periodsPerYear, TaxRetinue retinue, List<PayrollLine> lines)
    {
        if (people == null)
            return false;
        for (int i = 0; i < people.Count; i++)
        {
            PayrollEmployee person = people[i];
            if (person == null)
                continue;
            if (!AppendEmployee(person, periodsPerYear, retinue, lines))
                return false;
        }
        return Accept(lines);
    }

    bool AppendEmployee(PayrollEmployee person, int periodsPerYear, TaxRetinue retinue, List<PayrollLine> lines)
    {
        PayrollSafeguards gate = safeguards ?? new PayrollSafeguards();
        float traditional = Rate(person.traditionalRate, gate);
        float roth = Rate(person.rothRate, gate);
        float hsaEe = Rate(person.hsaEmployeeRate, gate);
        float fsaEe = Rate(person.fsaEmployeeRate, gate);
        float hsaEr = Rate(person.hsaEmployerRate, gate);
        float fsaEr = Rate(person.fsaEmployerRate, gate);
        float nonelective = Rate(person.nonelectiveRate, gate);
        if (person.approval != null && !person.approval.highDeductible && gate.On(gate.requireHighDeductibleForHsa))
        {
            hsaEe = 0f;
            hsaEr = 0f;
        }
        float percentSum = traditional + roth + hsaEe + fsaEe;
        if (gate.On(gate.refusePercentSumOverOne) && percentSum > 1f)
            return false;

        float mult = TierMultiplier(person);
        float erHealth = person.employerHealth * mult;
        float eeHealth = person.employeeHealth * mult;
        float erDental = person.employerDental * mult;
        float eeDental = person.employeeDental * mult;
        float gross = person.PeriodGross();
        float tradDollars = traditional * gross;
        float rothDollars = roth * gross;
        float hsaEeDollars = hsaEe * gross;
        float fsaEeDollars = fsaEe * gross;
        float withholding = Withholding(person, gross, periodsPerYear, retinue, gate);
        float perkEe = 0f;
        if (person.perks != null)
        {
            for (int i = 0; i < person.perks.Count; i++)
            {
                PerkInpaint perk = person.perks[i];
                if (perk != null && perk.Posts && perk.eventType == PerkEventType.Reoccuring)
                    perkEe += perk.employeeAmount;
            }
        }
        float net = gross - tradDollars - rothDollars - hsaEeDollars - fsaEeDollars - eeHealth - eeDental - withholding - perkEe;
        if (gate.On(gate.refuseNegativeNet) && net < -1e-4f)
            return false;

        var wage = new List<PayrollLine>();
        Add(wage, PayrollAccount.WagesExpense, gross, 0f, person.personaKey);
        if (net >= 0f)
            Add(wage, PayrollAccount.Cash, 0f, net, person.personaKey);
        else
            Add(wage, PayrollAccount.Cash, -net, 0f, person.personaKey);
        Add(wage, PayrollAccount.RetirementPayableTraditional, 0f, tradDollars, person.personaKey);
        Add(wage, PayrollAccount.RetirementPayableRoth, 0f, rothDollars, person.personaKey);
        Add(wage, PayrollAccount.HsaPayable, 0f, hsaEeDollars, person.personaKey);
        Add(wage, PayrollAccount.FsaPayable, 0f, fsaEeDollars, person.personaKey);
        Add(wage, PayrollAccount.HealthPremiumPayable, 0f, eeHealth, person.personaKey);
        Add(wage, PayrollAccount.DentalPremiumPayable, 0f, eeDental, person.personaKey);
        Add(wage, PayrollAccount.PerkPayable, 0f, perkEe, person.personaKey);
        Add(wage, PayrollAccount.TaxWithholdingPayable, 0f, withholding, person.personaKey);
        lines.AddRange(wage);

        Add(lines, PayrollAccount.HealthCareExpense, erHealth, 0f, person.personaKey);
        Add(lines, PayrollAccount.HealthPremiumPayable, eeHealth, 0f, person.personaKey);
        Add(lines, PayrollAccount.Cash, 0f, erHealth + eeHealth, person.personaKey);
        Add(lines, PayrollAccount.DentalCareExpense, erDental, 0f, person.personaKey);
        Add(lines, PayrollAccount.DentalPremiumPayable, eeDental, 0f, person.personaKey);
        Add(lines, PayrollAccount.Cash, 0f, erDental + eeDental, person.personaKey);
        Add(lines, PayrollAccount.HsaExpense, hsaEr * gross, 0f, person.personaKey);
        Add(lines, PayrollAccount.HsaPayable, 0f, hsaEr * gross, person.personaKey);
        Add(lines, PayrollAccount.FsaExpense, fsaEr * gross, 0f, person.personaKey);
        Add(lines, PayrollAccount.FsaPayable, 0f, fsaEr * gross, person.personaKey);

        float nonelectiveDollars = nonelective * gross;
        PayrollAccount retirement = person.employerContributionsRoth
            ? PayrollAccount.RetirementPayableRoth
            : PayrollAccount.RetirementPayableTraditional;
        Add(lines, PayrollAccount.RetirementNonelectiveExpense, nonelectiveDollars, 0f, person.personaKey);
        Add(lines, retirement, 0f, nonelectiveDollars, person.personaKey);

        if (person.matchOn)
        {
            float cap = person.matchWageCap * gross;
            float baseDeferral = tradDollars + rothDollars;
            float matched = gate.On(gate.enforceMatchCap) ? Mathf.Min(baseDeferral, cap) : baseDeferral;
            float match = matched * person.matchOfDeferral;
            Add(lines, PayrollAccount.RetirementMatchExpense, match, 0f, person.personaKey);
            Add(lines, retirement, 0f, match, person.personaKey);
        }

        if (person.perks != null)
        {
            for (int i = 0; i < person.perks.Count; i++)
            {
                PerkInpaint perk = person.perks[i];
                if (perk != null && perk.Posts && perk.eventType == PerkEventType.Reoccuring)
                    AppendPerk(perk, lines, employerExpense: true);
            }
        }
        return true;
    }

    void AppendPerk(PerkInpaint perk, List<PayrollLine> lines, bool employerExpense)
    {
        string memo = perk.perkId + "|" + perk.inpaintPrompt + "|" + perk.eventType;
        Add(lines, PayrollAccount.PerkExpense, perk.employerAmount, 0f, memo);
        if (!perk.deferToRemit)
        {
            Add(lines, PayrollAccount.PerkPayable, perk.employeeAmount, 0f, memo);
            Add(lines, PayrollAccount.Cash, 0f, perk.employerAmount + perk.employeeAmount, memo);
        }
        else
        {
            Add(lines, PayrollAccount.PerkPayable, 0f, perk.employerAmount, memo);
        }
        _ = employerExpense;
    }

    bool Accept(List<PayrollLine> lines)
    {
        PayrollSafeguards gate = safeguards ?? new PayrollSafeguards();
        float debits = 0f;
        float credits = 0f;
        float cashCredits = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            debits += lines[i].debit;
            credits += lines[i].credit;
            if (lines[i].account == PayrollAccount.Cash)
                cashCredits += lines[i].credit;
        }
        if (gate.On(gate.requireBalance) && Mathf.Abs(debits - credits) > 0.02f)
            return false;
        if (gate.On(gate.requireCashCover) && cashCredits > Get(PayrollAccount.Cash) + 0.02f)
            return false;
        return true;
    }

    string Commit(List<PayrollLine> lines, float narrativeSeconds)
    {
        lastCashBefore = Get(PayrollAccount.Cash);
        var entry = new PayrollJournalEntry
        {
            entryId = Guid.NewGuid().ToString("N"),
            narrativeSeconds = narrativeSeconds,
            lines = lines
        };
        if (entries == null)
            entries = new List<PayrollJournalEntry>();
        entries.Add(entry);
        Apply(entry);
        lastCashOut = Mathf.Max(0f, lastCashBefore - Get(PayrollAccount.Cash));
        Mirror();
        return entry.entryId;
    }

    void Apply(PayrollJournalEntry entry)
    {
        if (entry?.lines == null)
            return;
        for (int i = 0; i < entry.lines.Count; i++)
        {
            PayrollLine line = entry.lines[i];
            if (line.debit > 0f)
                Debit(line.account, line.debit);
            if (line.credit > 0f)
                Credit(line.account, line.credit);
        }
    }

    float Withholding(PayrollEmployee person, float gross, int periodsPerYear, TaxRetinue retinue, PayrollSafeguards gate)
    {
        EmployeeTaxForm form = person.tax ?? new EmployeeTaxForm();
        int periods = Mathf.Max(1, periodsPerYear);
        float annual = gross * periods - form.dependentCount * TaxRetinue.DependentAllowance;
        if (annual < 0f)
            annual = 0f;
        float bracket = retinue != null ? retinue.RequestBracket(annual, form.filingStatus).rate : 0f;
        float rate = bracket + form.extraRate;
        if (gate.On(gate.clampRates))
            rate = Mathf.Clamp01(rate);
        return gross * rate;
    }

    float Rate(float rate, PayrollSafeguards gate)
    {
        return gate.On(gate.clampRates) ? Mathf.Clamp01(rate) : rate;
    }

    static float TierMultiplier(PayrollEmployee person)
    {
        float employee = 1f;
        float spouse = 1.6f;
        float family = 2.2f;
        if (person.approval != null)
        {
            employee = person.approval.tierEmployee;
            spouse = person.approval.tierSpouse;
            family = person.approval.tierFamily;
        }
        switch (person.tier)
        {
            case CoverageTier.Spouse: return spouse;
            case CoverageTier.Family: return family;
            default: return employee;
        }
    }

    static void Add(List<PayrollLine> lines, PayrollAccount account, float debit, float credit, string memo)
    {
        if (debit <= 0f && credit <= 0f)
            return;
        lines.Add(new PayrollLine { account = account, debit = debit, credit = credit, memo = memo });
    }

    void Debit(PayrollAccount account, float amount)
    {
        if (IsCreditNormal(account))
            AddBalance(account, -amount);
        else
            AddBalance(account, amount);
    }

    void Credit(PayrollAccount account, float amount)
    {
        if (IsCreditNormal(account))
            AddBalance(account, amount);
        else
            AddBalance(account, -amount);
    }

    static bool IsCreditNormal(PayrollAccount account)
    {
        switch (account)
        {
            case PayrollAccount.RetirementPayableTraditional:
            case PayrollAccount.RetirementPayableRoth:
            case PayrollAccount.HsaPayable:
            case PayrollAccount.FsaPayable:
            case PayrollAccount.HealthPremiumPayable:
            case PayrollAccount.DentalPremiumPayable:
            case PayrollAccount.PerkPayable:
            case PayrollAccount.TaxWithholdingPayable:
            case PayrollAccount.CompanyTaxPayable:
            case PayrollAccount.DonationIncome:
                return true;
            default:
                return false;
        }
    }

    void AddBalance(PayrollAccount account, float delta)
    {
        _balance.TryGetValue(account, out float value);
        _balance[account] = value + delta;
    }

    float SumSide(PayrollAccount account, float fromSeconds, float toSeconds, bool debit)
    {
        float sum = 0f;
        if (entries == null)
            return 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            PayrollJournalEntry entry = entries[i];
            if (entry == null || entry.narrativeSeconds < fromSeconds || entry.narrativeSeconds > toSeconds || entry.lines == null)
                continue;
            for (int j = 0; j < entry.lines.Count; j++)
            {
                if (entry.lines[j].account != account)
                    continue;
                sum += debit ? entry.lines[j].debit : entry.lines[j].credit;
            }
        }
        return sum;
    }

    void Mirror()
    {
        if (overlay != null)
            EconomicOverlay.UpsertBalance(overlay, "cash", Get(PayrollAccount.Cash));
    }
}
