using System.Collections.Generic;
using UnityEngine;

public enum LawyerTravelStep
{
    Filing = 0,
    Gathering = 1,
    Hearing = 2
}

/// <summary>Lawyer trip: filing, gathering, and hearing.</summary>
[AddComponentMenu("Locomotion/Travel/Lawyer Travel Agent")]
public sealed class LawyerTravelAgent : TravelAgent
{
    public LawOffice office;
    public LawyerCard lawyer;
    public List<LawyerTravelStep> steps = new List<LawyerTravelStep>
    {
        LawyerTravelStep.Filing,
        LawyerTravelStep.Gathering,
        LawyerTravelStep.Hearing
    };
    public LawyerTravelStep current = LawyerTravelStep.Filing;

    public void RunStep(LawyerTravelStep step, float narrativeSeconds)
    {
        current = step;
        if (office == null)
            office = GetComponent<LawOffice>();
        if (step == LawyerTravelStep.Gathering && office != null)
            office.Gather(transform.position, narrativeSeconds);
    }
}
