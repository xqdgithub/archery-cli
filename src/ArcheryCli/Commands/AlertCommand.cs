using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Query;
using Archery.Core.Config;
using Archery.Core.Result;
using Archery.Core.Display;
using Archery.Core.Models;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

[Command("alert", Description = "查询告警总览")]
public partial class AlertCommand : ICommand
{
    // 紧凑 + 中文不编码（CLI 输出减少 token）
    private static readonly JsonSerializerOptions OutputJsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    [CommandParameter(0, Name = "timeStart", Description = "开始时间，格式 yyyy-MM-dd HH:mm:ss")]
    public required string TimeStart { get; set; }

    [CommandParameter(1, Name = "timeEnd", Description = "结束时间，格式 yyyy-MM-dd HH:mm:ss")]
    public required string TimeEnd { get; set; }

    [CommandOption("full", Description = "输出完整 JSON")]
    public bool Full { get; set; }

    [CommandOption("file", Description = "保存到文件并输出路径")]
    public bool File { get; set; }

    [CommandOption("display", Description = "推送 Display 服务")]
    public bool Display { get; set; }

    [CommandOption("session-id", Description = "更新已有 Tab")]
    public string? SessionId { get; set; }

    [CommandOption("title", Description = "Tab 标题")]
    public string? Title { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ArcheryQueryService QueryService { get; set; }
    public required ResultService ResultService { get; set; }
    public required DisplayClient DisplayClient { get; set; }
    public required DisplayServiceManager DisplayServiceManager { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var config = ConfigService.Load();
        var credentialError = ConfigService.ValidateCredentials(config);
        if (credentialError is not null)
        {
            await console.Error.WriteLineAsync("错误: " + credentialError);
            return;
        }

        var password = ConfigService.GetDecryptedPassword(config);

        var response = await QueryService.QueryAlertAsync(TimeStart, TimeEnd, config.Username, password);
        var filePath = await ResultService.SaveResultAsync(response);

        var outputMode = Full ? OutputMode.Full : File ? OutputMode.File : Display ? OutputMode.Display : config.DefaultOutputMode;

        switch (outputMode)
        {
            case OutputMode.Full:
                await console.Output.WriteLineAsync(JsonSerializer.Serialize(response, OutputJsonOpts));
                break;
            case OutputMode.File:
                await console.Output.WriteLineAsync(filePath);
                break;
            case OutputMode.Display:
                // 确保 Display 服务可用（不可达时自动启动）
                if (!await DisplayServiceManager.EnsureAvailableAsync(config.DisplayServiceUrl))
                {
                    await console.Output.WriteLineAsync("FilePath: " + filePath);
                    await console.Output.WriteLineAsync("[警告] Display 服务不可达，且无法自动启动（请检查 archery-display 是否在同级目录）");
                    break;
                }

                var context = new QueryContext { InstanceName = "RZ_BJ_OPS_ADMIN", DbName = "devops_center", SqlContent = "告警总览查询", Source = "CLI" };
                var request = new RenderRequest { SessionId = SessionId, Title = Title ?? $"告警-{DateTime.Now:yyyyMMdd_HHmmss}", Data = response, Context = context };
                var result = await DisplayClient.RenderAsync(config.DisplayServiceUrl, request);
                if (result is not null)
                {
                    result.FilePath = filePath;
                    await console.Output.WriteLineAsync("FilePath: " + filePath);
                    await console.Output.WriteLineAsync("SessionId: " + result.SessionId);
                    await console.Output.WriteLineAsync("URL: " + result.Url);
                    try { Process.Start(new ProcessStartInfo(result.Url) { UseShellExecute = true }); } catch { }
                }
                else { await console.Output.WriteLineAsync("FilePath: " + filePath + "\n[警告] Display 服务不可达"); }
                break;
        }
    }
}
