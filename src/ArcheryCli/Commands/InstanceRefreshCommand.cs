using Archery.Core.Config;
using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("instance refresh", Description = "全量刷新实例/库缓存")]
public partial class InstanceRefreshCommand : ICommand
{
    [CommandOption("force", Description = "强制刷新（忽略 TTL）")]
    public bool Force { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required InstanceCatalogService CatalogService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;

        if (!Force)
        {
            var config = ConfigService.Load();
            var existing = CatalogService.LoadCatalog();
            if (!CatalogService.IsStale(existing, config))
            {
                await CommandOutputHelper.WriteJsonAsync(console, new
                {
                    refreshed = 0,
                    message = "缓存仍有效，使用 --force 强制刷新",
                    updatedAt = existing!.UpdatedAt,
                    expiresAt = existing.ExpiresAt
                });
                return;
            }
        }

        var result = await CatalogService.RefreshAsync();
        await CommandOutputHelper.WriteJsonAsync(console, result);
    }
}
