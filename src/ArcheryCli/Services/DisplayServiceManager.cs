using System.Diagnostics;
using ArcheryCli.Utils;

namespace ArcheryCli.Services;

/// <summary>
/// Display 服务生命周期管理：自动检测服务可达性，不可达时自动启动。
/// 启动策略优先级：独立进程 archery-display.exe > embed 同进程
/// </summary>
public class DisplayServiceManager
{
    private readonly HttpClient _healthClient = new() { Timeout = TimeSpan.FromSeconds(3) };
    private Process? _displayProcess;
    private static DisplayEmbedHost? _embedHost;

    /// <summary>
    /// 确保 Display 服务可达。不可达时尝试自动启动。
    /// 返回 true 表示服务可用，false 表示无法启动。
    /// </summary>
    public async Task<bool> EnsureAvailableAsync(string displayServiceUrl, bool preferEmbed = false)
    {
        if (await IsReachableAsync(displayServiceUrl)) return true;

        var port = ExtractPort(displayServiceUrl);

        // 优先启动独立进程 archery-display.exe
        if (!preferEmbed)
        {
            var exePath = DisplayPathHelper.FindDisplayExecutable();
            if (exePath is not null)
            {
                var psi = new ProcessStartInfo(exePath, $"--urls http://localhost:{port}")
                {
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Minimized
                };
                _displayProcess = Process.Start(psi);
                
                if (_displayProcess is not null)
                {
                    // 等待服务就绪（最多 10 秒）
                    for (var i = 0; i < 20; i++)
                    {
                        await Task.Delay(500);
                        if (await IsReachableAsync(displayServiceUrl)) return true;
                    }
                }
            }
        }

        // 独立进程失败，尝试 embed 模式
        if (_embedHost is null)
        {
            try
            {
                _embedHost = new DisplayEmbedHost();
                await _embedHost.StartAsync(port, CancellationToken.None);
                
                // 等待服务就绪（最多 5 秒）
                for (var i = 0; i < 10; i++)
                {
                    await Task.Delay(500);
                    if (await IsReachableAsync(displayServiceUrl)) return true;
                }
            }
            catch
            {
                _embedHost = null;
            }
        }

        return await IsReachableAsync(displayServiceUrl);
    }

    /// <summary>
    /// 检查 Display 服务健康状态（异步）  
    /// </summary>
    public async Task<bool> IsReachableAsync(string displayServiceUrl)
    {
        try
        {
            var response = await _healthClient.GetAsync(displayServiceUrl + "/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 同步兼容版本（仅用于非关键路径，避免死锁风险）
    /// </summary>
    [Obsolete("使用 IsReachableAsync 替代，同步阻塞可能导致死锁")]
    public bool IsReachable(string displayServiceUrl)
        => IsReachableAsync(displayServiceUrl).GetAwaiter().GetResult();

    /// <summary>
    /// 停止自动启动的 Display 进程（不停止用户手动启动的）
    /// </summary>
    public void StopAutoStarted()
    {
        if (_displayProcess is not null && !_displayProcess.HasExited)
        {
            try { _displayProcess.Kill(); } catch { }
            _displayProcess = null;
        }
    }

    /// <summary>
    /// 从 URL 提取端口，默认 5100
    /// </summary>
    private static int ExtractPort(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Port > 0 ? uri.Port : 5100;
        }
        catch
        {
            return 5100;
        }
    }
}