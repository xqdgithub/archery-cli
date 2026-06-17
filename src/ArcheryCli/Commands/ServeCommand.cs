using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using System.Diagnostics;
using ArcheryCli.Services;
using ArcheryCli.Utils;

namespace ArcheryCli.Commands;

[Command("serve", Description = "启动 Display 服务")]
public partial class ServeCommand : ICommand
{
    [CommandOption("port", Description = "服务端口")]
    public int Port { get; set; } = 5100;

    [CommandOption("embed", Description = "同进程内嵌模式")]
    public bool Embed { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var url = $"http://localhost:{Port}";

        if (Embed)
        {
            // Embed 模式: 在当前 CLI 进程内启动 WebApplication
            await console.Output.WriteLineAsync($"Embed 模式: 在当前进程启动 Display 服务 {url}");
            var embedHost = new DisplayEmbedHost();
            
            var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };
            
            try
            {
                await embedHost.StartAsync(Port, cts.Token);
                await console.Output.WriteLineAsync($"Display 服务已启动: {url}");
                await console.Output.WriteLineAsync("按 Ctrl+C 退出");
                
                // 等待 Ctrl+C 信号
                await Task.Delay(-1, cts.Token);
            }
            catch (OperationCanceledException)
            {
                await console.Output.WriteLineAsync("正在停止 Display 服务...");
            }
            finally
            {
                await embedHost.StopAsync(CancellationToken.None);
                await console.Output.WriteLineAsync("Display 服务已停止");
            }
            return;
        }

        // 独立进程模式: 启动已发布的 ArcheryDisplay 可执行文件
        var displayExe = DisplayPathHelper.FindDisplayExecutable();
        if (displayExe is null)
        {
            await console.Error.WriteLineAsync("错误: 找不到 ArcheryDisplay 可执行文件");
            await console.Error.WriteLineAsync("请先发布: dotnet publish src/ArcheryDisplay -c Release");
            await console.Error.WriteLineAsync("或将 archery-display.exe 放在 archery 同目录下");
            return;
        }

        await console.Output.WriteLineAsync($"启动 Display 服务: {url}");
        await console.Output.WriteLineAsync($"可执行文件: {displayExe}");

        var psi = new ProcessStartInfo(displayExe, $"--urls {url}")
        {
            UseShellExecute = true
        };
        Process.Start(psi);
        
        await console.Output.WriteLineAsync("Display 服务已启动，按 Ctrl+C 退出");
        
        // Wait for kill signal
        var tcs = new TaskCompletionSource();
        Console.CancelKeyPress += (s, e) => { e.Cancel = true; tcs.TrySetResult(); };
        await tcs.Task;
    }
}