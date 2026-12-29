using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Law Office Bootstrap")]
public sealed class LawOfficeBootstrap : MonoBehaviour
{
    public CivilInstitutionStub stub;

    void Awake()
    {
        if (stub == null) stub = GetComponent<CivilInstitutionStub>();
        Ensure();
    }

    public void Ensure()
    {
        if (stub == null) stub = GetComponent<CivilInstitutionStub>();
        if (stub != null)
            stub.kind = CivilSystemKind.LawOffice;
        if (GetComponent<LawyerOfficeCompany>() == null)
            gameObject.AddComponent<LawyerOfficeCompany>();
        if (GetComponent<LawyersOfficeBuildingRagdoll>() == null)
            gameObject.AddComponent<LawyersOfficeBuildingRagdoll>();
        if (GetComponent<LawOffice>() == null)
            gameObject.AddComponent<LawOffice>();
        if (GetComponent<LawyerBioRhythm>() == null)
            gameObject.AddComponent<LawyerBioRhythm>();
        if (GetComponent<OshaWorkplaceWarden>() == null)
            gameObject.AddComponent<OshaWorkplaceWarden>();
        if (GetComponent<CivilVenueAmenities>() == null)
            gameObject.AddComponent<CivilVenueAmenities>();
        if (GetComponent<PersonaShiftManager>() == null)
            gameObject.AddComponent<PersonaShiftManager>();
        var company = GetComponent<LawyerOfficeCompany>();
        company.Ensure();
        if (company.company != null && !string.IsNullOrEmpty(company.company.staffingPrompt))
            company.company.FillStaffFromCohort();
        var shifts = GetComponent<PersonaShiftManager>();
        shifts.company = company.company;
        if (stub != null)
            stub.buildingRagdoll = GetComponent<LawyersOfficeBuildingRagdoll>();
        if (GetComponent<BuildingRequirementSpec>() == null)
        {
            var spec = BuildingRequirementSpec.CreateDefault("law_office", CivilSystemKind.LawOffice);
            spec.name = "law_office_requirements";
        }
    }
}
