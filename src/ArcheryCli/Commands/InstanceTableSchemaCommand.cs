using Archery.Core.Config;
using Archery.Core.Instance;
using Archery.Core.Query;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance table-schema", Description = "查看表结构（DESCRIBE 结果，实时 API）")]
public partial class InstanceTableSchemaCommand : ICommand
{
    [CommandParameter(0, Name = "instance", Description = "实例名称（可省略，按 --db 从缓存解析）")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public required string Db { get; set; }

    [CommandOption("table", Description = "表名")]
    public required string Table { get; set; }

    [CommandOption("schema", Description = "Schema 名")]
    public string? Schema { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryInstanceService InstanceService { get; set; }
    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console))
            return;

        try
        {
            var instance = Instance;
            if (string.IsNullOrWhiteSpace(instance))
            {
                var catalog = await CatalogService.GetCatalogAsync();
                instance = CatalogService.ResolveInstance(catalog, Db, null);
            }

            var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
            var response = await InstanceService.DescribeTableAsync(
                instance, Db, Table, config.Username, password, Schema);

            if (!QueryResultParser.IsSuccess(response))
            {
                await console.Error.WriteLineAsync("错误: " + (string.IsNullOrEmpty(response.Msg) ? "获取表结构失败" : response.Msg));
                return;
            }

            await CommandOutputHelper.WriteJsonAsync(console, response);
        }
        catch (Exception ex)
        {
            await console.Error.WriteLineAsync("错误: " + ex.Message);
        }
    }
}
