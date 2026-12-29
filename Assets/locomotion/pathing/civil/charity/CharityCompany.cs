using System.Collections.Generic;
using UnityEngine;

/// <summary>Nonprofit companion: funding, money goals, cohort staffing prompt, client list.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Charity Company")]
public sealed class CharityCompany : MonoBehaviour
{
    public CompanyRegistration company;
    public PayrollBook payroll;
    public float moneyGoal = 25000f;
    public string staffingPrompt = "staff from local students";
    public string personaPrompt = "level headed volunteers";
    public List<CharityClientCard> clients = new List<CharityClientCard>();
    public float donationsReceived;

    void Awake()
    {
        Ensure();
    }

    public CompanyRegistration Ensure()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? gameObject.AddComponent<CompanyRegistration>();
        if (string.IsNullOrEmpty(company.companyId))
            company.companyId = "charity";
        if (string.IsNullOrEmpty(company.displayName))
            company.displayName = "Charity";
        company.companyTypeId = "charity";
        if (string.IsNullOrEmpty(company.staffingPrompt))
            company.staffingPrompt = staffingPrompt;
        if (company.fundingSources.Count == 0)
        {
            company.fundingSources.Add(new CompanyFundingSource
            {
                sourceId = "donations",
                label = "Donations",
                share01 = 1f
            });
        }
        if (payroll == null)
            payroll = GetComponent<PayrollBook>() ?? gameObject.AddComponent<PayrollBook>();
        payroll.companyId = company.companyId;
        if (!string.IsNullOrEmpty(company.staffingPrompt) && (company.staff == null || company.staff.Count == 0))
            company.FillStaffFromCohort();
        return company;
    }

    public bool ReceiveDonation(float amount, float narrativeSeconds)
    {
        Ensure();
        if (payroll == null || !payroll.PostDonation(amount, true, narrativeSeconds, out _))
            return false;
        donationsReceived += amount;
        return true;
    }

    public bool ReceiveCharitableAsset(float amount, float narrativeSeconds)
    {
        Ensure();
        return payroll != null && payroll.PostCharitableAsset(amount, true, narrativeSeconds, out _);
    }
}
