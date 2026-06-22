using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Config;
using Archery.Core.Query;
using Archery.Core.Result;
using Archery.Core.Display;
using ArcheryCli.Services;
using Archery.Core.Models;

namespace ArcheryCli.Commands;

[Command("mcp", Description = "MCP Server 模式 (JSON-RPC stdio transport)")]
public partial class McpCommand : ICommand
{
    public required ConfigService ConfigService { get; set; }
    public required ArcheryQueryService QueryService { get; set; }
    public required ResultService ResultService { get; set; }
    public required DisplayClient DisplayClient { get; set; }
    public required McpToolHandler McpToolHandler { get; set; }

    // 紧凑 + 中文不编码（MCP 响应减少 token）
    private static readonly JsonSerializerOptions CompactJsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var config = ConfigService.Load();
        if (string.IsNullOrWhiteSpace(config.Username))
        {
            await console.Error.WriteLineAsync("错误: 请先运行 archery config set 配置凭据");
            return;
        }

        var password = ConfigService.GetDecryptedPassword(config);

        await console.Error.WriteLineAsync("Archery MCP Server started (stdio transport)");

        // MCP JSON-RPC 消息帧格式: Content-Length: N\r\n\r\n{json}
        var stdin = Console.In;
        var stdout = Console.Out;

        try
        {
            while (true)
            {
                // 读取 Content-Length 头
                string? headerLine;
                int contentLength = -1;
                
                while ((headerLine = await stdin.ReadLineAsync()) is not null)
                {
                    if (string.IsNullOrEmpty(headerLine)) break; // 空行分隔头和正文
                    
                    if (headerLine.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    {
                        contentLength = int.Parse(headerLine.Substring("Content-Length:".Length).Trim());
                    }
                }
                
                if (contentLength <= 0) continue;

                // 读取正文
                var buffer = new char[contentLength];
                var read = 0;
                while (read < contentLength)
                {
                    var chunk = await stdin.ReadAsync(buffer, read, contentLength - read);
                    if (chunk == 0) break; // 流结束
                    read += chunk;
                }
                
                var request = new string(buffer, 0, read);
                string? response = await ProcessJsonRpc(request, config, password);
                if (response is not null)
                {
                    var responseBytes = System.Text.Encoding.UTF8.GetBytes(response);
                    await stdout.WriteAsync($"Content-Length: {responseBytes.Length}\r\n\r\n");
                    await stdout.WriteAsync(response);
                    await stdout.FlushAsync();
                }
            }
        }
        catch (Exception ex)
        {
            await console.Error.WriteLineAsync($"MCP Server error: {ex.Message}");
        }
    }

    private async Task<string?> ProcessJsonRpc(string request, ArcheryConfig config, string password)
    {
        using var doc = JsonDocument.Parse(request);
        var root = doc.RootElement;
        var method = root.GetProperty("method").GetString();
        var id = root.TryGetProperty("id", out var idEl) ? idEl : default;

        if (method is null) return null;

        switch (method)
        {
            case "initialize":
                return JsonRpcResult(id, new { protocolVersion = "2024-11-05", serverInfo = new { name = "archery-cli", version = "1.0.0" }, capabilities = new { tools = new { } } });

            case "notifications/initialized":
                return null; // 无需响应

            case "tools/list":
                return JsonRpcResult(id, new { tools = BuildToolList() });

            case "tools/call":
                var toolName = root.GetProperty("params").GetProperty("name").GetString();
                var args = root.GetProperty("params").GetProperty("arguments");

                if (toolName == "archeryDisplay")
                {
                    var filePath = args.GetProperty("filePath").GetString() ?? "";
                    var readResult = await ResultService.ReadResultAsync(filePath);
                    if (readResult is null)
                        return JsonRpcError(id, -32602, "文件不存在或无法读取: " + filePath);

                    var sessionId = args.TryGetProperty("sessionId", out var sidEl) ? sidEl.GetString() : null;
                    var title = args.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
                    var customInfoDict = new Dictionary<string, string>();
                    if (args.TryGetProperty("customInfo", out var ciEl) && ciEl.ValueKind == JsonValueKind.Object)
                        foreach (var prop in ciEl.EnumerateObject())
                            customInfoDict[prop.Name] = prop.Value.GetString() ?? "";

                    var renderRequest = new RenderRequest
                    {
                        SessionId = sessionId,
                        Title = title,
                        Data = readResult,
                        CustomInfo = customInfoDict
                    };
                    var renderResult = await DisplayClient.RenderAsync(config.DisplayServiceUrl, renderRequest);
                    if (renderResult is null)
                        return JsonRpcError(id, -32602, "Display 服务不可达");

                    var displayJson = JsonSerializer.Serialize(new { sessionId = renderResult.SessionId, url = renderResult.Url }, CompactJsonOpts);
                    return JsonRpcResult(id, new { content = new[] { new { type = "text", text = displayJson } } });
                }

                var toolResult = await McpToolHandler.HandleToolCallAsync(toolName ?? "", args, config, password);
                if (toolResult is null)
                    return JsonRpcError(id, -32602, $"未知工具: {toolName}");

                return JsonRpcResult(id, new { content = new[] { new { type = "text", text = toolResult } } });

            default:
                return JsonRpcError(id, -32601, $"Method not found: {method}");
        }
    }

    private static object[] BuildToolList() =>
    [
        Tool("archeryQuery", "执行 SQL 查询", new { instanceName = Str("实例名称(可省略，按 dbName 从缓存解析)"), dbName = Str("数据库名"), sqlContent = Str("SQL"), limitNumber = Int(100) }, ["dbName", "sqlContent"]),
        Tool("queryAlertByTimeRange", "查询告警总览", new { timeStart = Str("开始时间"), timeEnd = Str("结束时间") }, ["timeStart", "timeEnd"]),
        Tool("getInstances", "列出缓存中的实例", new { dbType = Str("数据库类型过滤") }, []),
        Tool("getDatabases", "列出实例下的库", new { instanceName = Str("实例名称") }, ["instanceName"]),
        Tool("getTables", "列出实例下数据库的表", new { instanceName = Str("实例名称(可省略，按 dbName 从缓存解析)"), dbName = Str("数据库名"), schemaName = Str("Schema"), resourceType = new { type = "string", @default = "table" } }, ["dbName"]),
        Tool("getTableSchema", "查看表结构", new { instanceName = Str("实例名称(可省略，按 dbName 从缓存解析)"), dbName = Str("数据库名"), tableName = Str("表名"), schemaName = Str("Schema") }, ["dbName", "tableName"]),
        Tool("findInstancesByDb", "按库名反查实例", new { dbName = Str("数据库名") }, ["dbName"]),
        Tool("searchDatabases", "搜索数据库（模糊/正则）", new { pattern = Str("搜索模式"), regex = new { type = "boolean", @default = false }, dbType = new { type = "string", @default = "mysql", description = "数据库引擎，all=不过滤" }, type = new { type = "string", @default = "slave", description = "实例角色 slave/master/RO/RW，all=不过滤" }, instanceName = Str("限定实例") }, ["pattern"]),
        Tool("refreshInstanceCatalog", "刷新实例/库缓存", new { }, []),
        Tool("getQueryHistory", "查询历史", new { instanceName = Str("实例"), dbName = Str("库"), limit = Int(50) }, []),
        Tool("sqlCheck", "SQL 语法检查", new { sqlContent = Str("SQL"), instanceName = Str("实例"), dbName = Str("库") }, ["sqlContent", "instanceName"]),
        Tool("sqlReview", "提交 SQL 审核", new { sqlContent = Str("SQL"), instanceName = Str("实例"), dbName = Str("库"), workflowName = Str("工单名") }, ["sqlContent", "instanceName", "dbName"]),
        Tool("getResourceGroups", "列出资源组", new { }, []),
        Tool("getGroupInstances", "列出资源组实例", new { groupName = Str("资源组") }, ["groupName"]),
        Tool("checkSql", "工单 SQL 检查", new { groupName = Str("资源组"), instanceName = Str("实例"), dbName = Str("库"), sqlContent = Str("SQL") }, ["groupName", "instanceName", "dbName", "sqlContent"]),
        Tool("submitWorkflow", "提交 SQL 工单", new { workflowName = Str("名称"), groupName = Str("资源组"), instanceName = Str("实例"), dbName = Str("库"), sqlContent = Str("SQL"), isBackup = new { type = "boolean", @default = true }, demandUrl = Str("需求链接") }, ["workflowName", "groupName", "instanceName", "dbName", "sqlContent"]),
        Tool("getWorkflowList", "列出工单", new { status = Str("状态"), startDate = Str("开始日期"), endDate = Str("结束日期"), limit = Int(50) }, []),
        Tool("getWorkflowDetail", "工单详情", new { workflowId = Int(0) }, ["workflowId"]),
        Tool("archeryDisplay", "推送 Display", new { filePath = Str("结果文件路径"), sessionId = Str("SessionId"), title = Str("标题") }, ["filePath"])
    ];

    private static object Tool(string name, string desc, object properties, string[] required)
        => new { name, description = desc, inputSchema = new { type = "object", properties, required } };

    private static object Str(string description) => new { type = "string", description };
    private static object Int(int defaultValue) => new { type = "integer", @default = defaultValue };

    private static string JsonRpcResult(JsonElement? id, object result)
    {
        var obj = new Dictionary<string, object?> { ["jsonrpc"] = "2.0", ["result"] = result };
        if (id.HasValue) obj["id"] = id.Value;
        return JsonSerializer.Serialize(obj, CompactJsonOpts);
    }

    private static string JsonRpcError(JsonElement? id, int code, string message)
    {
        var obj = new Dictionary<string, object?> { ["jsonrpc"] = "2.0", ["error"] = new { code, message } };
        if (id.HasValue) obj["id"] = id.Value;
        return JsonSerializer.Serialize(obj, CompactJsonOpts);
    }
}
