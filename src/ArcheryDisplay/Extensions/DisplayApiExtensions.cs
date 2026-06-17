using Archery.Core.Models;
using ArcheryDisplay.Hubs;
using ArcheryDisplay.Services;

namespace ArcheryDisplay.Extensions;

/// <summary>
/// Display 服务 Minimal API 路由统一注册扩展
/// 消除 Program.cs 与 DisplayEmbedHost.cs 之间的路由定义重复
/// </summary>
public static class DisplayApiExtensions
{
    public static void MapDisplayApi(this WebApplication app, int port)
    {
        var baseUrl = $"http://localhost:{port}";

        // 健康检查
        app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

        // 创建渲染会话
        app.MapPost("/api/render", async (RenderRequest request, SessionManager sessions, DisplayNotificationService notifier) =>
        {
            var session = sessions.Create(request);
            await notifier.NotifyCreated(session.SessionId, session.Title);
            return Results.Ok(new RenderResult
            {
                SessionId = session.SessionId,
                Url = $"{baseUrl}/display/{session.SessionId}"
            });
        });

        // 更新渲染会话
        app.MapPut("/api/render/{sessionId}", async (string sessionId, RenderRequest request, SessionManager sessions, DisplayNotificationService notifier) =>
        {
            var session = sessions.Update(sessionId, request);
            if (session is null) return Results.NotFound();
            await notifier.NotifyUpdated(sessionId);
            return Results.Ok(new RenderResult { SessionId = sessionId, Url = $"{baseUrl}/display/{sessionId}" });
        });

        // 列出所有会话
        app.MapGet("/api/sessions", (SessionManager sessions) =>
            Results.Ok(sessions.GetAll().Select(s => new
            {
                s.SessionId,
                s.Title,
                RowCount = s.Data?.Data?.AffectedRows ?? 0,
                QueryTime = s.Data?.Data?.QueryTime ?? 0,
                s.CreatedAt
            })));

        // 删除会话
        app.MapDelete("/api/render/{sessionId}", async (string sessionId, SessionManager sessions, DisplayNotificationService notifier) =>
        {
            sessions.Delete(sessionId);
            await notifier.NotifyDeleted(sessionId);
            return Results.Ok(new { success = true });
        });

        // 导出
        app.MapGet("/api/export/{sessionId}/{format}", (string sessionId, string format, SessionManager sessions, ExportService export) =>
        {
            var session = sessions.Get(sessionId);
            if (session is null) return Results.NotFound();
            return format.ToLowerInvariant() switch
            {
                "csv" => Results.File(
                    System.Text.Encoding.UTF8.GetBytes(export.ToCsv(session)),
                    "text/csv",
                    session.Title + ".csv"),
                "json" => Results.File(
                    System.Text.Encoding.UTF8.GetBytes(export.ToJson(session)),
                    "application/json",
                    session.Title + ".json"),
                "excel" => Results.File(
                    export.ToExcel(session),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    session.Title + ".xlsx"),
                _ => Results.BadRequest("Unsupported format")
            };
        });

        // SignalR Hub
        app.MapHub<DisplayHub>("/hubs/display");
    }
}