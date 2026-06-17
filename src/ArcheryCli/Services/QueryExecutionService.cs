using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using Archery.Core.Config;
using Archery.Core.Display;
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
    public bool Display { get; init; }
    public OutputMode? EntryDefaultOutputMode { get; init; }
    public string? SessionId { get; init; }
    public string? Title { get; init; }
    public IReadOnlyList<string>? CustomInfo { get; init; }
    public string Source { get; init; } = "CLI";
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
    public required DisplayClient DisplayClient { get; set; }
    public required DisplayServiceManager DisplayServiceManager { get; set; }

    public async Task ExecuteAsync(QueryExecutionRequest request, IConsole console)
    {
        var config = ConfigService.Load();
        var password = ConfigService.GetDecryptedPassword(config);

        var response = await QueryService.QueryAsync(request.QueryParams, config.Username, password);
        var filePath = await ResultService.SaveResultAsync(response);

        var outputMode = ResolveOutputMode(request, config);

        switch (outputMode)
        {
            case OutputMode.Full:
                await console.Output.WriteLineAsync(JsonSerializer.Serialize(response, OutputJsonOpts));
                break;

            case OutputMode.File:
                await console.Output.WriteLineAsync(filePath);
                break;

            case OutputMode.Display:
                await WriteDisplayOutputAsync(request, config, response, filePath, console);
                break;
        }
    }

    private static OutputMode ResolveOutputMode(QueryExecutionRequest request, ArcheryConfig config)
    {
        if (request.Full) return OutputMode.Full;
        if (request.File) return OutputMode.File;
        if (request.Display) return OutputMode.Display;
        if (request.EntryDefaultOutputMode.HasValue) return request.EntryDefaultOutputMode.Value;
        return config.DefaultOutputMode;
    }

    private async Task WriteDisplayOutputAsync(
        QueryExecutionRequest request,
        ArcheryConfig config,
        QueryResponse response,
        string filePath,
        IConsole console)
    {
        if (!await DisplayServiceManager.EnsureAvailableAsync(config.DisplayServiceUrl))
        {
            await console.Output.WriteLineAsync("FilePath: " + filePath);
            await console.Output.WriteLineAsync("[警告] Display 服务不可达，且无法自动启动（请检查 archery-display 是否在同级目录）");
            return;
        }

        var context = new QueryContext
        {
            InstanceName = request.QueryParams.InstanceName,
            DbName = request.QueryParams.DbName,
            SchemaName = request.QueryParams.SchemaName,
            TableName = request.QueryParams.TableName,
            SqlContent = request.QueryParams.SqlContent,
            LimitNumber = request.QueryParams.LimitNumber,
            Source = request.Source
        };

        var customInfo = new Dictionary<string, string>();
        if (request.CustomInfo is not null)
        {
            foreach (var item in request.CustomInfo)
            {
                var parts = item.Split('=', 2);
                if (parts.Length == 2)
                    customInfo[parts[0].Trim()] = parts[1].Trim();
            }
        }

        var renderRequest = new RenderRequest
        {
            SessionId = request.SessionId,
            Title = request.Title ?? $"查询-{DateTime.Now:yyyyMMdd_HHmmss}",
            Data = response,
            Context = context,
            CustomInfo = customInfo
        };

        var result = await DisplayClient.RenderAsync(config.DisplayServiceUrl, renderRequest);
        if (result is not null)
        {
            result.FilePath = filePath;
            await console.Output.WriteLineAsync("FilePath: " + filePath);
            await console.Output.WriteLineAsync("SessionId: " + result.SessionId);
            await console.Output.WriteLineAsync("URL: " + result.Url);
            try { Process.Start(new ProcessStartInfo(result.Url) { UseShellExecute = true }); } catch { }
        }
        else
        {
            await console.Output.WriteLineAsync("FilePath: " + filePath);
            await console.Output.WriteLineAsync("[警告] Display 服务不可达，结果已保存到文件");
        }
    }
}
