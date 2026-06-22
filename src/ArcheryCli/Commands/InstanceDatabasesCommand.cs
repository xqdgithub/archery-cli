using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance databases", Description = "列出实例下的数据库（读缓存）")]
public partial class InstanceDatabasesCommand : ICommand
{
    [CommandParameter(0, Name = "instance", Description = "实例名称")]
    public required string Instance { get; set; }

    [CommandOption("refresh", Description = "过期时自动刷新")]
    public bool Refresh { get; set; } = true;

    [CommandOption("table", Description = "表格输出")]
    public bool Table { get; set; }

    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var catalog = await CatalogService.GetCatalogAsync(Refresh);
        var databases = CatalogService.GetDatabasesFromCatalog(catalog, Instance);

        if (Table)
        {
            foreach (var db in databases)
                await console.Output.WriteLineAsync(db);
            return;
        }

        await CommandOutputHelper.WriteJsonAsync(console, new
        {
            instanceName = Instance,
            count = databases.Count,
            databases
        });
    }
}
