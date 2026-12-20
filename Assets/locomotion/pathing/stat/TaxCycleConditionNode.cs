using UnityEngine;

public class TaxCycleConditionNode : BehaviorTreeNode
{
    public TaxCycleStage stage;
    public TaxRemunerationTravelAgent agent;

    void Awake()
    {
        nodeType = NodeType.Condition;
    }

    public override BehaviorTreeStatus Execute(BehaviorTree tree)
    {
        if (agent == null)
            agent = GetComponentInParent<TaxRemunerationTravelAgent>();
        TaxRemunerationStep step = agent != null ? agent.Selected : null;
        if (step == null || step.stage != stage)
            return BehaviorTreeStatus.Failure;
        if (!StageHolds(step))
            return BehaviorTreeStatus.Failure;
        return BehaviorTreeStatus.Success;
    }

    bool StageHolds(TaxRemunerationStep step)
    {
        switch (stage)
        {
            case TaxCycleStage.FileEmployeeForm:
                return agent.bureau != null;
            case TaxCycleStage.FileEmployerForm:
            case TaxCycleStage.FileCompanyForm:
                return agent.platform == null || agent.platform.employerForms == null || agent.platform.employerForms.Count == 0;
            case TaxCycleStage.Withhold:
            case TaxCycleStage.Remit:
                return agent.index == null || agent.index.obligations == null || agent.index.obligations.Count > 0 || agent.book != null;
            case TaxCycleStage.Settle:
                return agent.bureau != null && agent.bureau.balance <= 0.001f;
            case TaxCycleStage.Delinquency:
            case TaxCycleStage.Lien:
                return agent.bureau != null && agent.bureau.balance > step.redLimit;
            case TaxCycleStage.Audit:
                return AuditHits();
            default:
                return true;
        }
    }

    bool AuditHits()
    {
        if (agent.platform == null)
            return false;
        agent.lastAudit = agent.platform.Audit(agent.lastAudit);
        return agent.lastAudit != null && agent.lastAudit.Count > 0;
    }
}
