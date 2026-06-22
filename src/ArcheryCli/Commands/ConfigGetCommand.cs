using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Config;

namespace ArcheryCli.Commands;

[Command("config get", Description = "查看当前配置")]
public partial class ConfigGetCommand : ICommand
{
    [CommandOption("show-password", Description = "显示密码明文")]
    public bool ShowPassword { get; set; }

    public required ConfigService ConfigService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var config = ConfigService.Load();
        await console.Output.WriteLineAsync("Host:              " + config.Host);
        await console.Output.WriteLineAsync("Username:          " + config.Username);
        await console.Output.WriteLineAsync("Password:          " + (ShowPassword ? ConfigService.GetDecryptedPassword(config) : "****"));
        await console.Output.WriteLineAsync("DisplayServiceUrl: " + config.DisplayServiceUrl);
        await console.Output.WriteLineAsync("DefaultInstance:   " + config.DefaultInstance);
        await console.Output.WriteLineAsync("DefaultDb:         " + config.DefaultDb);
        await console.Output.WriteLineAsync("DefaultOutputMode: " + config.DefaultOutputMode);
        await console.Output.WriteLineAsync("InstanceInclude:   " + string.Join(", ", config.InstanceIncludeList));
        await console.Output.WriteLineAsync("InstanceExclude:   " + string.Join(", ", config.InstanceExcludeList));
        await console.Output.WriteLineAsync("CatalogCacheTtlDays: " + config.CatalogCacheTtlDays);
    }
}
