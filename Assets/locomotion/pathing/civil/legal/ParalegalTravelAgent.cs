using System.Collections.Generic;
using UnityEngine;

public enum ParalegalTravelStep
{
    CallContact = 0,
    FillForm = 1,
    PullBook = 2,
    ProvideItems = 3
}

/// <summary>Paralegal trip: call, fill forms, pull books, provide items, and bind a BT.</summary>
[AddComponentMenu("Locomotion/Travel/Paralegal Travel Agent")]
public sealed class ParalegalTravelAgent : TravelAgent
{
    public ParalegalCard paralegal;
    public LawOffice office;
    public List<ParalegalTravelStep> steps = new List<ParalegalTravelStep>
    {
        ParalegalTravelStep.CallContact,
        ParalegalTravelStep.FillForm,
        ParalegalTravelStep.PullBook,
        ParalegalTravelStep.ProvideItems
    };
    public List<GoodSection> prebakedSteps = new List<GoodSection>();
    public BehaviorTree boundTree;

    public List<GoodSection> Prebake()
    {
        prebakedSteps.Clear();
        if (paralegal == null)
            paralegal = ParalegalCard.Generate("paralegal");
        for (int i = 0; i < steps.Count; i++)
        {
            var card = ParalegalCard.Generate(paralegal.personaKey, paralegal.assignedLawyerKey);
            card.contacts = paralegal.contacts;
            card.formsToFill = paralegal.formsToFill;
            card.bookReferences = paralegal.bookReferences;
            card.scheduleCron = paralegal.scheduleCron;
            card.sectionName = "paralegal_" + steps[i].ToString().ToLowerInvariant();
            card.description = steps[i].ToString();
            prebakedSteps.Add(card);
        }
        ConfigureBehaviorTree();
        return prebakedSteps;
    }

    public void ConfigureBehaviorTree()
    {
        if (boundTree == null)
            boundTree = GetComponent<BehaviorTree>() ?? GetComponentInChildren<BehaviorTree>();
    }

    public void RunStep(ParalegalTravelStep step, float narrativeSeconds)
    {
        if (office == null)
            office = GetComponent<LawOffice>();
        if (step == ParalegalTravelStep.PullBook && office != null)
            office.Gather(transform.position, narrativeSeconds);
    }
}
