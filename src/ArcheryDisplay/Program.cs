using ArcheryDisplay.Components;
using ArcheryDisplay.Extensions;
using ArcheryDisplay.Services;
using ArcheryDisplay.Hubs;

var contentRoot = AppContext.BaseDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    ContentRootPath = contentRoot,
    Args = args
});

// 启用静态 Web 资源（开发环境需要）
builder.WebHost.UseStaticWebAssets();

// 从命令行参数提取端口（支持 --urls http://localhost:PORT 格式）
var port = 5100;
var urlsArg = args?.SkipWhile(a => a != "--urls").Skip(1).FirstOrDefault();
if (urlsArg is not null)
{
    try { port = new Uri(urlsArg).Port; } catch { }
}
else
{
    // 从配置文件读取
    port = builder.Configuration.GetValue<int>("Display:Port", 5100);
}

var maxSessions = builder.Configuration.GetValue<int>("Display:MaxSessions", 100);
var sessionTtlMinutes = builder.Configuration.GetValue<int>("Display:SessionTtlMinutes", 30);

// Add services to the container.
builder.Services.AddAntDesign();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCors();
builder.Services.AddSignalR();

builder.Services.AddSingleton(sp =>
{
    var sm = new SessionManager
    {
        MaxSessions = maxSessions,
        SessionTtl = TimeSpan.FromMinutes(sessionTtlMinutes)
    };
    return sm;
});
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri($"http://localhost:{port}") });
builder.Services.AddSingleton<ExportService>();
builder.Services.AddSingleton<DisplayNotificationService>();

builder.WebHost.UseUrls($"http://localhost:{port}");

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseCors(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
app.UseAntiforgery();

app.MapStaticAssets();
app.MapDisplayApi(port);

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
