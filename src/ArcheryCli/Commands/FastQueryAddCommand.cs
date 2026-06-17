using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query add", Description = "新增快捷查询")]
public partial class FastQueryAddCommand : ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    [CommandOption("desc", Description = "描述")]
    public string? Desc { get; set; }

    [CommandOption("instance", Description = "实例名称")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public string? Db { get; set; }

    [CommandOption("sql", Description = "SQL 内容")]
    public string? Sql { get; set; }

    [CommandOption("schema", Description = "Schema 名")]
    public string? Schema { get; set; }

    [CommandOption("table", Description = "表名")]
    public string? Table { get; set; }

    [CommandOption("limit", Description = "返回行数上限")]
    public int Limit { get; set; } = 100;

    [CommandOption("output", Description = "默认输出: full, file, display")]
    public string? Output { get; set; }

    [CommandOption("title", Description = "Display 默认 Tab 标题")]
    public string? Title { get; set; }

    public required FastQueryService FastQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = FastQueryService.Load();
        var entry = new FastQueryEntry
        {
            Name = Name,
            Description = Desc ?? "",
            InstanceName = Instance ?? "",
            DbName = Db ?? "",
            SchemaName = Schema ?? "",
            TableName = Table ?? "",
            SqlContent = Sql ?? "",
            LimitNumber = Limit,
            DefaultOutputMode = Output is null ? null : FastQueryService.ParseOutputMode(Output),
            DefaultDisplayTitle = Title
        };

        FastQueryService.Add(store, entry);
        await console.Output.WriteLineAsync($"快捷查询已添加: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}
