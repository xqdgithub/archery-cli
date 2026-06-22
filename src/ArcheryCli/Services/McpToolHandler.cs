using System.Text.Encodings.Web;
using System.Text.Json;
using Archery.Core.Config;
using Archery.Core.History;
using Archery.Core.Instance;
using Archery.Core.Models;
using Archery.Core.Query;
using Archery.Core.Result;
using Archery.Core.SqlAudit;
using Archery.Core.Workflow;

namespace ArcheryCli.Services;

public class McpToolHandler
{
    private static readonly JsonSerializerOptions CompactJsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public required ArcheryQueryService QueryService { get; set; }
    public required ResultService ResultService { get; set; }
    public required InstanceCatalogService CatalogService { get; set; }
    public required ArcheryInstanceService InstanceService { get; set; }
    public required ArcheryHistoryService HistoryService { get; set; }
    public required ArcherySqlAuditService SqlAuditService { get; set; }
    public required ArcheryWorkflowService WorkflowService { get; set; }

    public async Task<string?> HandleToolCallAsync(string toolName, JsonElement args, ArcheryConfig config, string password)
    {
        try
        {
            return toolName switch
            {
                "archeryQuery" => await HandleQueryAsync(args, config, password),
                "queryAlertByTimeRange" => await HandleAlertAsync(args, config, password),
                "getInstances" => await HandleGetInstancesAsync(args, config),
                "getDatabases" => await HandleGetDatabasesAsync(args, config),
                "getTables" => await HandleGetTablesAsync(args, config, password),
                "getTableSchema" => await HandleGetTableSchemaAsync(args, config, password),
                "findInstancesByDb" => await HandleFindByDbAsync(args, config),
                "searchDatabases" => await HandleSearchDatabasesAsync(args, config),
                "refreshInstanceCatalog" => await HandleRefreshCatalogAsync(config),
                "getQueryHistory" => await HandleHistoryAsync(args, config, password),
                "sqlCheck" => await HandleSqlCheckAsync(args, config, password),
                "sqlReview" => await HandleSqlReviewAsync(args, config, password),
                "getResourceGroups" => await HandleGroupsAsync(config, password),
                "getGroupInstances" => await HandleGroupInstancesAsync(args, config, password),
                "checkSql" => await HandleWorkflowCheckAsync(args, config, password),
                "submitWorkflow" => await HandleSubmitWorkflowAsync(args, config, password),
                "getWorkflowList" => await HandleWorkflowListAsync(args, config, password),
                "getWorkflowDetail" => await HandleWorkflowDetailAsync(args, config, password),
                _ => null
            };
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { success = false, error = ex.Message }, CompactJsonOpts);
        }
    }

    private async Task<string> HandleQueryAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var dbName = GetStr(args, "dbName");
        var instanceName = GetStr(args, "instanceName");
        if (string.IsNullOrEmpty(instanceName))
        {
            var catalog = await CatalogService.GetCatalogAsync();
            instanceName = CatalogService.ResolveInstance(catalog, dbName, null);
        }

        var qp = new QueryParams
        {
            InstanceName = instanceName,
            DbName = dbName,
            SqlContent = GetStr(args, "sqlContent"),
            SchemaName = GetStr(args, "schemaName"),
            TableName = GetStr(args, "tableName"),
            LimitNumber = GetInt(args, "limitNumber", 100)
        };
        var result = await QueryService.QueryAsync(qp, config.Username, password);
        var filePath = await ResultService.SaveResultAsync(result);
        return JsonSerializer.Serialize(new { success = true, filePath, data = result }, CompactJsonOpts);
    }

    private async Task<string> HandleAlertAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var result = await QueryService.QueryAlertAsync(GetStr(args, "timeStart"), GetStr(args, "timeEnd"), config.Username, password);
        var filePath = await ResultService.SaveResultAsync(result);
        return JsonSerializer.Serialize(new { success = true, filePath, data = result }, CompactJsonOpts);
    }

    private async Task<string> HandleGetInstancesAsync(JsonElement args, ArcheryConfig config)
    {
        var catalog = await CatalogService.GetCatalogAsync();
        var dbType = GetStr(args, "dbType");
        var instances = CatalogService.GetInstancesFromCatalog(catalog, string.IsNullOrEmpty(dbType) ? null : dbType);
        return JsonSerializer.Serialize(new { success = true, count = instances.Count, instances }, CompactJsonOpts);
    }

    private async Task<string> HandleGetDatabasesAsync(JsonElement args, ArcheryConfig config)
    {
        var instanceName = GetStr(args, "instanceName");
        var catalog = await CatalogService.GetCatalogAsync();
        var databases = CatalogService.GetDatabasesFromCatalog(catalog, instanceName);
        return JsonSerializer.Serialize(new { success = true, instanceName, count = databases.Count, databases }, CompactJsonOpts);
    }

    private async Task<string> HandleGetTablesAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var dbName = GetStr(args, "dbName");
        var instanceName = await ResolveInstanceNameAsync(GetStr(args, "instanceName"), dbName);
        var resourceType = NullIfEmpty(GetStr(args, "resourceType")) ?? "table";
        var schemaName = NullIfEmpty(GetStr(args, "schemaName"));
        var tables = await InstanceService.GetTablesAsync(
            instanceName, dbName, config.Username, password, resourceType, schemaName);
        return JsonSerializer.Serialize(new
        {
            success = true,
            instanceName,
            dbName,
            schemaName = schemaName ?? "",
            resourceType,
            count = tables.Count,
            tables
        }, CompactJsonOpts);
    }

    private async Task<string> HandleGetTableSchemaAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var dbName = GetStr(args, "dbName");
        var instanceName = await ResolveInstanceNameAsync(GetStr(args, "instanceName"), dbName);
        var response = await InstanceService.DescribeTableAsync(
            instanceName,
            dbName,
            GetStr(args, "tableName"),
            config.Username,
            password,
            NullIfEmpty(GetStr(args, "schemaName")));
        return JsonSerializer.Serialize(new { success = QueryResultParser.IsSuccess(response), data = response }, CompactJsonOpts);
    }

    private async Task<string> HandleFindByDbAsync(JsonElement args, ArcheryConfig config)
    {
        var db = GetStr(args, "dbName");
        var catalog = await CatalogService.GetCatalogAsync();
        var instances = CatalogService.FindInstancesByDb(catalog, db);
        return JsonSerializer.Serialize(new { success = true, db, count = instances.Count, instances }, CompactJsonOpts);
    }

    private async Task<string> HandleSearchDatabasesAsync(JsonElement args, ArcheryConfig config)
    {
        var pattern = GetStr(args, "pattern");
        var useRegex = args.TryGetProperty("regex", out var re) && re.GetBoolean();
        var instance = NullIfEmpty(GetStr(args, "instanceName"));
        var dbTypeRaw = GetStr(args, "dbType");
        var typeRaw = GetStr(args, "type");
        var dbTypeFilter = string.IsNullOrEmpty(dbTypeRaw)
            ? InstanceTypeFilter.DefaultDbType
            : InstanceTypeFilter.NormalizeDbTypeFilter(dbTypeRaw);
        var instanceTypeFilter = string.IsNullOrEmpty(typeRaw)
            ? InstanceTypeFilter.DefaultInstanceType
            : InstanceTypeFilter.NormalizeInstanceTypeFilter(typeRaw);
        var catalog = await CatalogService.GetCatalogAsync();
        var results = CatalogService.SearchDatabases(catalog, pattern, useRegex, instance, dbTypeFilter, instanceTypeFilter);
        return JsonSerializer.Serialize(new { success = true, pattern, regex = useRegex, dbType = dbTypeFilter ?? "all", type = instanceTypeFilter ?? "all", count = results.Count, results }, CompactJsonOpts);
    }

    private async Task<string> HandleRefreshCatalogAsync(ArcheryConfig config)
    {
        var result = await CatalogService.RefreshAsync();
        return JsonSerializer.Serialize(new { success = true, result }, CompactJsonOpts);
    }

    private async Task<string> HandleHistoryAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var history = await HistoryService.GetQueryHistoryAsync(
            config.Username, password, NullIfEmpty(GetStr(args, "instanceName")), NullIfEmpty(GetStr(args, "dbName")), GetInt(args, "limit", 50));
        return JsonSerializer.Serialize(new { success = true, count = history.Count, history }, CompactJsonOpts);
    }

    private async Task<string> HandleSqlCheckAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var result = await SqlAuditService.CheckAsync(GetStr(args, "sqlContent"), GetStr(args, "instanceName"), GetStr(args, "dbName"), config.Username, password);
        return JsonSerializer.Serialize(new { success = true, checkResult = result }, CompactJsonOpts);
    }

    private async Task<string> HandleSqlReviewAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var result = await SqlAuditService.ReviewAsync(GetStr(args, "sqlContent"), GetStr(args, "instanceName"), GetStr(args, "dbName"), config.Username, password, NullIfEmpty(GetStr(args, "workflowName")));
        return JsonSerializer.Serialize(new { success = true, reviewResult = result }, CompactJsonOpts);
    }

    private async Task<string> HandleGroupsAsync(ArcheryConfig config, string password)
    {
        var groups = await InstanceService.GetResourceGroupsAsync(config.Username, password);
        return JsonSerializer.Serialize(new { success = true, count = groups.Count, groups }, CompactJsonOpts);
    }

    private async Task<string> HandleGroupInstancesAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var groupName = GetStr(args, "groupName");
        var instances = await InstanceService.GetGroupInstancesAsync(groupName, config.Username, password);
        return JsonSerializer.Serialize(new { success = true, groupName, count = instances.Count, instances }, CompactJsonOpts);
    }

    private async Task<string> HandleWorkflowCheckAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var result = await WorkflowService.CheckSqlForWorkflowAsync(
            GetStr(args, "groupName"), GetStr(args, "instanceName"), GetStr(args, "dbName"), GetStr(args, "sqlContent"), config.Username, password);
        return JsonSerializer.Serialize(new { success = true, checkResult = result }, CompactJsonOpts);
    }

    private async Task<string> HandleSubmitWorkflowAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var result = await WorkflowService.SubmitWorkflowAsync(
            GetStr(args, "workflowName"), GetStr(args, "groupName"), GetStr(args, "instanceName"), GetStr(args, "dbName"),
            GetStr(args, "sqlContent"), config.Username, password,
            !args.TryGetProperty("isBackup", out var b) || b.GetBoolean(),
            GetStr(args, "demandUrl"));
        return JsonSerializer.Serialize(new { success = true, result }, CompactJsonOpts);
    }

    private async Task<string> HandleWorkflowListAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var workflows = await WorkflowService.GetWorkflowListAsync(
            config.Username, password, NullIfEmpty(GetStr(args, "status")), NullIfEmpty(GetStr(args, "startDate")), NullIfEmpty(GetStr(args, "endDate")), GetInt(args, "limit", 50));
        return JsonSerializer.Serialize(new { success = true, count = workflows.Count, workflows }, CompactJsonOpts);
    }

    private async Task<string> HandleWorkflowDetailAsync(JsonElement args, ArcheryConfig config, string password)
    {
        var id = GetInt(args, "workflowId", 0);
        var workflow = await WorkflowService.GetWorkflowDetailAsync(id, config.Username, password);
        return JsonSerializer.Serialize(new { success = true, workflow }, CompactJsonOpts);
    }

    private async Task<string> ResolveInstanceNameAsync(string? instanceName, string dbName)
    {
        if (!string.IsNullOrWhiteSpace(instanceName))
            return instanceName;
        var catalog = await CatalogService.GetCatalogAsync();
        return CatalogService.ResolveInstance(catalog, dbName, null);
    }

    private static string GetStr(JsonElement args, string name)
        => args.TryGetProperty(name, out var el) ? el.GetString() ?? "" : "";

    private static int GetInt(JsonElement args, string name, int defaultValue)
        => args.TryGetProperty(name, out var el) && el.TryGetInt32(out var n) ? n : defaultValue;

    private static string? NullIfEmpty(string s) => string.IsNullOrEmpty(s) ? null : s;
}
