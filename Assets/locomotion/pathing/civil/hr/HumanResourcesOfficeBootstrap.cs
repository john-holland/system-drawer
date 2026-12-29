using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Human Resources Office Bootstrap")]
public sealed class HumanResourcesOfficeBootstrap : MonoBehaviour
{
    public CivilInstitutionStub stub;
    public CompanyRegistration parentCompany;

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
            stub.kind = CivilSystemKind.HumanResourcesOffice;
            if (string.IsNullOrEmpty(stub.buildingTypeId))
                stub.buildingTypeId = "hr_office";
        }
        if (GetComponent<HumanResourcesOfficeCompany>() == null)
            gameObject.AddComponent<HumanResourcesOfficeCompany>();
        if (GetComponent<HumanResourcesOfficeBuildingRagdoll>() == null)
            gameObject.AddComponent<HumanResourcesOfficeBuildingRagdoll>();
        if (GetComponent<HiringTravelAgent>() == null)
            gameObject.AddComponent<HiringTravelAgent>();
        if (GetComponent<PayrollBook>() == null)
            gameObject.AddComponent<PayrollBook>();
        if (GetComponent<CivilVenueAmenities>() == null)
            gameObject.AddComponent<CivilVenueAmenities>();
        if (GetComponent<HrTelecomBridgeRegistrar>() == null)
            gameObject.AddComponent<HrTelecomBridgeRegistrar>();
        var office = GetComponent<HumanResourcesOfficeCompany>();
        office.parentCompany = parentCompany;
        office.Ensure();
        if (!string.IsNullOrEmpty(office.company.staffingPrompt))
            office.company.FillStaffFromCohort();
        var hiring = GetComponent<HiringTravelAgent>();
        hiring.office = office;
        hiring.payroll = GetComponent<PayrollBook>();
        if (stub != null)
            stub.buildingRagdoll = GetComponent<HumanResourcesOfficeBuildingRagdoll>();
        if (GetComponent<BuildingRequirementSpec>() == null)
        {
            var spec = BuildingRequirementSpec.CreateDefault("hr_office", CivilSystemKind.HumanResourcesOffice);
            spec.name = "hr_office_requirements";
        }
    }
}
