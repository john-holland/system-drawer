using UnityEngine;

/// <summary>Law office company: government parent when needed, lawyer/paralegal/clerk pecking, optional child companies.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Lawyer Office Company")]
public sealed class LawyerOfficeCompany : MonoBehaviour
{
    public CompanyRegistration company;
    public bool governmentAssigned;
    public string governmentCompanyId = "government";

    void Awake()
    {
        Ensure();
    }

    public CompanyRegistration Ensure()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? gameObject.AddComponent<CompanyRegistration>();
        if (string.IsNullOrEmpty(company.companyId))
            company.companyId = "law_office";
        if (string.IsNullOrEmpty(company.displayName))
            company.displayName = "Law Office";
        if (governmentAssigned && string.IsNullOrEmpty(company.parentCompanyId))
            company.parentCompanyId = governmentCompanyId;
        if (company.fundingSources.Count == 0)
        {
            company.fundingSources.Add(new CompanyFundingSource
            {
                sourceId = governmentAssigned ? "gov_local" : "private",
                label = governmentAssigned ? "Municipal" : "Private",
                share01 = 1f
            });
        }
        EnsureStaff("lawyer", 8);
        EnsureStaff("paralegal", 16);
        EnsureStaff("clerk", 18);
        return company;
    }

    void EnsureStaff(string role, int pecking)
    {
        if (company.FindStaff(role) != null)
            return;
        company.TryHire(role, role, pecking);
    }
}
