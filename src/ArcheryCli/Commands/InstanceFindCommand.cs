using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance find", Description = "按库名反查实例")]
public partial class InstanceFindCommand : ICommand
{
    [CommandOption("db", Description = "数据库名")]
    public required string Db { get; set; }

    [CommandOption("refresh", Description = "过期时自动刷新")]
    public bool Refresh { get; set; } = true;

    [CommandOption("table", Description = "表格输出")]
    public bool Table { get; set; }

    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var catalog = await CatalogService.GetCatalogAsync(Refresh);
        var instances = CatalogService.FindInstancesByDb(catalog, Db);

        if (Table)
        {
            foreach (var inst in instances)
                await console.Output.WriteLineAsync(inst);
            return;
        }

        await CommandOutputHelper.WriteJsonAsync(console, new
        {
            db = Db,
            count = instances.Count,
            instances
        });
    }
}
