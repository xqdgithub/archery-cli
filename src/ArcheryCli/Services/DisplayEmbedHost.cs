using Archery.Core.Models;
using ArcheryDisplay.Components;
using ArcheryDisplay.Extensions;
using ArcheryDisplay.Services;
using ArcheryDisplay.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ArcheryCli.Services;

/// <summary>
/// CLI 进程内嵌 Display 服务 — 同进程 WebApplication
/// 共享 DI 容器和认证服务，CLI 命令可直接调用 SessionManager 而不走 HTTP
/// </summary>
public class DisplayEmbedHost
{
    private WebApplication? _app;

    public async Task StartAsync(int port, CancellationToken ct, int maxSessions = 100, int sessionTtlMinutes = 30)
    {
        // 单文件发布时 Assembly.Location 返回空字符串，必须使用 AppContext.BaseDirectory
        var contentRoot = AppContext.BaseDirectory;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = contentRoot,
            WebRootPath = Path.Combine(contentRoot, "wwwroot")
        });
        builder.WebHost.UseUrls($"http://localhost:{port}");
        builder.WebHost.UseStaticWebAssets();

        // 注册 AntDesign + Blazor Server + SignalR
        builder.Services.AddAntDesign();
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddCors();
        builder.Services.AddSignalR();

        // 注册业务服务（与独立 Display 相同）
        builder.Services.AddSingleton(sp =>
        {
            var sm = new SessionManager
            {
                MaxSessions = maxSessions,
                SessionTtl = TimeSpan.FromMinutes(sessionTtlMinutes)
            };
            return sm;
        });
        builder.Services.AddSingleton<ExportService>();
        builder.Services.AddSingleton<DisplayNotificationService>();

        _app = builder.Build();

        // CORS + Anti-forgery
        _app.UseCors(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
        _app.UseAntiforgery();

        _app.MapDisplayStaticAssets(contentRoot);
        _app.MapDisplayApi(port);
        _app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

        // 后台启动，不阻塞 CLI
        await _app.StartAsync(ct);
    }

    public async Task StopAsync(CancellationToken ct)
    {
        if (_app != null)
            await _app.StopAsync(ct);
    }

    /// <summary>
    /// CLI 命令在 embed 模式下直接调用 SessionManager，不走 HTTP
    /// 仍然通过 SignalR 通知浏览器
    /// </summary>
    public async Task<RenderSession?> CreateSessionAsync(RenderRequest request)
    {
        if (_app == null) return null;
        var sessionManager = _app.Services.GetRequiredService<SessionManager>();
        var session = sessionManager.Create(request);
        // 通过 SignalR 通知浏览器
        var notifier = _app.Services.GetRequiredService<DisplayNotificationService>();
        await notifier.NotifyCreated(session.SessionId, session.Title);
        return session;
    }

    /// <summary>
    /// 同步版本（兼容性保留，内部调用异步版本）
    /// </summary>
    public RenderSession? CreateSession(RenderRequest request)
        => CreateSessionAsync(request).GetAwaiter().GetResult();

    public SessionManager? GetSessionManager()
    {
        if (_app == null) return null;
        return _app.Services.GetRequiredService<SessionManager>();
    }

    public string GetUrl(int port) => $"http://localhost:{port}";
}