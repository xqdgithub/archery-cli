using Archery.Core.Config;
using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance tables", Description = "列出实例下数据库的所有表（实时 API）")]
public partial class InstanceTablesCommand : ICommand
{
    [CommandParameter(0, Name = "instance", Description = "实例名称（可省略，按 --db 从缓存解析）")]
    public string? Instance { get; set; }

    [CommandOption("db", Description = "数据库名")]
    public required string Db { get; set; }

    [CommandOption("schema", Description = "Schema 名")]
    public string? Schema { get; set; }

    [CommandOption("resource-type", Description = "资源类型")]
    public string ResourceType { get; set; } = "table";

    [CommandOption("table", Description = "表格输出")]
    public bool Table { get; set; }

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
            var tables = await InstanceService.GetTablesAsync(
                instance, Db, config.Username, password, ResourceType, Schema);

            if (Table)
            {
                foreach (var name in tables)
                    await console.Output.WriteLineAsync(name);
                return;
            }

            await CommandOutputHelper.WriteJsonAsync(console, new
            {
                instanceName = instance,
                dbName = Db,
                schemaName = Schema ?? "",
                resourceType = ResourceType,
                count = tables.Count,
                tables
            });
        }
        catch (Exception ex)
        {
            await console.Error.WriteLineAsync("错误: " + ex.Message);
        }
    }
}
