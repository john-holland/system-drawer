using System;
using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEngine;

public enum TaxCycleStage
{
    AssessDebt = 0,
    FileEmployeeForm = 1,
    Withhold = 2,
    FileEmployerForm = 3,
    FileCompanyForm = 4,
    Remit = 5,
    Audit = 6,
    Settle = 7,
    Delinquency = 8,
    Lien = 9
}

public enum DebtDisposition
{
    Good = 0,
    Bad = 1
}

public enum TaxScore
{
    Remuneration = 0,
    Lien = 1
}

[Serializable]
public sealed class TaxRemunerationStep
{
    public string fromGoal = "debt";
    public string toGoal = "settled";
    public DebtDisposition disposition = DebtDisposition.Good;
    public float amount = 0.2f;
    public TaxCycleStage stage = TaxCycleStage.AssessDebt;
    public float[] desired01 = { 0.4f, 0.3f, 0.2f, 0.8f };
    public float redLimit = 0.75f;
}

public sealed class CreditBeurau
{
    public string personaKey = "person";
    public string goalId = "debt";
    public float balance = 0.8f;
    public float compliance01 = 0.5f;
    public float withholding01;
    public float bracket01;

    public bool Apply(TaxRemunerationStep step, bool floorAtZero)
    {
        if (step == null || goalId != step.fromGoal)
            return false;
        if (step.disposition == DebtDisposition.Good)
        {
            balance -= step.amount;
            if (floorAtZero && balance < 0f)
                balance = 0f;
            compliance01 = Mathf.Clamp01(compliance01 + step.amount);
        }
        else
        {
            balance += step.amount;
            compliance01 = Mathf.Clamp01(compliance01 - step.amount);
        }
        goalId = step.toGoal;
        return true;
    }
}

public static class TaxPowerDiamond
{
    public static readonly string[] Axes = { "Withholding", "Bracket", "Debt", "Compliance" };

    public static float[] Green(TaxRemunerationStep step)
    {
        if (step != null && step.desired01 != null && step.desired01.Length >= 4)
            return step.desired01;
        return new[] { 0.5f, 0.5f, 0.5f, 0.5f };
    }

    public static float[] White(CreditBeurau bureau)
    {
        if (bureau == null)
            return new[] { 0.5f, 0.5f, 0.5f, 0.5f };
        return new[]
        {
            Mathf.Clamp01(bureau.withholding01),
            Mathf.Clamp01(bureau.bracket01),
            Mathf.Clamp01(bureau.balance),
            Mathf.Clamp01(bureau.compliance01)
        };
    }
}

[AddComponentMenu("Locomotion/Civil/Tax Remuneration Travel Agent")]
public sealed class TaxRemunerationTravelAgent : TravelAgent
{
    public List<TaxRemunerationStep> steps = new List<TaxRemunerationStep>();
    public int selectedStepIndex;
    public CreditBeurau bureau = new CreditBeurau();
    public PayrollBook book;
    public EconomicReviewPlatform platform;
    public CentralMonitaryIndex index;
    public List<AuditItem> lastAudit = new List<AuditItem>();

    public TaxRemunerationStep Selected =>
        steps != null && selectedStepIndex >= 0 && selectedStepIndex < steps.Count ? steps[selectedStepIndex] : null;

    public bool ApplySelected()
    {
        TaxRemunerationStep step = Selected;
        if (step == null || bureau == null)
            return false;
        bool floor = book == null || book.safeguards == null || book.safeguards.On(book.safeguards.floorDebtAtZero);
        bool applied = bureau.Apply(step, floor);
        if (applied && step.desired01 != null && step.desired01.Length >= 2)
        {
            bureau.withholding01 = step.desired01[0];
            bureau.bracket01 = step.desired01[1];
        }
        return applied;
    }

    public TaxScore ScoreStep()
    {
        TaxRemunerationStep step = Selected;
        float limit = step != null ? step.redLimit : 0.75f;
        bool lien = book == null || book.safeguards == null || book.safeguards.On(book.safeguards.lienAtRedLimit);
        if (lien && bureau != null && bureau.balance > limit)
            return TaxScore.Lien;
        return TaxScore.Remuneration;
    }

    public int PrebakeCalendar(NarrativeCalendarAsset calendar)
    {
        if (calendar == null)
            return 0;
        if (calendar.events == null)
            calendar.events = new List<NarrativeCalendarEvent>();
        if (steps == null)
            return 0;
        for (int i = 0; i < steps.Count; i++)
        {
            TaxRemunerationStep step = steps[i];
            calendar.events.Add(new NarrativeCalendarEvent
            {
                id = "tax_step_" + i,
                title = step != null ? step.stage.ToString() : "tax"
            });
        }
        return steps.Count;
    }
}
