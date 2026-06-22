using Archery.Core.Config;
using Archery.Core.Workflow;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("workflow check", Description = "提交前检查 DDL/DML SQL")]
public partial class WorkflowCheckCommand : ICommand
{
    [CommandOption("group", Description = "资源组名称")]
    public required string Group { get; set; }

    [CommandOption("instance", Description = "实例名称")]
    public required string Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public required string Db { get; set; }

    [CommandOption("sql", Description = "SQL 内容")]
    public required string Sql { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryWorkflowService WorkflowService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var result = await WorkflowService.CheckSqlForWorkflowAsync(
            Group, Instance, Db, Sql, config.Username, password);
        await CommandOutputHelper.WriteJsonAsync(console, new
        {
            success = true,
            isCritical = result.TryGetProperty("is_critical", out var c) && c.GetBoolean(),
            checkResult = result
        });
    }
}
