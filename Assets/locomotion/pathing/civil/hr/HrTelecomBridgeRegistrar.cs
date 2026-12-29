using Continuuuum.Telecom;
using UnityEngine;

/// <summary>Registers HR employee and service roster webtop handlers.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/HR Telecom Bridge Registrar")]
public sealed class HrTelecomBridgeRegistrar : MonoBehaviour
{
    void OnEnable()
    {
        TelecomUnityBridge.HrEmployeeHandler = HandleEmployee;
        TelecomUnityBridge.ServiceRosterHandler = HandleRoster;
    }

    void OnDisable()
    {
        if (TelecomUnityBridge.HrEmployeeHandler == HandleEmployee)
            TelecomUnityBridge.HrEmployeeHandler = null;
        if (TelecomUnityBridge.ServiceRosterHandler == HandleRoster)
            TelecomUnityBridge.ServiceRosterHandler = null;
    }

    static string HandleEmployee(string payload)
    {
        var assets = Resources.FindObjectsOfTypeAll<EmployeeAsset>();
        if (assets == null || assets.Length == 0)
            return "{\"employees\":[]}";
        var json = "{\"employees\":[";
        for (int i = 0; i < assets.Length; i++)
        {
            if (i > 0) json += ",";
            json += EmployeeContinuuuumClient.DtoJson(assets[i]);
        }
        return json + "]}";
    }

    static string HandleRoster(string payload)
    {
        var companies = Object.FindObjectsByType<CompanyRegistration>(FindObjectsSortMode.None);
        var json = "{\"roster\":[";
        bool first = true;
        for (int i = 0; i < companies.Length; i++)
        {
            CompanyRegistration c = companies[i];
            if (c == null || c.staff == null)
                continue;
            for (int s = 0; s < c.staff.Count; s++)
            {
                RetinuePeckingEntry e = c.staff[s];
                if (e == null)
                    continue;
                if (!first) json += ",";
                first = false;
                json += "{\"companyId\":\"" + (c.companyId ?? "") + "\",\"personaKey\":\"" + (e.personaKey ?? "") + "\",\"role\":\"" + (e.role ?? "") + "\"}";
            }
        }
        return json + "]}";
    }
}
