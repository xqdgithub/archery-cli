using Archery.Core.Config;
using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("group ls", Description = "列出资源组")]
public partial class GroupLsCommand : ICommand
{
    public required ConfigService ConfigService { get; set; }
    public required ArcheryInstanceService InstanceService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var groups = await InstanceService.GetResourceGroupsAsync(config.Username, password);
        await CommandOutputHelper.WriteJsonAsync(console, new { count = groups.Count, groups });
    }
}
