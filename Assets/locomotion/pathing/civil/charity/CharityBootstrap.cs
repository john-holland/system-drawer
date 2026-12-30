using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Charity Bootstrap")]
public sealed class CharityBootstrap : MonoBehaviour
{
    public CivilInstitutionStub stub;
    public string staffingPrompt = "staff from local students";

    void Awake()
    {
        if (stub == null)
            stub = GetComponent<CivilInstitutionStub>();
        Ensure();
    }

    public void Ensure()
    {
        if (stub == null)
            stub = GetComponent<CivilInstitutionStub>();
        if (stub != null)
        {
            stub.kind = CivilSystemKind.Charity;
            if (string.IsNullOrEmpty(stub.buildingTypeId))
                stub.buildingTypeId = "charity";
        }
        if (GetComponent<CharityCompany>() == null)
            gameObject.AddComponent<CharityCompany>();
        if (GetComponent<CharityBuildingRagdoll>() == null)
            gameObject.AddComponent<CharityBuildingRagdoll>();
        if (GetComponent<CharityBioRhythm>() == null)
            gameObject.AddComponent<CharityBioRhythm>();
        if (GetComponent<CharityTravelAgent>() == null)
            gameObject.AddComponent<CharityTravelAgent>();
        if (GetComponent<PayrollBook>() == null)
            gameObject.AddComponent<PayrollBook>();
        if (GetComponent<CivilVenueAmenities>() == null)
            gameObject.AddComponent<CivilVenueAmenities>();
        if (GetComponent<HrTelecomBridgeRegistrar>() == null)
            gameObject.AddComponent<HrTelecomBridgeRegistrar>();
        var company = GetComponent<CharityCompany>();
        company.staffingPrompt = staffingPrompt;
        company.Ensure();
        if (!string.IsNullOrEmpty(staffingPrompt))
        {
            company.company.staffingPrompt = staffingPrompt;
            company.company.FillStaffFromCohort();
        }
        if (stub != null)
            stub.buildingRagdoll = GetComponent<CharityBuildingRagdoll>();
        if (GetComponent<BuildingRequirementSpec>() == null)
        {
            var spec = BuildingRequirementSpec.CreateDefault("charity", CivilSystemKind.Charity);
            spec.name = "charity_requirements";
        }
    }
}
