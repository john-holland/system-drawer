using System.Threading;
using System.Threading.Tasks;

/// <summary>Editor GET/PUT for Continuuuum employee records.</summary>
public static class EmployeeContinuuuumEditorClient
{
    public static string LastJson;
    public static string LastError;

    public static async Task<string> GetAsync(string employeeId, CancellationToken ct = default)
    {
        var result = await ContinuuuumEditorApiClient.RequestAsync("GET", "/api/civil/employees/" + employeeId, null, ct);
        LastJson = result.json;
        LastError = result.success ? null : result.error;
        return LastJson;
    }

    public static async Task<bool> PutAsync(EmployeeAsset asset, CancellationToken ct = default)
    {
        if (asset == null)
            return false;
        string body = "{\"employee\":" + EmployeeContinuuuumClient.DtoJson(asset) + "}";
        var result = await ContinuuuumEditorApiClient.RequestAsync("PUT", "/api/civil/employees/" + asset.employeeId, body, ct);
        LastJson = result.json;
        LastError = result.success ? null : result.error;
        return result.success;
    }
}
