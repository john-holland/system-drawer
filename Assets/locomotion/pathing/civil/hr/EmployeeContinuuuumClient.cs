using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>GET/PUT Continuuuum /api/civil/employees/{id}.</summary>
public static class EmployeeContinuuuumClient
{
    public static string LastJson;
    public static string LastError;

    public static string BaseUrl()
    {
        return ContinuuuumApiConfig.GetApiBaseUrl().TrimEnd('/');
    }

    public static Dictionary<string, object> Get(string employeeId)
    {
        LastError = null;
        LastJson = Request("GET", "/api/civil/employees/" + employeeId, null);
        return ParseEmployee(LastJson);
    }

    public static bool Put(EmployeeAsset asset)
    {
        if (asset == null)
            return false;
        LastError = null;
        string body = "{\"employee\":" + JsonUtility.ToJson(new EmployeeContinuuuumDto
        {
            employeeId = asset.employeeId,
            personaKey = asset.personaKey,
            hiringManagerKey = asset.hiringManagerKey,
            hrOfficeId = asset.hrOfficeId,
            companyId = asset.companyId,
            peckingOrder = asset.peckingOrder,
            scheduleCron = asset.scheduleCron,
            roleId = asset.job != null ? asset.job.roleId : ""
        }) + "}";
        LastJson = Request("PUT", "/api/civil/employees/" + asset.employeeId, body);
        return string.IsNullOrEmpty(LastError);
    }

    public static string DtoJson(EmployeeAsset asset)
    {
        if (asset == null)
            return "{}";
        return JsonUtility.ToJson(new EmployeeContinuuuumDto
        {
            employeeId = asset.employeeId,
            personaKey = asset.personaKey,
            hiringManagerKey = asset.hiringManagerKey,
            hrOfficeId = asset.hrOfficeId,
            companyId = asset.companyId,
            peckingOrder = asset.peckingOrder,
            scheduleCron = asset.scheduleCron,
            roleId = asset.job != null ? asset.job.roleId : ""
        });
    }

    static string Request(string method, string path, string json)
    {
        try
        {
            using var req = new UnityWebRequest(BaseUrl() + path, method);
            req.downloadHandler = new DownloadHandlerBuffer();
            if (!string.IsNullOrEmpty(json) && method != "GET")
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            var op = req.SendWebRequest();
            while (!op.isDone) { }
            if (req.result != UnityWebRequest.Result.Success)
                LastError = req.error;
            return req.downloadHandler != null ? req.downloadHandler.text : "";
        }
        catch (System.Exception e)
        {
            LastError = e.Message;
            return "";
        }
    }

    static Dictionary<string, object> ParseEmployee(string json)
    {
        var dto = new Dictionary<string, object>();
        if (string.IsNullOrEmpty(json))
            return dto;
        dto["raw"] = json;
        return dto;
    }
}

[System.Serializable]
public sealed class EmployeeContinuuuumDto
{
    public string employeeId;
    public string personaKey;
    public string hiringManagerKey;
    public string hrOfficeId;
    public string companyId;
    public int peckingOrder;
    public string scheduleCron;
    public string roleId;
}
