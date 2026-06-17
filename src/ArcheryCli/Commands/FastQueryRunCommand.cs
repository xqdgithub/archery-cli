using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

public abstract partial class FastQueryRunCommandBase : ICommand
{
    [CommandOption("instance", Description = "覆盖实例名")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "覆盖数据库名")]
    public string? Db { get; set; }

    [CommandOption("sql", Description = "覆盖 SQL")]
    public string? Sql { get; set; }

    [CommandOption("schema", Description = "覆盖 Schema")]
    public string? Schema { get; set; }

    [CommandOption("table", Description = "覆盖表名")]
    public string? Table { get; set; }

    [CommandOption("limit", Description = "覆盖行数上限")]
    public int? Limit { get; set; }

    [CommandOption("param", Description = "占位符参数 key=value，可多次传入")]
    public IReadOnlyList<string>? Param { get; set; }

    [CommandOption("full", Description = "输出完整 JSON")]
    public bool Full { get; set; }

    [CommandOption("file", Description = "保存到文件并输出路径")]
    public bool File { get; set; }

    [CommandOption("display", Description = "推送 Display 服务")]
    public bool Display { get; set; }

    [CommandOption("title", Description = "Tab 标题")]
    public string? Title { get; set; }

    [CommandOption("session-id", Description = "更新已有 Tab")]
    public string? SessionId { get; set; }

    [CommandOption("custom-info", Description = "自定义额外信息 (key=value)")]
    public IReadOnlyList<string>? CustomInfo { get; set; }

    public required FastQueryRunService FastQueryRunService { get; set; }

    protected abstract string GetQueryName();

    public async ValueTask ExecuteAsync(IConsole console)
    {
        await FastQueryRunService.ExecuteAsync(new FastQueryRunOptions
        {
            Name = GetQueryName(),
            Instance = Instance,
            Db = Db,
            Sql = Sql,
            Schema = Schema,
            Table = Table,
            Limit = Limit,
            Params = Param,
            Full = Full,
            File = File,
            Display = Display,
            Title = Title,
            SessionId = SessionId,
            CustomInfo = CustomInfo
        }, console);
    }
}

[Command("fast-query run", Description = "执行快捷查询")]
public partial class FastQueryRunCommand : FastQueryRunCommandBase
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    protected override string GetQueryName() => Name;
}

[Command("fast-query", Description = "执行快捷查询（按名称简写）")]
public partial class FastQueryShorthandCommand : FastQueryRunCommandBase
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    protected override string GetQueryName() => Name;
}
