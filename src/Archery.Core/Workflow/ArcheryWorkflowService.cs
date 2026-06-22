using System.Text.Json;
using Archery.Core.Api;
using Archery.Core.Auth;
using Archery.Core.Instance;
using Archery.Core.Models;

namespace Archery.Core.Workflow;

public class ArcheryWorkflowService
{
    private readonly ArcheryApiClient _apiClient;
    private readonly ArcheryAuthService _authService;
    private readonly ArcheryInstanceService _instanceService;

    public ArcheryWorkflowService(
        ArcheryApiClient apiClient,
        ArcheryAuthService authService,
        ArcheryInstanceService instanceService)
    {
        _apiClient = apiClient;
        _authService = authService;
        _instanceService = instanceService;
    }

    public async Task<List<JsonElement>> GetWorkflowListAsync(
        string username,
        string password,
        string? status = null,
        string? startDate = null,
        string? endDate = null,
        int limit = 50)
    {
        var queryParams = new Dictionary<string, string> { ["limit"] = limit.ToString() };
        if (!string.IsNullOrEmpty(status)) queryParams["status"] = status;
        if (!string.IsNullOrEmpty(startDate)) queryParams["start_date"] = startDate;
        if (!string.IsNullOrEmpty(endDate)) queryParams["end_date"] = endDate;

        var result = await _apiClient.GetJsonAsync("/api/v1/workflow/", username, password, queryParams);
        return ArcheryApiClient.ExtractList(result);
    }

    public async Task<JsonElement> GetWorkflowDetailAsync(int workflowId, string username, string password)
        => await _apiClient.GetJsonAsync($"/api/v1/workflow/{workflowId}/", username, password);

    public async Task<JsonElement> CheckSqlForWorkflowAsync(
        string groupName,
        string instanceName,
        string dbName,
        string sqlContent,
        string username,
        string password)
    {
        var instances = await _instanceService.GetGroupInstancesAsync(groupName, username, password);
        var instance = instances.FirstOrDefault(i =>
            i.InstanceName.Equals(instanceName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"实例 '{instanceName}' 不在资源组 '{groupName}' 中");

        return await _apiClient.PostJsonAsync(
            "/api/v1/workflow/sqlcheck/",
            new { instance_id = instance.Id, db_name = dbName, full_sql = sqlContent },
            username,
            password,
            $"{_authService.BaseUrl}/submitsql/");
    }

    public async Task<JsonElement> SubmitWorkflowAsync(
        string workflowName,
        string groupName,
        string instanceName,
        string dbName,
        string sqlContent,
        string username,
        string password,
        bool isBackup = true,
        string demandUrl = "")
    {
        var instances = await _instanceService.GetGroupInstancesAsync(groupName, username, password);
        var instance = instances.FirstOrDefault(i =>
            i.InstanceName.Equals(instanceName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"实例 '{instanceName}' 不在资源组 '{groupName}' 中");

        var checkResult = await CheckSqlForWorkflowAsync(groupName, instanceName, dbName, sqlContent, username, password);
        if (checkResult.TryGetProperty("is_critical", out var critical) && critical.GetBoolean())
            throw new InvalidOperationException($"SQL 检查存在严重错误: {checkResult}");

        try
        {
            return await SubmitViaFormAsync(
                workflowName, groupName, instance, dbName, sqlContent, username, password, isBackup, demandUrl);
        }
        catch (Exception formEx)
        {
            try
            {
                var groupId = await _instanceService.ResolveGroupIdAsync(groupName, username, password);
                return await SubmitViaApiAsync(
                    workflowName, groupId, instance.Id, dbName, sqlContent, username, password, isBackup, demandUrl);
            }
            catch (Exception apiEx)
            {
                throw new InvalidOperationException($"工单提交失败。Form: {formEx.Message}; API: {apiEx.Message}", formEx);
            }
        }
    }

    private async Task<JsonElement> SubmitViaFormAsync(
        string workflowName,
        string groupName,
        GroupInstanceInfo instance,
        string dbName,
        string sqlContent,
        string username,
        string password,
        bool isBackup,
        string demandUrl)
    {
        var html = await _apiClient.GetHtmlAsync("/submitsql/", username, password, $"{_authService.BaseUrl}/submitsql/");
        var groupId = ArcheryHtmlParser.ParseGroupId(html, groupName);
        var groupValue = groupName;

        var formData = new Dictionary<string, string>
        {
            ["workflow_name"] = workflowName,
            ["group_name"] = groupValue,
            ["instance_name"] = instance.Id.ToString(),
            ["db_name"] = dbName,
            ["sql_content"] = sqlContent,
            ["is_backup"] = isBackup ? "1" : "0"
        };
        if (!string.IsNullOrEmpty(demandUrl)) formData["demand_url"] = demandUrl;
        if (groupId.HasValue) formData["group_id"] = groupId.Value.ToString();

        var result = await _apiClient.PostFormAsync(
            "/submitsql/",
            formData,
            username,
            password,
            $"{_authService.BaseUrl}/submitsql/");

        if (result.TryGetProperty("status", out var status) && status.GetInt32() != 0)
            throw new InvalidOperationException($"Form 提交失败: {result}");

        return result;
    }

    private async Task<JsonElement> SubmitViaApiAsync(
        string workflowName,
        int groupId,
        int instanceId,
        string dbName,
        string sqlContent,
        string username,
        string password,
        bool isBackup,
        string demandUrl)
    {
        return await _apiClient.PostJsonAsync(
            "/api/v1/workflow/",
            new
            {
                sql_content = sqlContent,
                workflow = new
                {
                    workflow_name = workflowName,
                    group_id = groupId,
                    instance = instanceId,
                    db_name = dbName,
                    is_backup = isBackup,
                    demand_url = demandUrl,
                    is_offline_export = false
                }
            },
            username,
            password,
            $"{_authService.BaseUrl}/submitsql/");
    }
}
