using System.Text.Json;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.QuickQuery;
using ArcheryCli.Commands.Bases;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

public abstract partial class QuickQueryLsCommandBase : ICommand
{
    [CommandOption("json", Description = "输出 JSON")]
    public bool Json { get; set; }

    public required QuickQueryService QuickQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = QuickQueryService.Load();
        var entries = store.Queries.Values.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();

        if (Json)
        {
            await console.Output.WriteLineAsync(JsonSerializer.Serialize(entries));
            return;
        }

        if (entries.Count == 0)
        {
            await console.Output.WriteLineAsync("当前无快捷查询。使用 archery quick-query add <name> 添加。");
            return;
        }

        const string colName = "NAME";
        const string colDescription = "DESCRIPTION";
        const string colInstance = "INSTANCE";
        const string colDb = "DB";
        const string colOutput = "OUTPUT";
        const int colSpacing = 2;

        var nameWidth = Math.Max(colName.Length, entries.Max(e => e.Name.Length));
        var descWidth = Math.Max(colDescription.Length, entries.Max(e => e.Description.Length));
        var instWidth = Math.Max(colInstance.Length, entries.Max(e => e.InstanceName.Length));
        var dbWidth = Math.Max(colDb.Length, entries.Max(e => e.DbName.Length));

        await console.Output.WriteLineAsync(
            $"{colName.PadRight(nameWidth)}{new string(' ', colSpacing)}{colDescription.PadRight(descWidth)}{new string(' ', colSpacing)}{colInstance.PadRight(instWidth)}{new string(' ', colSpacing)}{colDb.PadRight(dbWidth)}{new string(' ', colSpacing)}{colOutput}");
        await console.Output.WriteLineAsync(new string('-', nameWidth + descWidth + instWidth + dbWidth + colOutput.Length + colSpacing * 4));

        foreach (var entry in entries)
        {
            var output = entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "-";
            await console.Output.WriteLineAsync(
                $"{entry.Name.PadRight(nameWidth)}{new string(' ', colSpacing)}{entry.Description.PadRight(descWidth)}{new string(' ', colSpacing)}{entry.InstanceName.PadRight(instWidth)}{new string(' ', colSpacing)}{entry.DbName.PadRight(dbWidth)}{new string(' ', colSpacing)}{output}");
        }
    }
}

[Command("quick-query ls", Description = "列出已保存的快捷查询")]
public partial class QuickQueryLsCommand : QuickQueryLsCommandBase;

public abstract partial class QuickQueryShowCommandBase : ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    [CommandOption("json", Description = "输出 JSON")]
    public bool Json { get; set; }

    public required QuickQueryService QuickQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = QuickQueryService.Load();
        var entry = QuickQueryService.Get(store, Name);

        if (Json)
        {
            var payload = new
            {
                entry,
                placeholders = PlaceholderResolver.ExtractPlaceholders(entry.SqlContent)
            };
            await console.Output.WriteLineAsync(JsonSerializer.Serialize(payload));
            return;
        }

        var placeholders = PlaceholderResolver.ExtractPlaceholders(entry.SqlContent);
        await console.Output.WriteLineAsync($"Name:        {entry.Name}");
        await console.Output.WriteLineAsync($"Description: {entry.Description}");
        await console.Output.WriteLineAsync($"Instance:    {entry.InstanceName}");
        await console.Output.WriteLineAsync($"DB:          {entry.DbName}");
        await console.Output.WriteLineAsync($"Schema:      {entry.SchemaName}");
        await console.Output.WriteLineAsync($"Table:       {entry.TableName}");
        await console.Output.WriteLineAsync($"Limit:       {entry.LimitNumber}");
        await console.Output.WriteLineAsync($"Output:      {entry.DefaultOutputMode?.ToString().ToLowerInvariant() ?? "-"}");
        await console.Output.WriteLineAsync($"Title:       {entry.DefaultDisplayTitle ?? "-"}");
        await console.Output.WriteLineAsync($"Placeholders:{(placeholders.Count == 0 ? " (无)" : " " + string.Join(", ", placeholders))}");
        await console.Output.WriteLineAsync($"Created:     {entry.CreatedAt:yyyy-MM-dd HH:mm:ss}");
        await console.Output.WriteLineAsync($"Updated:     {entry.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
        await console.Output.WriteLineAsync("SQL:");
        await console.Output.WriteLineAsync(entry.SqlContent);
        await console.Output.WriteLineAsync();
        await console.Output.WriteLineAsync("示例命令:");
        await console.Output.WriteLineAsync($"  {BuildExampleCommand(entry, placeholders)}");
    }

    private static string BuildExampleCommand(QuickQueryEntry entry, IReadOnlyList<string> placeholders)
    {
        var cmd = $"archery quick-query {entry.Name}";
        if (placeholders.Count > 0)
            cmd = $"{cmd} {string.Join(" ", placeholders.Select(p => $"--param {p}=<value>"))}";

        var outputFlag = entry.DefaultOutputMode switch
        {
            Archery.Core.Config.OutputMode.Display => "--display",
            Archery.Core.Config.OutputMode.File => "--file",
            Archery.Core.Config.OutputMode.Full => "--full",
            _ => null
        };

        if (outputFlag is not null)
            cmd = $"{cmd} {outputFlag}";

        if (entry.DefaultOutputMode == Archery.Core.Config.OutputMode.Display && !string.IsNullOrWhiteSpace(entry.DefaultDisplayTitle))
            cmd = $"{cmd} --title \"{entry.DefaultDisplayTitle}\"";

        return cmd;
    }
}

[Command("quick-query show", Description = "查看快捷查询详情")]
public partial class QuickQueryShowCommand : QuickQueryShowCommandBase;

public abstract partial class QuickQueryAddCommandBase : QuickQueryManageOptionsBase, ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    public required QuickQueryService QuickQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = QuickQueryService.Load();
        var entry = new QuickQueryEntry
        {
            Name = Name,
            Description = Desc ?? "",
            InstanceName = Instance ?? "",
            DbName = Db ?? "",
            SchemaName = Schema ?? "",
            TableName = Table ?? "",
            SqlContent = Sql ?? "",
            LimitNumber = Limit ?? 100,
            DefaultOutputMode = Output is null ? null : QuickQueryService.ParseOutputMode(Output),
            DefaultDisplayTitle = Title
        };

        QuickQueryService.Add(store, entry);
        await console.Output.WriteLineAsync($"快捷查询已添加: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}

[Command("quick-query add", Description = "新增快捷查询")]
public partial class QuickQueryAddCommand : QuickQueryAddCommandBase;

public abstract partial class QuickQuerySetCommandBase : QuickQueryManageOptionsBase, ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    public required QuickQueryService QuickQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = QuickQueryService.Load();
        QuickQueryService.Update(store, Name, entry =>
        {
            if (Desc is not null) entry.Description = Desc;
            if (Instance is not null) entry.InstanceName = Instance;
            if (Db is not null) entry.DbName = Db;
            if (Sql is not null) entry.SqlContent = Sql;
            if (Schema is not null) entry.SchemaName = Schema;
            if (Table is not null) entry.TableName = Table;
            if (Limit.HasValue) entry.LimitNumber = Limit.Value;
            if (Output is not null) entry.DefaultOutputMode = QuickQueryService.ParseOutputMode(Output);
            if (Title is not null) entry.DefaultDisplayTitle = Title;
        });

        await console.Output.WriteLineAsync($"快捷查询已更新: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}

[Command("quick-query set", Description = "更新快捷查询")]
public partial class QuickQuerySetCommand : QuickQuerySetCommandBase;

public abstract partial class QuickQueryRemoveCommandBase : ICommand
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    public required QuickQueryService QuickQueryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var store = QuickQueryService.Load();
        QuickQueryService.Remove(store, Name);
        await console.Output.WriteLineAsync($"快捷查询已删除: {Name}");
        await console.Output.WriteLineAsync("已保存。运行 archery init --force 可刷新 Agent skill 目录。");
    }
}

[Command("quick-query remove", Description = "删除快捷查询")]
public partial class QuickQueryRemoveCommand : QuickQueryRemoveCommandBase;

public abstract partial class QuickQueryRunCommandBase : QueryOutputOptionsBase, ICommand
{
    [CommandOption("sql", Description = "覆盖 SQL")]
    public string? Sql { get; set; }

    [CommandOption("limit", Description = "覆盖行数上限")]
    public int? Limit { get; set; }

    [CommandOption("param", Description = "占位符参数 key=value，可多次传入")]
    public IReadOnlyList<string>? Param { get; set; }

    public required QuickQueryRunService QuickQueryRunService { get; set; }

    protected abstract string GetQueryName();

    public async ValueTask ExecuteAsync(IConsole console)
    {
        await QuickQueryRunService.ExecuteAsync(new QuickQueryRunOptions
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

[Command("quick-query run", Description = "执行快捷查询")]
public partial class QuickQueryRunCommand : QuickQueryRunCommandBase
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    protected override string GetQueryName() => Name;
}

[Command("quick-query", Description = "执行快捷查询（按名称简写）")]
public partial class QuickQueryShorthandCommand : QuickQueryRunCommandBase
{
    [CommandParameter(0, Name = "name", Description = "快捷查询名称")]
    public required string Name { get; set; }

    protected override string GetQueryName() => Name;
}
