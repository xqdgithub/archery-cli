using System.Text.Json;
using Archery.Core.Api;
using Archery.Core.Auth;
using Archery.Core.Models;
using Archery.Core.Query;

namespace Archery.Core.Instance;

public class ArcheryInstanceService
{
    private readonly ArcheryApiClient _apiClient;
    private readonly ArcheryAuthService _authService;

    public ArcheryInstanceService(ArcheryApiClient apiClient, ArcheryAuthService authService)
    {
        _apiClient = apiClient;
        _authService = authService;
    }

    public async Task<List<InstanceCatalogEntry>> GetInstancesAsync(string username, string password, string? dbType = null)
    {
        try
        {
            var queryParams = dbType is not null ? new Dictionary<string, string> { ["db_type"] = dbType } : null;
            var result = await _apiClient.GetJsonAsync("/api/v1/instance/", username, password, queryParams);
            var items = ArcheryApiClient.ExtractList(result);
            if (items.Count > 0)
                return items.Select(ParseInstanceEntry).Where(e => !string.IsNullOrEmpty(e.InstanceName)).ToList();
        }
        catch (HttpRequestException) { }

        return await GetInstancesFromQueryLogAsync(username, password);
    }

    public async Task<List<string>> GetDatabasesAsync(string instanceName, string username, string password)
    {
        try
        {
            var result = await _apiClient.GetJsonAsync(
                "/api/v1/instance/databases/",
                username,
                password,
                new Dictionary<string, string> { ["instance_name"] = instanceName });
            var dbs = ArcheryApiClient.ExtractStringList(result);
            if (dbs.Count > 0) return dbs;
        }
        catch (HttpRequestException) { }

        var fromLog = await GetInstancesFromQueryLogAsync(username, password);
        var match = fromLog.FirstOrDefault(i =>
            i.InstanceName.Equals(instanceName, StringComparison.OrdinalIgnoreCase));
        return match?.Databases ?? [];
    }

    public async Task<List<string>> GetTablesAsync(
        string instanceName,
        string dbName,
        string username,
        string password,
        string resourceType = "table",
        string? schemaName = null)
    {
        var queryParams = new Dictionary<string, string>
        {
            ["instance_name"] = instanceName,
            ["db_name"] = dbName,
            ["resource_type"] = resourceType
        };
        if (!string.IsNullOrEmpty(schemaName))
            queryParams["schema_name"] = schemaName;

        var result = await _apiClient.GetJsonAsync(
            "/instance/instance_resource/",
            username,
            password,
            queryParams,
            $"{_authService.BaseUrl}/sqlquery/");

        ArcheryResponseHelper.EnsureSuccess(result, "获取表列表");
        return ArcheryResponseHelper.ExtractDataStringList(result).OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<QueryResponse> DescribeTableAsync(
        string instanceName,
        string dbName,
        string tableName,
        string username,
        string password,
        string? schemaName = null)
    {
        var result = await _apiClient.PostFormAsync(
            "/instance/describetable/",
            new Dictionary<string, string>
            {
                ["instance_name"] = instanceName,
                ["db_name"] = dbName,
                ["schema_name"] = schemaName ?? "",
                ["tb_name"] = tableName
            },
            username,
            password,
            $"{_authService.BaseUrl}/sqlquery/");

        return QueryResultParser.Parse(result.GetRawText());
    }

    public async Task<List<string>> GetResourceGroupsAsync(string username, string password)
    {
        var html = await _apiClient.GetHtmlAsync("/submitsql/", username, password, $"{_authService.BaseUrl}/submitsql/");
        return ArcheryHtmlParser.ParseResourceGroups(html);
    }

    public async Task<List<GroupInstanceInfo>> GetGroupInstancesAsync(string groupName, string username, string password)
    {
        var result = await _apiClient.PostFormAsync(
            "/group/instances/",
            new Dictionary<string, string> { ["group_name"] = groupName },
            username,
            password,
            $"{_authService.BaseUrl}/submitsql/");

        if (result.TryGetProperty("status", out var status) && status.GetInt32() != 0)
            throw new InvalidOperationException($"获取资源组实例失败: {result}");

        var data = result.TryGetProperty("data", out var d) ? d : result;
        return ArcheryApiClient.ExtractList(data).Select(ParseGroupInstance).ToList();
    }

    public async Task<int> ResolveGroupIdAsync(string groupName, string username, string password)
    {
        var html = await _apiClient.GetHtmlAsync("/submitsql/", username, password, $"{_authService.BaseUrl}/submitsql/");
        var groupId = ArcheryHtmlParser.ParseGroupId(html, groupName);
        if (groupId.HasValue) return groupId.Value;

        foreach (var endpoint in new[] { "/group/list/", "/group/group/" })
        {
            try
            {
                var result = await _apiClient.GetJsonAsync(endpoint, username, password, referer: $"{_authService.BaseUrl}/group/");
                foreach (var row in ArcheryApiClient.ExtractList(result))
                {
                    var name = GetStringProp(row, "group_name");
                    if (!name.Equals(groupName, StringComparison.OrdinalIgnoreCase)) continue;
                    var id = GetIntProp(row, "group_id") ?? GetIntProp(row, "id");
                    if (id.HasValue) return id.Value;
                }
            }
            catch (HttpRequestException) { }
        }

        throw new InvalidOperationException($"未找到资源组 '{groupName}' 的 group_id");
    }

    private async Task<List<InstanceCatalogEntry>> GetInstancesFromQueryLogAsync(string username, string password)
    {
        var result = await _apiClient.GetJsonAsync(
            "/query/querylog/",
            username,
            password,
            new Dictionary<string, string> { ["limit"] = "500", ["offset"] = "0" },
            $"{_authService.BaseUrl}/sqlquery/");

        var map = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in ArcheryApiClient.ExtractList(result))
        {
            var inst = GetStringProp(row, "instance_name");
            var db = GetStringProp(row, "db_name");
            if (string.IsNullOrEmpty(inst)) continue;
            if (!map.ContainsKey(inst)) map[inst] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(db)) map[inst].Add(db);
        }

        return map.Select(kv => new InstanceCatalogEntry
        {
            InstanceName = kv.Key,
            InstanceType = InstanceTypeFilter.InferFromName(kv.Key),
            Databases = kv.Value.OrderBy(x => x).ToList()
        }).ToList();
    }

    private static InstanceCatalogEntry ParseInstanceEntry(JsonElement el)
    {
        var instanceName = GetStringProp(el, "instance_name", "name");
        var instanceType = GetStringProp(el, "type", "instance_type", "role");
        if (string.IsNullOrEmpty(instanceType))
            instanceType = InstanceTypeFilter.InferFromName(instanceName);

        return new InstanceCatalogEntry
        {
            InstanceName = instanceName,
            DbType = GetStringProp(el, "db_type"),
            InstanceType = instanceType
        };
    }

    private static GroupInstanceInfo ParseGroupInstance(JsonElement el)
    {
        return new GroupInstanceInfo
        {
            Id = GetIntProp(el, "id") ?? 0,
            InstanceName = GetStringProp(el, "instance_name"),
            DbType = GetStringProp(el, "db_type"),
            Type = GetStringProp(el, "type")
        };
    }

    private static string GetStringProp(JsonElement el, params string[] names)
    {
        foreach (var name in names)
        {
            if (el.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
                return prop.GetString() ?? "";
        }
        return "";
    }

    private static int? GetIntProp(JsonElement el, params string[] names)
    {
        foreach (var name in names)
        {
            if (!el.TryGetProperty(name, out var prop)) continue;
            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var n)) return n;
            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var parsed)) return parsed;
        }
        return null;
    }
}
