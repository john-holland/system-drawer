using System;
using System.Collections.Generic;
using UnityEngine;

public enum FilingStatus
{
    Single = 0,
    MarriedJoint = 1,
    MarriedSeparate = 2,
    HeadOfHousehold = 3
}

[Serializable]
public sealed class TaxBracket
{
    public FilingStatus filingStatus = FilingStatus.Single;
    public float incomeFloor;
    public float rate;
}

[Serializable]
public sealed class TaxRetinue
{
    public const float DependentAllowance = 4000f;
    public List<TaxBracket> brackets = new List<TaxBracket>();

    public TaxBracket RequestBracket(float annualizedGross, FilingStatus status)
    {
        TaxBracket best = null;
        if (brackets == null)
            return new TaxBracket { filingStatus = status, rate = 0f };
        for (int i = 0; i < brackets.Count; i++)
        {
            TaxBracket bracket = brackets[i];
            if (bracket == null || bracket.filingStatus != status || bracket.incomeFloor > annualizedGross)
                continue;
            if (best == null || bracket.incomeFloor >= best.incomeFloor)
                best = bracket;
        }
        return best ?? new TaxBracket { filingStatus = status, rate = 0f };
    }
}

[Serializable]
public sealed class EmployeeTaxForm
{
    public string personaKey;
    public FilingStatus filingStatus = FilingStatus.Single;
    public int dependentCount;
    public float extraRate;
    public bool submitted;
    public float submittedSeconds;

    public EmployeeTaxForm Clone()
    {
        return new EmployeeTaxForm
        {
            personaKey = personaKey,
            filingStatus = filingStatus,
            dependentCount = dependentCount,
            extraRate = extraRate,
            submitted = submitted,
            submittedSeconds = submittedSeconds
        };
    }
}

[Serializable]
public sealed class EmployerTaxForm
{
    public string companyId;
    public float periodStart;
    public float periodEnd;
    public float wagesPaid;
    public float taxWithheld;
    public bool submitted;
    public float submittedSeconds;
}

[Serializable]
public sealed class CompanyTaxForm
{
    public string companyId;
    public float periodStart;
    public float periodEnd;
    public float taxableIncome;
    public float taxDue;
    public bool submitted;
    public float submittedSeconds;
}

[Serializable]
public sealed class PlatformSafeguards
{
    public bool safeguardsEnabled = true;
    public bool refuseCrossSet = true;
    public bool requireFormMatchesBook = true;
    public bool refuseWrongParty = true;

    public bool On(bool option) => safeguardsEnabled && option;
}

[Serializable]
public sealed class ReviewReference
{
    public string partyId;
}

[AddComponentMenu("Locomotion/Civil/Economic Review Platform")]
public class EconomicReviewPlatform : MonoBehaviour
{
    public TaxRetinue retinue = new TaxRetinue();
    public PlatformSafeguards safeguards = new PlatformSafeguards();
    public List<ReviewReference> governmentReferences = new List<ReviewReference>();
    public List<ReviewReference> companyReferences = new List<ReviewReference>();
    public List<EmployerTaxForm> employerForms = new List<EmployerTaxForm>();
    public List<CompanyTaxForm> companyForms = new List<CompanyTaxForm>();
    public Func<AuditItem, bool> customPredicate;

    public TaxBracket RequestBracket(float annualizedGross, FilingStatus status)
    {
        return (retinue ?? new TaxRetinue()).RequestBracket(annualizedGross, status);
    }

    public bool AddGovernment(string partyId)
    {
        return Add(governmentReferences, companyReferences, partyId);
    }

    public bool AddCompany(string partyId)
    {
        return Add(companyReferences, governmentReferences, partyId);
    }

    public bool IsGovernment(string partyId) => Contains(governmentReferences, partyId);
    public bool IsCompany(string partyId) => Contains(companyReferences, partyId);

    public EmployerTaxForm RequestEmployerForm(string companyId)
    {
        if (!IsCompany(companyId) && (safeguards == null || safeguards.On(safeguards.refuseCrossSet)))
            return null;
        return Latest(employerForms, companyId);
    }

    public bool AcceptEmployer(PayrollBook book, EmployerTaxForm form)
    {
        if (book == null || form == null)
            return false;
        if (!IsCompany(form.companyId) && (safeguards == null || safeguards.On(safeguards.refuseCrossSet)))
            return false;
        float wages = book.SumDebit(PayrollAccount.WagesExpense, form.periodStart, form.periodEnd);
        float withheld = book.SumCredit(PayrollAccount.TaxWithholdingPayable, form.periodStart, form.periodEnd);
        bool match = Mathf.Abs(form.wagesPaid - wages) <= 0.05f && Mathf.Abs(form.taxWithheld - withheld) <= 0.05f;
        if (!match && (safeguards == null || safeguards.On(safeguards.requireFormMatchesBook)))
            return false;
        form.submitted = true;
        if (employerForms == null)
            employerForms = new List<EmployerTaxForm>();
        employerForms.Add(form);
        return true;
    }

    public bool AcceptCompany(PayrollBook book, CompanyTaxForm form, FilingStatus status)
    {
        if (book == null || form == null)
            return false;
        if (!IsCompany(form.companyId) && (safeguards == null || safeguards.On(safeguards.refuseCrossSet)))
            return false;
        float wages = book.SumDebit(PayrollAccount.WagesExpense, form.periodStart, form.periodEnd);
        float rate = RequestBracket(wages, status).rate;
        form.taxableIncome = wages;
        form.taxDue = wages * rate;
        var lines = new List<PayrollLine>
        {
            new PayrollLine { account = PayrollAccount.CompanyTaxExpense, debit = form.taxDue, memo = form.companyId },
            new PayrollLine { account = PayrollAccount.CompanyTaxPayable, credit = form.taxDue, memo = form.companyId }
        };
        string id;
        if (!book.PostLines(lines, form.periodEnd, out id))
            return false;
        form.submitted = true;
        if (companyForms == null)
            companyForms = new List<CompanyTaxForm>();
        companyForms.Add(form);
        return true;
    }

    public List<AuditItem> Audit(IList<AuditItem> lines)
    {
        var found = AuditInquiry.Overages(lines, item => item.actual, item => item.allowed, Comparer<float>.Default);
        if (customPredicate != null && lines != null)
        {
            var extra = new List<AuditItem>();
            AuditInquiry.SelectWhere(lines, customPredicate, extra);
            for (int i = 0; i < extra.Count; i++)
            {
                if (!found.Contains(extra[i]))
                    found.Add(extra[i]);
            }
        }
        return found;
    }

    public void RestoreSubmissions(float narrativeSeconds)
    {
        Drop(employerForms, narrativeSeconds);
        Drop(companyForms, narrativeSeconds);
    }

    bool Add(List<ReviewReference> into, List<ReviewReference> other, string partyId)
    {
        if (string.IsNullOrEmpty(partyId))
            return false;
        if (Contains(other, partyId) && (safeguards == null || safeguards.On(safeguards.refuseCrossSet)))
            return false;
        if (into == null)
            return false;
        if (!Contains(into, partyId))
            into.Add(new ReviewReference { partyId = partyId });
        return true;
    }

    static bool Contains(List<ReviewReference> list, string partyId)
    {
        if (list == null)
            return false;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null && list[i].partyId == partyId)
                return true;
        return false;
    }

    static EmployerTaxForm Latest(List<EmployerTaxForm> forms, string companyId)
    {
        EmployerTaxForm best = null;
        if (forms == null)
            return null;
        for (int i = 0; i < forms.Count; i++)
        {
            EmployerTaxForm form = forms[i];
            if (form == null || form.companyId != companyId || !form.submitted)
                continue;
            if (best == null || form.submittedSeconds >= best.submittedSeconds)
                best = form;
        }
        return best;
    }

    static void Drop<T>(List<T> forms, float narrativeSeconds) where T : class
    {
        if (forms == null)
            return;
        for (int i = forms.Count - 1; i >= 0; i--)
        {
            float time = 0f;
            bool submitted = false;
            if (forms[i] is EmployerTaxForm employer)
            {
                time = employer.submittedSeconds;
                submitted = employer.submitted;
            }
            else if (forms[i] is CompanyTaxForm company)
            {
                time = company.submittedSeconds;
                submitted = company.submitted;
            }
            if (submitted && time > narrativeSeconds)
                forms.RemoveAt(i);
        }
    }
}

public sealed class InternalRevinueService : EconomicReviewPlatform
{
}
