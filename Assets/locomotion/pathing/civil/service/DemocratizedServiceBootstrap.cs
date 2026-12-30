using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Democratized Service Bootstrap")]
public sealed class DemocratizedServiceBootstrap : MonoBehaviour
{
    public CompanyRegistration company;
    public string staffingPrompt;

    void Awake()
    {
        Ensure();
    }

    public void Ensure()
    {
        if (company == null)
            company = GetComponent<CompanyRegistration>() ?? gameObject.AddComponent<CompanyRegistration>();
        company.companyTypeId = "democratized_service";
        if (!string.IsNullOrEmpty(staffingPrompt))
            company.staffingPrompt = staffingPrompt;
        if (GetComponent<DemocratizedApplicationServiceCatalog>() == null)
            gameObject.AddComponent<DemocratizedApplicationServiceCatalog>();
        if (GetComponent<DemocratizedApplicationServiceDispatcher>() == null)
            gameObject.AddComponent<DemocratizedApplicationServiceDispatcher>();
        if (GetComponent<DemocratizedApplicationServiceBioRhythm>() == null)
            gameObject.AddComponent<DemocratizedApplicationServiceBioRhythm>();
        if (GetComponent<PayrollBook>() == null)
            gameObject.AddComponent<PayrollBook>();
        if (GetComponent<ScheduleBook>() == null)
            gameObject.AddComponent<ScheduleBook>();
        if (GetComponent<HrTelecomBridgeRegistrar>() == null)
            gameObject.AddComponent<HrTelecomBridgeRegistrar>();
        GetComponent<DemocratizedApplicationServiceCatalog>().EnsureDefaults();
        if (!string.IsNullOrEmpty(company.staffingPrompt))
            company.FillStaffFromCohort();
    }
}
