using System.Text.Json;
using Archery.Core.Api;
using Archery.Core.Auth;
using Archery.Core.Instance;

namespace Archery.Core.History;

public class ArcheryHistoryService
{
    private readonly ArcheryApiClient _apiClient;

    public ArcheryHistoryService(ArcheryApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<List<JsonElement>> GetQueryHistoryAsync(
        string username,
        string password,
        string? instanceName = null,
        string? dbName = null,
        int limit = 50)
    {
        var queryParams = new Dictionary<string, string> { ["limit"] = limit.ToString() };
        if (!string.IsNullOrEmpty(instanceName)) queryParams["instance_name"] = instanceName;
        if (!string.IsNullOrEmpty(dbName)) queryParams["db_name"] = dbName;

        var result = await _apiClient.GetJsonAsync("/api/v1/query/history/", username, password, queryParams);
        return ArcheryApiClient.ExtractList(result);
    }

    public async Task<JsonElement> GetQueryLogAsync(string username, string password, int limit = 50, int offset = 0)
    {
        return await _apiClient.GetJsonAsync(
            "/query/querylog/",
            username,
            password,
            new Dictionary<string, string> { ["limit"] = limit.ToString(), ["offset"] = offset.ToString() });
    }
}
