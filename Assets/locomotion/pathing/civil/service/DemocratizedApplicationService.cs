using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class DemocratizedServiceOffer
{
    public string serviceName = "chore";
    public string activityId = "service_chore";
    public string cardTag = "service";
    public PayMode payMode = PayMode.PerChore;
    public float rate = 40f;
    public List<string> stationIds = new List<string>();
}

/// <summary>Map of service name to paid offer.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Democratized Application Service Catalog")]
public sealed class DemocratizedApplicationServiceCatalog : MonoBehaviour
{
    public List<DemocratizedServiceOffer> offers = new List<DemocratizedServiceOffer>();

    public DemocratizedServiceOffer Find(string serviceName)
    {
        if (offers == null || string.IsNullOrEmpty(serviceName))
            return null;
        for (int i = 0; i < offers.Count; i++)
        {
            DemocratizedServiceOffer offer = offers[i];
            if (offer != null && string.Equals(offer.serviceName, serviceName, StringComparison.OrdinalIgnoreCase))
                return offer;
        }
        return null;
    }

    public void EnsureDefaults()
    {
        if (offers == null)
            offers = new List<DemocratizedServiceOffer>();
        if (offers.Count > 0)
            return;
        offers.Add(new DemocratizedServiceOffer
        {
            serviceName = "drive",
            activityId = "service_drive",
            cardTag = "driver",
            payMode = PayMode.PerHour,
            rate = 22f
        });
        offers.Add(new DemocratizedServiceOffer
        {
            serviceName = "chore",
            activityId = "service_chore",
            cardTag = "chore",
            payMode = PayMode.PerChore,
            rate = 40f
        });
        offers.Add(new DemocratizedServiceOffer
        {
            serviceName = "desk",
            activityId = "service_desk",
            cardTag = "salary",
            payMode = PayMode.Salary,
            rate = 1000f
        });
    }
}

[Serializable]
public sealed class DemocratizedServiceTask
{
    public string taskId;
    public string serviceName;
    public string personaKey;
    public PayMode payMode;
    public float rate;
    public List<GoodSection> cards = new List<GoodSection>();
    public List<GoodSection> conversationSteps = new List<GoodSection>();
}

/// <summary>Assign a paid catalog task, pick staff by pecking and cohort prompt, emit travel/BT cards.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Democratized Application Service Dispatcher")]
public sealed class DemocratizedApplicationServiceDispatcher : MonoBehaviour
{
    public CompanyRegistration company;
    public DemocratizedApplicationServiceCatalog catalog;
    public PayrollBook payroll;
    public ConversationTravelAgent conversation;
    public string staffingPrompt;
    public List<DemocratizedServiceTask> lastTasks = new List<DemocratizedServiceTask>();

    void Awake()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? GetComponentInParent<CompanyRegistration>();
        if (catalog == null)
            catalog = GetComponent<DemocratizedApplicationServiceCatalog>() ?? gameObject.AddComponent<DemocratizedApplicationServiceCatalog>();
        catalog.EnsureDefaults();
        if (payroll == null)
            payroll = GetComponent<PayrollBook>() ?? GetComponentInParent<PayrollBook>();
        if (conversation == null)
            conversation = GetComponent<ConversationTravelAgent>() ?? gameObject.AddComponent<ConversationTravelAgent>();
    }

    public DemocratizedServiceTask Dispatch(string serviceName, Vector3 goalWorld)
    {
        if (catalog == null)
            catalog = GetComponent<DemocratizedApplicationServiceCatalog>();
        catalog?.EnsureDefaults();
        DemocratizedServiceOffer offer = catalog != null ? catalog.Find(serviceName) : null;
        if (offer == null)
            return null;
        string persona = PickStaff();
        var task = new DemocratizedServiceTask
        {
            taskId = Guid.NewGuid().ToString("N"),
            serviceName = offer.serviceName,
            personaKey = persona,
            payMode = offer.payMode,
            rate = offer.rate
        };
        var travel = TravelAgentCard.GeneratePatrol(goalWorld);
        travel.sectionName = offer.activityId;
        travel.description = offer.cardTag;
        task.cards.Add(travel);
        if (conversation != null)
        {
            conversation.steps.Clear();
            conversation.steps.Add(new ConversationTravelStep
            {
                kind = ConversationTravelStepKind.Travel,
                goalWorld = goalWorld
            });
            conversation.steps.Add(new ConversationTravelStep
            {
                kind = ConversationTravelStepKind.Dialogue
            });
            task.conversationSteps.AddRange(conversation.Prebake());
        }
        lastTasks.Add(task);
        return task;
    }

    public bool Complete(DemocratizedServiceTask task, float hours, float chores, float narrativeSeconds)
    {
        if (task == null || payroll == null)
            return false;
        PayrollEmployee person = FindOrAdd(task.personaKey, task.payMode, task.rate);
        if (task.payMode == PayMode.PerHour)
            person.hoursThisPeriod += hours;
        else if (task.payMode == PayMode.PerChore)
            person.choresThisPeriod += chores > 0f ? chores : 1f;
        else
            person.gross = task.rate;
        return payroll.Post(new[] { person }, narrativeSeconds, 26, null, out _);
    }

    string PickStaff()
    {
        if (company == null)
            return "staff";
        if (!string.IsNullOrEmpty(staffingPrompt) || !string.IsNullOrEmpty(company.staffingPrompt))
        {
            string prompt = !string.IsNullOrEmpty(staffingPrompt) ? staffingPrompt : company.staffingPrompt;
            RetinueCohortSelector.FillCompany(company, prompt, 1);
        }
        RetinuePeckingEntry best = null;
        if (company.staff != null)
        {
            for (int i = 0; i < company.staff.Count; i++)
            {
                RetinuePeckingEntry s = company.staff[i];
                if (s == null)
                    continue;
                if (best == null || s.peckingOrder < best.peckingOrder)
                    best = s;
            }
        }
        return best != null ? best.personaKey : "staff";
    }

    PayrollEmployee FindOrAdd(string personaKey, PayMode mode, float rate)
    {
        if (payroll.employees == null)
            payroll.employees = new List<PayrollEmployee>();
        for (int i = 0; i < payroll.employees.Count; i++)
        {
            PayrollEmployee e = payroll.employees[i];
            if (e != null && string.Equals(e.personaKey, personaKey, StringComparison.OrdinalIgnoreCase))
            {
                e.payMode = mode;
                ApplyRate(e, mode, rate);
                return e;
            }
        }
        var created = new PayrollEmployee
        {
            personaKey = personaKey,
            payMode = mode,
            employerHealth = 0f,
            employeeHealth = 0f,
            employerDental = 0f,
            employeeDental = 0f
        };
        ApplyRate(created, mode, rate);
        payroll.employees.Add(created);
        return created;
    }

    static void ApplyRate(PayrollEmployee person, PayMode mode, float rate)
    {
        if (mode == PayMode.PerHour)
            person.hourlyRate = rate;
        else if (mode == PayMode.PerChore)
            person.choreRate = rate;
        else
            person.gross = rate;
    }
}

/// <summary>Optional stations, staff pecking, schedule, and conversation slots that prebake ConversationTravelAgent.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Democratized Application Service Bio Rhythm")]
public sealed class DemocratizedApplicationServiceBioRhythm : MonoBehaviour
{
    public CompanyRegistration company;
    public ScheduleBook schedule;
    public DemocratizedApplicationServiceDispatcher dispatcher;
    public ConversationTravelAgent conversation;
    public List<Transform> stations = new List<Transform>();
    [CronExpr] public string hoursCron = "* 8-18 * * 1-5";
    [Range(0f, 1f)] public float sessionOpen01;

    void Awake()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? GetComponentInParent<CompanyRegistration>();
        if (schedule == null)
            schedule = GetComponent<ScheduleBook>() ?? gameObject.AddComponent<ScheduleBook>();
        if (dispatcher == null)
            dispatcher = GetComponent<DemocratizedApplicationServiceDispatcher>() ?? gameObject.AddComponent<DemocratizedApplicationServiceDispatcher>();
        if (conversation == null)
            conversation = GetComponent<ConversationTravelAgent>() ?? gameObject.AddComponent<ConversationTravelAgent>();
    }

    public void Tick(DateTime utcNow)
    {
        sessionOpen01 = CronDue.IsActiveSchedule(hoursCron, utcNow) ? 0.85f : 0.15f;
        if (sessionOpen01 < 0.4f || dispatcher == null)
            return;
        Vector3 goal = stations.Count > 0 && stations[0] != null ? stations[0].position : transform.position;
        dispatcher.Dispatch("chore", goal);
    }
}
