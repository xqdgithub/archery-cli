using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Config;

namespace ArcheryCli.Commands;

[Command("config clear", Description = "清除配置")]
public partial class ConfigClearCommand : ICommand
{
    [CommandOption("keep-host", Description = "保留 host 地址")]
    public bool KeepHost { get; set; }

    public required ConfigService ConfigService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        if (KeepHost)
        {
            var config = ConfigService.Load();
            var oldHost = config.Host;
            ConfigService.Clear();
            config.Host = oldHost;
            ConfigService.Save(config);
            await console.Output.WriteLineAsync("凭据已清除，Host 已保留: " + oldHost);
        }
        else
        {
            ConfigService.Clear();
            await console.Output.WriteLineAsync("配置已全部清除");
        }
    }
}
