using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance ls", Description = "列出缓存中的实例")]
public partial class InstanceLsCommand : ICommand
{
    [CommandOption("db-type", Description = "按数据库类型过滤")]
    public string? DbType { get; set; }

    [CommandOption("refresh", Description = "过期时自动刷新")]
    public bool Refresh { get; set; } = true;

    [CommandOption("table", Description = "表格输出")]
    public bool Table { get; set; }

    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var catalog = await CatalogService.GetCatalogAsync(Refresh);
        var instances = CatalogService.GetInstancesFromCatalog(catalog, DbType);

        if (Table)
        {
            await console.Output.WriteLineAsync($"{"INSTANCE",-30} {"DB_TYPE",-12} {"DATABASES"}");
            foreach (var inst in instances)
                await console.Output.WriteLineAsync($"{inst.InstanceName,-30} {inst.DbType,-12} {inst.Databases.Count}");
            return;
        }

        await CommandOutputHelper.WriteJsonAsync(console, new
        {
            count = instances.Count,
            updatedAt = catalog.UpdatedAt,
            expiresAt = catalog.ExpiresAt,
            instances
        });
    }
}
