using Archery.Core.Config;
using Archery.Core.Workflow;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("workflow submit", Description = "提交 SQL 工单（form 优先）")]
public partial class WorkflowSubmitCommand : ICommand
{
    [CommandOption("name", Description = "工单名称")]
    public required string Name { get; set; }

    [CommandOption("group", Description = "资源组名称")]
    public required string Group { get; set; }

    [CommandOption("instance", Description = "实例名称")]
    public required string Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public required string Db { get; set; }

    [CommandOption("sql", Description = "SQL 内容")]
    public required string Sql { get; set; }

    [CommandOption("backup", Description = "执行前备份")]
    public bool Backup { get; set; } = true;

    [CommandOption("no-backup", Description = "不备份")]
    public bool NoBackup { get; set; }

    [CommandOption("demand-url", Description = "需求链接")]
    public string? DemandUrl { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryWorkflowService WorkflowService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var isBackup = NoBackup ? false : Backup;
        var result = await WorkflowService.SubmitWorkflowAsync(
            Name, Group, Instance, Db, Sql, config.Username, password, isBackup, DemandUrl ?? "");
        await CommandOutputHelper.WriteJsonAsync(console, new { success = true, workflowName = Name, result });
    }
}
