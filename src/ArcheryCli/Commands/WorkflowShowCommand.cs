using Archery.Core.Config;
using Archery.Core.Workflow;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("workflow show", Description = "查看工单详情")]
public partial class WorkflowShowCommand : ICommand
{
    [CommandParameter(0, Name = "id", Description = "工单 ID")]
    public int Id { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryWorkflowService WorkflowService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var workflow = await WorkflowService.GetWorkflowDetailAsync(Id, config.Username, password);
        await CommandOutputHelper.WriteJsonAsync(console, new { success = true, workflow });
    }
}
