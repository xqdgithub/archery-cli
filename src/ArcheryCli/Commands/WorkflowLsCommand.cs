using Archery.Core.Config;
using Archery.Core.Workflow;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("workflow ls", Description = "列出 SQL 工单")]
public partial class WorkflowLsCommand : ICommand
{
    [CommandOption("status", Description = "工单状态")]
    public string? Status { get; set; }

    [CommandOption("start", Description = "开始日期 YYYY-MM-DD")]
    public string? Start { get; set; }

    [CommandOption("end", Description = "结束日期 YYYY-MM-DD")]
    public string? End { get; set; }

    [CommandOption("limit", Description = "返回条数")]
    public int Limit { get; set; } = 50;

    public required ConfigService ConfigService { get; set; }
    public required ArcheryWorkflowService WorkflowService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var workflows = await WorkflowService.GetWorkflowListAsync(
            config.Username, password, Status, Start, End, Limit);
        await CommandOutputHelper.WriteJsonAsync(console, new { count = workflows.Count, workflows });
    }
}
