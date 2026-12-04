using System;
using System.Collections.Generic;
using Locomotion.Narrative;

[Serializable]
public class PayrollPostAction : NarrativeActionSpec
{
    public PayrollBook book;
    public List<PayrollEmployee> frozen = new List<PayrollEmployee>();
    public float narrativeSeconds;
    public int periodsPerYear = 26;
    public TaxRetinue retinue;
    public string entryId;

    public override bool SupportsUndo => true;

    public override Locomotion.Narrative.BehaviorTreeStatus Execute(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    public override Locomotion.Narrative.BehaviorTreeStatus ApplyFastForward(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    public override void Undo(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        if (book != null && !string.IsNullOrEmpty(entryId))
            book.Reverse(entryId);
    }

    Locomotion.Narrative.BehaviorTreeStatus Apply()
    {
        if (book == null || !book.Post(frozen, narrativeSeconds, periodsPerYear, retinue, out entryId))
            return Locomotion.Narrative.BehaviorTreeStatus.Failure;
        return Locomotion.Narrative.BehaviorTreeStatus.Success;
    }
}

[Serializable]
public class PayrollRemitAction : NarrativeActionSpec
{
    public PayrollBook book;
    public CentralMonitaryIndex index;
    public string fromParty;
    public string toParty;
    public float narrativeSeconds;

    public override Locomotion.Narrative.BehaviorTreeStatus Execute(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    public override Locomotion.Narrative.BehaviorTreeStatus ApplyFastForward(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    Locomotion.Narrative.BehaviorTreeStatus Apply()
    {
        if (book == null || index == null)
            return Locomotion.Narrative.BehaviorTreeStatus.Failure;
        var accounts = new List<PayrollAccount>
        {
            PayrollAccount.RetirementPayableTraditional,
            PayrollAccount.RetirementPayableRoth,
            PayrollAccount.HsaPayable,
            PayrollAccount.FsaPayable,
            PayrollAccount.TaxWithholdingPayable,
            PayrollAccount.PerkPayable
        };
        index.Remit(book, fromParty, toParty, accounts, narrativeSeconds, MonitaryKind.PayrollRemit);
        return Locomotion.Narrative.BehaviorTreeStatus.Success;
    }
}

[Serializable]
public class PayrollPerkAction : NarrativeActionSpec
{
    public PayrollBook book;
    public PerkInpaint perk;
    public float narrativeSeconds;
    public string entryId;

    public override bool SupportsUndo => true;

    public override Locomotion.Narrative.BehaviorTreeStatus Execute(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    public override Locomotion.Narrative.BehaviorTreeStatus ApplyFastForward(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        return Apply();
    }

    public override void Undo(NarrativeExecutionContext ctx, NarrativeRuntimeState state)
    {
        if (book != null)
            book.Reverse(entryId);
    }

    Locomotion.Narrative.BehaviorTreeStatus Apply()
    {
        if (book == null || !book.PostPerk(perk, narrativeSeconds, out entryId))
            return Locomotion.Narrative.BehaviorTreeStatus.Failure;
        return Locomotion.Narrative.BehaviorTreeStatus.Success;
    }
}
