using System.Text.Encodings.Web;
using System.Text.Json;
using Archery.Core.Config;
using CliFx.Infrastructure;

namespace ArcheryCli.Utils;

public static class CommandOutputHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public static async Task<bool> EnsureCredentialsAsync(ConfigService configService, IConsole console)
    {
        var config = configService.Load();
        var error = configService.ValidateCredentials(config);
        if (error is null) return true;
        await console.Error.WriteLineAsync("错误: " + error);
        return false;
    }

    public static async Task WriteJsonAsync(IConsole console, object data)
        => await console.Output.WriteLineAsync(JsonSerializer.Serialize(data, JsonOpts));

    public static (ArcheryConfig Config, string Password) LoadCredentials(ConfigService configService)
    {
        var config = configService.Load();
        var error = configService.ValidateCredentials(config);
        if (error is not null) throw new InvalidOperationException(error);
        return (config, configService.GetDecryptedPassword(config));
    }
}
