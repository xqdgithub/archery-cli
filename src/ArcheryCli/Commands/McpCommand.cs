using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Config;
using Archery.Core.Query;
using Archery.Core.Result;
using Archery.Core.Display;
using Archery.Core.Models;

namespace ArcheryCli.Commands;

[Command("mcp", Description = "MCP Server 模式 (JSON-RPC stdio transport)")]
public partial class McpCommand : ICommand
{
    public required ConfigService ConfigService { get; set; }
    public required ArcheryQueryService QueryService { get; set; }
    public required ResultService ResultService { get; set; }
    public required DisplayClient DisplayClient { get; set; }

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
                return JsonRpcResult(id, new { tools = new[] {
                    new { name = "archeryQuery", description = "执行 SQL 查询。配置通过 archery config set 持久化存储。默认返回结果文件路径。", inputSchema = new {
                        type = "object",
                        properties = new Dictionary<string, object> {
                            ["instanceName"] = new { type = "string", description = "实例名称" },
                            ["dbName"] = new { type = "string", description = "数据库名" },
                            ["sqlContent"] = new { type = "string", description = "SQL 内容" },
                            ["schemaName"] = new { type = "string", @default = "" },
                            ["tableName"] = new { type = "string", @default = "" },
                            ["limitNumber"] = new { type = "integer", @default = 100, minimum = 1, maximum = 10000 },
                            ["outputMode"] = new { type = "string", @enum = new[] { "full", "file" }, @default = "file", description = "输出模式" }
                        },
                        required = new[] { "instanceName", "dbName", "sqlContent" }
                    }},
                    new { name = "queryAlertByTimeRange", description = "查询告警总览", inputSchema = new {
                        type = "object",
                        properties = new Dictionary<string, object> {
                            ["timeStart"] = new { type = "string", description = "开始时间 (yyyy-MM-dd HH:mm:ss)" },
                            ["timeEnd"] = new { type = "string", description = "结束时间 (yyyy-MM-dd HH:mm:ss)" },
                            ["outputMode"] = new { type = "string", @enum = new[] { "full", "file" }, @default = "file" }
                        },
                        required = new[] { "timeStart", "timeEnd" }
                    }},
                    new { name = "archeryDisplay", description = "将查询结果推送至 Display 服务渲染为交互式表格", inputSchema = new {
                        type = "object",
                        properties = new Dictionary<string, object> {
                            ["filePath"] = new { type = "string", description = "结果文件路径" },
                            ["sessionId"] = new { type = "string", description = "可选，更新已有 Tab" },
                            ["title"] = new { type = "string", description = "Tab 标题" },
                            ["customInfo"] = new { type = "object", description = "自定义额外信息 (key-value)" }
                        },
                        required = new[] { "filePath" }
                    }}
                }});

            case "tools/call":
                var toolName = root.GetProperty("params").GetProperty("name").GetString();
                var args = root.GetProperty("params").GetProperty("arguments");
                QueryResponse? queryResult = null;

                if (toolName == "archeryQuery")
                {
                    var qp = new QueryParams
                    {
                        InstanceName = args.GetProperty("instanceName").GetString() ?? "",
                        DbName = args.GetProperty("dbName").GetString() ?? "",
                        SqlContent = args.GetProperty("sqlContent").GetString() ?? "",
                        SchemaName = args.TryGetProperty("schemaName", out var sn) ? sn.GetString() ?? "" : "",
                        TableName = args.TryGetProperty("tableName", out var tn) ? tn.GetString() ?? "" : "",
                        LimitNumber = args.TryGetProperty("limitNumber", out var ln) && ln.TryGetInt32(out var n) ? n : 100
                    };
                    queryResult = await QueryService.QueryAsync(qp, config.Username, password);
                }
                else if (toolName == "queryAlertByTimeRange")
                {
                    var ts = args.GetProperty("timeStart").GetString() ?? "";
                    var te = args.GetProperty("timeEnd").GetString() ?? "";
                    queryResult = await QueryService.QueryAlertAsync(ts, te, config.Username, password);
                }
                else if (toolName == "archeryDisplay")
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

                if (queryResult is not null)
                {
                    var filePath = await ResultService.SaveResultAsync(queryResult);
                    var json = JsonSerializer.Serialize(new { filePath, data = queryResult }, CompactJsonOpts);
                    return JsonRpcResult(id, new { content = new[] { new { type = "text", text = json } } });
                }
                return JsonRpcError(id, -32602, $"未知工具: {toolName}");

            default:
                return JsonRpcError(id, -32601, $"Method not found: {method}");
        }
    }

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
