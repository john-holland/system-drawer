using System.Collections.Generic;
using UnityEngine;

public enum HiringTravelStepKind
{
    OpenReq = 0,
    CohortSearch = 1,
    Interview = 2,
    Offer = 3,
    Hire = 4
}

[System.Serializable]
public sealed class HiringTravelStep
{
    public HiringTravelStepKind kind = HiringTravelStepKind.Interview;
    public string personaKey;
    public Vector3 goalWorld;
}

/// <summary>Open req, cohort search, interview conversation, offer, CareerWarden.Hire + payroll row.</summary>
[AddComponentMenu("Locomotion/Travel/Hiring Travel Agent")]
public sealed class HiringTravelAgent : TravelAgent
{
    public HumanResourcesOfficeCompany office;
    public CareerWarden warden;
    public ConversationTravelAgent conversation;
    public PayrollBook payroll;
    public StatisticalRetinueDao dao;
    public string staffingPrompt = "candidates desiring income";
    public CareerRoleSpec openRole;
    public CivilianPaperDoll candidate;
    public EmployeeAsset lastEmployee;
    public List<HiringTravelStep> steps = new List<HiringTravelStep>();
    public List<GoodSection> prebakedSteps = new List<GoodSection>();
    public List<RetinueCohortCandidate> lastCohort = new List<RetinueCohortCandidate>();

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        if (steps.Count == 0)
            BuildDefaultSteps();
        for (int i = 0; i < steps.Count; i++)
        {
            HiringTravelStep step = steps[i];
            if (step == null)
                continue;
            if (step.kind == HiringTravelStepKind.Interview)
            {
                if (conversation == null)
                    conversation = GetComponent<ConversationTravelAgent>() ?? gameObject.AddComponent<ConversationTravelAgent>();
                conversation.steps.Clear();
                conversation.steps.Add(new ConversationTravelStep
                {
                    kind = ConversationTravelStepKind.Dialogue,
                    goalWorld = step.goalWorld
                });
                prebakedSteps.AddRange(conversation.Prebake());
            }
            else
            {
                var card = TravelAgentCard.GeneratePatrol(step.goalWorld);
                card.sectionName = "hiring_" + step.kind.ToString().ToLowerInvariant();
                prebakedSteps.Add(card);
            }
        }
        return prebakedSteps;
    }

    public List<RetinueCohortCandidate> SearchCohort()
    {
        var query = new RetinueCohortQuery
        {
            prompt = staffingPrompt,
            origin = transform.position,
            searchRadius = 120f,
            includeOutOfRange = false,
            seed = 7
        };
        lastCohort = RetinueCohortSelector.Select(query, 4);
        return lastCohort;
    }

    public EmployeeAsset HireCandidate(CivilianPaperDoll doll, CareerRoleSpec role, CompanyRegistration employer)
    {
        if (doll == null)
            return null;
        if (role == null)
            role = openRole;
        if (employer == null && office != null)
            employer = office.parentCompany != null ? office.parentCompany : office.company;
        if (warden == null)
            warden = GetComponent<CareerWarden>() ?? GetComponentInParent<CareerWarden>() ?? gameObject.AddComponent<CareerWarden>();
        if (role == null)
        {
            role = ScriptableObject.CreateInstance<CareerRoleSpec>();
            role.roleId = "hire";
            role.peckingOrder = 20;
        }
        if (!warden.Hire(doll, role, employer))
            employer?.TryHire(doll.personaKey, role.roleId, role.peckingOrder);
        var asset = ScriptableObject.CreateInstance<EmployeeAsset>();
        asset.employeeId = doll.personaKey;
        asset.personaKey = doll.personaKey;
        asset.hiringManagerKey = "hiring_manager";
        asset.hrOfficeId = office != null && office.company != null ? office.company.companyId : "hr_office";
        asset.job = role;
        asset.companyId = employer != null ? employer.companyId : "";
        asset.peckingOrder = role.peckingOrder;
        lastEmployee = asset;
        Persist(asset);
        EnsurePayroll(asset);
        return asset;
    }

    void Persist(EmployeeAsset asset)
    {
        if (dao == null)
            dao = StatisticalRetinueDao.Resolve(this);
        if (dao == null || asset == null)
            return;
        dao.EnsureModel("hr.employee", StatSeed.ForCity(dao.cityId));
        dao.EnsureModel("company.roles", StatSeed.ForCity(dao.cityId));
        dao.PutIndividual("hr.employee", SpecificityKey.Persona(asset.personaKey), new StatOverride
        {
            channelOrFeature = asset.companyId,
            role = asset.job != null ? asset.job.roleId : "",
            peckingOrder = asset.peckingOrder,
            notes = asset.employeeId
        });
        dao.PutIndividual("company.roles", SpecificityKey.Role(asset.job != null ? asset.job.roleId : "hire"), new StatOverride
        {
            role = asset.job != null ? asset.job.roleId : "hire",
            peckingOrder = asset.peckingOrder,
            notes = asset.companyId
        });
    }

    void EnsurePayroll(EmployeeAsset asset)
    {
        if (payroll == null)
            payroll = GetComponent<PayrollBook>() ?? GetComponentInParent<PayrollBook>();
        if (payroll == null || asset == null)
            return;
        if (payroll.employees == null)
            payroll.employees = new List<PayrollEmployee>();
        for (int i = 0; i < payroll.employees.Count; i++)
        {
            if (payroll.employees[i] != null && payroll.employees[i].personaKey == asset.personaKey)
                return;
        }
        payroll.employees.Add(new PayrollEmployee
        {
            personaKey = asset.personaKey,
            payMode = PayMode.Salary,
            gross = 1000f
        });
    }

    void BuildDefaultSteps()
    {
        steps.Add(new HiringTravelStep { kind = HiringTravelStepKind.OpenReq, goalWorld = transform.position });
        steps.Add(new HiringTravelStep { kind = HiringTravelStepKind.CohortSearch, goalWorld = transform.position });
        steps.Add(new HiringTravelStep { kind = HiringTravelStepKind.Interview, goalWorld = transform.position });
        steps.Add(new HiringTravelStep { kind = HiringTravelStepKind.Offer, goalWorld = transform.position });
        steps.Add(new HiringTravelStep { kind = HiringTravelStepKind.Hire, goalWorld = transform.position });
    }
}
