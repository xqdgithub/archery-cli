using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Config;
using Archery.Core.Result;
using Archery.Core.Display;
using Archery.Core.Models;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

[Command("display", Description = "将结果文件推送至 Display 服务")]
public partial class DisplayCommand : ICommand
{
    // 中文不编码
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    [CommandParameter(0, Name = "source", Description = "结果文件路径或 JSON 字符串")]
    public required string Source { get; set; }

    [CommandOption("session-id", Description = "更新已有 Tab")]
    public string? SessionId { get; set; }

    [CommandOption("title", Description = "Tab 标题")]
    public string? Title { get; set; }

    [CommandOption("custom-info", Description = "自定义额外信息 (key=value, 可多次传入)")]
    public IReadOnlyList<string>? CustomInfo { get; set; }

    public required ConfigService ConfigService { get; set; }
    public required ResultService ResultService { get; set; }
    public required DisplayClient DisplayClient { get; set; }
    public required DisplayServiceManager DisplayServiceManager { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var config = ConfigService.Load();
        QueryResponse? response;

        if (System.IO.File.Exists(Source))
            response = await ResultService.ReadResultAsync(Source);
        else
            response = JsonSerializer.Deserialize<QueryResponse>(Source, JsonOpts);

        if (response is null)
        {
            await console.Error.WriteLineAsync("错误: 无法解析输入数据");
            return;
        }

        var customInfo = new Dictionary<string, string>();
        if (CustomInfo is not null)
            foreach (var item in CustomInfo)
            {
                var parts = item.Split('=', 2);
                if (parts.Length == 2) customInfo[parts[0].Trim()] = parts[1].Trim();
            }

        var request = new RenderRequest { SessionId = SessionId, Title = Title, Data = response, CustomInfo = customInfo };

        // 确保 Display 服务可用（不可达时自动启动）
        if (!await DisplayServiceManager.EnsureAvailableAsync(config.DisplayServiceUrl))
        {
            await console.Error.WriteLineAsync("错误: Display 服务不可达，且无法自动启动（请检查 archery-display 是否在同级目录）");
            return;
        }

        var result = await DisplayClient.RenderAsync(config.DisplayServiceUrl, request);
        if (result is not null)
        {
            await console.Output.WriteLineAsync("SessionId: " + result.SessionId);
            await console.Output.WriteLineAsync("URL: " + result.Url);
            try { Process.Start(new ProcessStartInfo(result.Url) { UseShellExecute = true }); } catch { }
        }
        else { await console.Error.WriteLineAsync("错误: Display 服务不可达"); }
    }
}
