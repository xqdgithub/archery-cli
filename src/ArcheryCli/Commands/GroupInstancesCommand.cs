using Archery.Core.Config;
using Archery.Core.Instance;
using ArcheryCli.Utils;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace ArcheryCli.Commands;

[Command("group instances", Description = "列出资源组下的实例")]
public partial class GroupInstancesCommand : ICommand
{
    [CommandParameter(0, Name = "group", Description = "资源组名称")]
    public required string Group { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryInstanceService InstanceService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (!await CommandOutputHelper.EnsureCredentialsAsync(ConfigService, console)) return;
        var (config, password) = CommandOutputHelper.LoadCredentials(ConfigService);
        var instances = await InstanceService.GetGroupInstancesAsync(Group, config.Username, password);
        await CommandOutputHelper.WriteJsonAsync(console, new { groupName = Group, count = instances.Count, instances });
    }
}
