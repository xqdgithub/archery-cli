using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.FastQuery;

namespace ArcheryCli.Commands;

[Command("fast-query set", Description = "更新快捷查询")]
public partial class FastQuerySetCommand : ICommand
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
    public int? Limit { get; set; }

    [CommandOption("output", Description = "默认输出: full, file, display")]
    public string? Output { get; set; }

    [CommandOption("title", Description = "Display 默认 Tab 标题")]
    public string? Title { get; set; }

    public required FastQueryService FastQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = FastQueryService.Load();
        FastQueryService.Update(store, Name, entry =>
        {
            if (Desc is not null) entry.Description = Desc;
            if (Instance is not null) entry.InstanceName = Instance;
            if (Db is not null) entry.DbName = Db;
            if (Sql is not null) entry.SqlContent = Sql;
            if (Schema is not null) entry.SchemaName = Schema;
            if (Table is not null) entry.TableName = Table;
            if (Limit.HasValue) entry.LimitNumber = Limit.Value;
            if (Output is not null) entry.DefaultOutputMode = FastQueryService.ParseOutputMode(Output);
            if (Title is not null) entry.DefaultDisplayTitle = Title;
        });

        await console.Output.WriteLineAsync($"快捷查询已更新: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}
