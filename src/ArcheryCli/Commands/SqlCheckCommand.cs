using Archery.Core.Config;
using Archery.Core.SqlAudit;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("sql check", Description = "检查 SQL 语法")]
public partial class SqlCheckCommand : ICommand
{
    [CommandOption("instance", Description = "实例名称")]
    public required string Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public string Db { get; set; } = "";

    [CommandOption("sql", Description = "SQL 内容")]
    public required string Sql { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcherySqlAuditService SqlAuditService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var result = await SqlAuditService.CheckAsync(Sql, Instance, Db, config.Username, password);
        await CommandOutputHelper.WriteJsonAsync(console, new { success = true, checkResult = result });
    }
}
