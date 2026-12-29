using UnityEngine;

/// <summary>HR office companion: parent-company link, executive pecking, optional subcontracted food stations.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Human Resources Office Company")]
public sealed class HumanResourcesOfficeCompany : MonoBehaviour
{
    public CompanyRegistration company;
    public CompanyRegistration parentCompany;
    public string parentCompanyId;
    public bool subcontractFoodFromParent = true;

    void Awake()
    {
        Ensure();
    }

    public CompanyRegistration Ensure()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? gameObject.AddComponent<CompanyRegistration>();
        if (string.IsNullOrEmpty(company.companyId))
            company.companyId = "hr_office";
        if (string.IsNullOrEmpty(company.displayName))
            company.displayName = "Human Resources";
        company.companyTypeId = "hr_office";
        company.useExecutiveRoles = true;
        if (parentCompany != null)
            parentCompanyId = parentCompany.companyId;
        if (string.IsNullOrEmpty(company.parentCompanyId) && !string.IsNullOrEmpty(parentCompanyId))
            company.parentCompanyId = parentCompanyId;
        CompanyExecutiveRoles.Ensure(company);
        if (company.FindStaff("interviewer") == null)
            company.TryHire("interviewer", "interviewer", 12);
        return company;
    }
}
