using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Models;
using Archery.Core.Config;
using Archery.Core.Instance;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

[Command("query", Description = "执行 SQL 查询")]
public partial class QueryCommand : ICommand
{
    [CommandOption("instance", Description = "实例名称（可省略，按 --db 从缓存解析）")]
    public string? InstanceName { get; set; }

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

    public required QueryExecutionService QueryExecutionService { get; set; }
    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        string? instanceName = InstanceName;
        if (string.IsNullOrWhiteSpace(instanceName)) {
            try {
                var catalog = await CatalogService.GetCatalogAsync();
                instanceName = CatalogService.ResolveInstance(catalog, DbName, null);
            } catch (InvalidOperationException ex) {
                await console.Error.WriteLineAsync("错误: " + ex.Message);
                return;
            }
        }

        await QueryExecutionService.ExecuteAsync(new QueryExecutionRequest
        {
            QueryParams = new QueryParams
            {
                InstanceName = instanceName,
                DbName = DbName,
                SchemaName = Schema ?? "",
                TableName = Table ?? "",
                SqlContent = SqlContent,
                LimitNumber = Limit
            },
            Full = Full,
            File = File
        }, console);
    }
}
