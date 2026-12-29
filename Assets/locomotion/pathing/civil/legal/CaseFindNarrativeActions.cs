using System;
using Locomotion.Narrative;

[Serializable]
public class ClueFindNarrativeEvent : NarrativeActionSpec
{
    public CaseFile caseFile;
    public string clue;
    public FormDocument form;
    public string formField;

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
        if (caseFile == null || string.IsNullOrEmpty(clue))
            return Locomotion.Narrative.BehaviorTreeStatus.Failure;
        caseFile.AddClue(clue);
        if (form != null)
        {
            form.markdown = (form.markdown ?? "") + "\n" + (formField ?? "clue") + ": " + clue;
            form.RecordHistory(0f);
        }
        return Locomotion.Narrative.BehaviorTreeStatus.Success;
    }
}

[Serializable]
public class EvidenceFindNarrativeEvent : NarrativeActionSpec
{
    public CaseFile caseFile;
    public string evidence;
    public FormDocument form;
    public string formField;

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
        if (caseFile == null || string.IsNullOrEmpty(evidence))
            return Locomotion.Narrative.BehaviorTreeStatus.Failure;
        caseFile.AddEvidence(evidence);
        if (form != null)
        {
            form.markdown = (form.markdown ?? "") + "\n" + (formField ?? "evidence") + ": " + evidence;
            form.RecordHistory(0f);
        }
        return Locomotion.Narrative.BehaviorTreeStatus.Success;
    }
}
