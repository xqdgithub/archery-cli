using Archery.Core.Config;
using Archery.Core.History;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("history ls", Description = "查询历史记录")]
public partial class HistoryLsCommand : ICommand
{
    [CommandOption("instance", Description = "实例名称")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public string? Db { get; set; }

    [CommandOption("limit", Description = "返回条数")]
    public int Limit { get; set; } = 50;

    public required ConfigService ConfigService { get; set; }
    public required ArcheryHistoryService HistoryService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var history = await HistoryService.GetQueryHistoryAsync(config.Username, password, Instance, Db, Limit);
        await CommandOutputHelper.WriteJsonAsync(console, new { count = history.Count, history });
    }
}
