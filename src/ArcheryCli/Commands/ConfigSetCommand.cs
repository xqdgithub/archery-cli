using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using Archery.Core.Config;

namespace ArcheryCli.Commands;

[Command("config set", Description = "设置 Archery 连接配置")]
public partial class ConfigSetCommand : ICommand
{
    [CommandOption("host", Description = "Archery 服务地址")]
    public string? Host { get; set; }

    [CommandOption("username", Description = "登录用户名")]
    public string? Username { get; set; }

    [CommandOption("password", Description = "登录密码")]
    public string? Password { get; set; }

    [CommandOption("display-url", Description = "Display 服务地址")]
    public string? DisplayUrl { get; set; }

    [CommandOption("default-instance", Description = "默认实例名")]
    public string? DefaultInstance { get; set; }

    [CommandOption("default-db", Description = "默认数据库名")]
    public string? DefaultDb { get; set; }

    [CommandOption("instance-include", Description = "实例白名单（逗号分隔）")]
    public string? InstanceInclude { get; set; }

    [CommandOption("instance-exclude", Description = "实例黑名单（逗号分隔）")]
    public string? InstanceExclude { get; set; }

    [CommandOption("catalog-ttl-days", Description = "实例缓存 TTL 天数")]
    public int? CatalogTtlDays { get; set; }

    public required ConfigService ConfigService { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var config = ConfigService.Load();

        if (Host is not null) config.Host = Host;
        if (Username is not null) config.Username = Username;
        if (Password is not null) config.EncryptedPassword = Password;
        if (DisplayUrl is not null) config.DisplayServiceUrl = DisplayUrl;
        if (DefaultInstance is not null) config.DefaultInstance = DefaultInstance;
        if (DefaultDb is not null) config.DefaultDb = DefaultDb;
        if (InstanceInclude is not null)
            config.InstanceIncludeList = InstanceFilterHelper.NormalizeList([InstanceInclude]);
        if (InstanceExclude is not null)
            config.InstanceExcludeList = InstanceFilterHelper.NormalizeList([InstanceExclude]);
        if (CatalogTtlDays.HasValue) config.CatalogCacheTtlDays = CatalogTtlDays.Value;

        ConfigService.Save(config);
        await console.Output.WriteLineAsync("配置已保存到: " + ConfigService.GetConfigFilePath());
    }
}
