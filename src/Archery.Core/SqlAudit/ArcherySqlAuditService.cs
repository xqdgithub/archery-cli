using System.Text.Json;
using Archery.Core.Api;

namespace Archery.Core.SqlAudit;

public class ArcherySqlAuditService
{
    private readonly ArcheryApiClient _apiClient;

    public ArcherySqlAuditService(ArcheryApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<JsonElement> CheckAsync(
        string sqlContent,
        string instanceName,
        string dbName,
        string username,
        string password)
    {
        return await _apiClient.PostJsonAsync(
            "/api/v1/sql/check/",
            new { sql_content = sqlContent, instance_name = instanceName, db_name = dbName },
            username,
            password);
    }

    public async Task<JsonElement> ReviewAsync(
        string sqlContent,
        string instanceName,
        string dbName,
        string username,
        string password,
        string? workflowName = null)
    {
        var data = new Dictionary<string, object?>
        {
            ["sql_content"] = sqlContent,
            ["instance_name"] = instanceName,
            ["db_name"] = dbName
        };
        if (!string.IsNullOrEmpty(workflowName)) data["workflow_name"] = workflowName;
        return await _apiClient.PostJsonAsync("/api/v1/sql/review/", data, username, password);
    }
}
