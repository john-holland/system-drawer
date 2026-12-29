using System.Collections.Generic;
using UnityEngine;

/// <summary>Hired employee record: manager, HR ref, coverage, role, company, pecking, schedule, conversation history.</summary>
[CreateAssetMenu(fileName = "EmployeeAsset", menuName = "Locomotion/Civil/Employee Asset")]
public sealed class EmployeeAsset : ScriptableObject
{
    public string employeeId = "employee";
    public string personaKey = "employee";
    public string hiringManagerKey;
    public string hrOfficeId;
    public HealthCareCoverageApproval healthCoverage;
    public HealthCareCoverageApproval dentalCoverage;
    public CareerRoleSpec job;
    public string companyId;
    public int peckingOrder = 20;
    public string scheduleCron = "* 9-17 * * 1-5";
    public List<string> conversationHistory = new List<string>();

    public Dictionary<string, object> ToDto()
    {
        return new Dictionary<string, object>
        {
            ["employeeId"] = employeeId ?? "",
            ["personaKey"] = personaKey ?? "",
            ["hiringManagerKey"] = hiringManagerKey ?? "",
            ["hrOfficeId"] = hrOfficeId ?? "",
            ["healthApprovalId"] = healthCoverage != null ? healthCoverage.approvalId : "",
            ["dentalApprovalId"] = dentalCoverage != null ? dentalCoverage.approvalId : "",
            ["roleId"] = job != null ? job.roleId : "",
            ["companyId"] = companyId ?? "",
            ["peckingOrder"] = peckingOrder,
            ["scheduleCron"] = scheduleCron ?? "",
            ["conversationHistory"] = conversationHistory ?? new List<string>()
        };
    }
}
