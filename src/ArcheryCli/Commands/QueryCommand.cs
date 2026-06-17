using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Models;
using Archery.Core.Config;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

[Command("query", Description = "执行 SQL 查询")]
public partial class QueryCommand : ICommand
{
    [CommandOption("instance", Description = "实例名称")]
    public required string InstanceName { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public required string DbName { get; set; }

    [CommandOption("sql", Description = "SQL 内容")]
    public required string SqlContent { get; set; }

    [CommandOption("schema", Description = "Schema 名")]
    public string? Schema { get; set; }

    [CommandOption("table", Description = "表名")]
    public string? Table { get; set; }

    [CommandOption("limit", Description = "返回行数上限")]
    public int Limit { get; set; } = 100;

    [CommandOption("full", Description = "输出完整 JSON")]
    public bool Full { get; set; }

    [CommandOption("file", Description = "保存到文件并输出路径")]
    public bool File { get; set; }

    [CommandOption("display", Description = "推送 Display 服务并打开浏览器")]
    public bool Display { get; set; }

    [CommandOption("session-id", Description = "更新已有 Tab 的 SessionId")]
    public string? SessionId { get; set; }

    [CommandOption("title", Description = "Tab 标题")]
    public string? Title { get; set; }

    [CommandOption("custom-info", Description = "自定义额外信息 (key=value, 可多次传入)")]
    public IReadOnlyList<string>? CustomInfo { get; set; }

    public required QueryExecutionService QueryExecutionService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        await QueryExecutionService.ExecuteAsync(new QueryExecutionRequest
        {
            QueryParams = new QueryParams
            {
                InstanceName = InstanceName,
                DbName = DbName,
                SchemaName = Schema ?? "",
                TableName = Table ?? "",
                SqlContent = SqlContent,
                LimitNumber = Limit
            },
            Full = Full,
            File = File,
            Display = Display,
            SessionId = SessionId,
            Title = Title,
            CustomInfo = CustomInfo,
            Source = "CLI"
        }, console);
    }
}
