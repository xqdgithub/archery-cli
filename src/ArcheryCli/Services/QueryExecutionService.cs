using System.Text.Encodings.Web;
using System.Text.Json;
using Archery.Core.Config;
using Archery.Core.Models;
using Archery.Core.Query;
using Archery.Core.Result;
using CliFx.Infrastructure;

namespace ArcheryCli.Services;

public sealed class QueryExecutionRequest
{
    public required QueryParams QueryParams { get; init; }
    public bool Full { get; init; }
    public bool File { get; init; }
    public OutputMode? EntryDefaultOutputMode { get; init; }
}

public class QueryExecutionService
{
    private static readonly JsonSerializerOptions OutputJsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public required ConfigService ConfigService { get; set; }
    public required ArcheryQueryService QueryService { get; set; }
    public required ResultService ResultService { get; set; }

    public async Task ExecuteAsync(QueryExecutionRequest request, IConsole console)
    {
        var config = ConfigService.Load();
        var password = ConfigService.GetDecryptedPassword(config);

        var response = await QueryService.QueryAsync(request.QueryParams, config.Username, password);
        var filePath = await ResultService.SaveResultAsync(response);

        var outputMode = ResolveOutputMode(request, config);

        switch (outputMode)
        {
            case OutputMode.File:
                await console.Output.WriteLineAsync(filePath);
                break;

            case OutputMode.Full:
            default:
                await console.Output.WriteLineAsync(JsonSerializer.Serialize(response, OutputJsonOpts));
                break;
        }
    }

    private static OutputMode ResolveOutputMode(QueryExecutionRequest request, ArcheryConfig config)
    {
        if (request.Full) return OutputMode.Full;
        if (request.File) return OutputMode.File;
        if (request.EntryDefaultOutputMode.HasValue && Enum.IsDefined(request.EntryDefaultOutputMode.Value))
            return request.EntryDefaultOutputMode.Value;
        return Enum.IsDefined(config.DefaultOutputMode) ? config.DefaultOutputMode : OutputMode.Full;
    }
}
