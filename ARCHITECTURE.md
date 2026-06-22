# Archery CLI + Display 架构设计文档

> 版本: v1.0 | 日期: 2026-06-16 | 技术栈: .NET 10 + Blazor Server + Antd Blazor + CliFx + SignalR

---

## 一、系统总览

### 1.1 系统组成

```
┌─────────────────────────────────────────────────────────────┐
│                    Archery CLI 生态系统                       │
│                                                              │
│  ┌──────────────┐     ┌──────────────┐     ┌──────────────┐ │
│  │  ArcheryCli  │────→│ Archery.Core │────→│ArcheryDisplay│ │
│  │  (CLI 入口)  │     │  (共享核心)   │     │(Blazor 展示) │ │
│  │  - CliFx     │     │  - Auth      │     │  - Antd      │ │
│  │  - MCP 模式  │     │  - Query     │     │  - SignalR   │ │
│  │  - Embed模式 │     │  - Crypto    │     │  - Export    │ │
│  └──────────────┘     │  - Models    │     └──────────────┘ │
│         │              └──────────────┘          │           │
│         │                                        │           │
│         └── POST /api/render ───────────────────→│           │
│         └── SignalR Hub ─────────────────────────│           │
│         └── Embed (同进程 WebApplication) ────────│           │
└─────────────────────────────────────────────────────────────┘
```

### 1.2 运行模式

| 模式 | 命令 | 说明 |
|------|------|------|
| CLI 查询 | `archery query` | 执行 SQL，输出 JSON/文件路径/推送 Display |
| CLI 配置 | `archery config` | 设置/查看/清除凭据 |
| CLI 告警 | `archery alert` | 查询告警总览 |
| CLI 渲染 | `archery display` | 将文件/JSON 推送至 Display 服务 |
| CLI MCP | `archery mcp` | 作为 MCP Server 运行（stdio transport） |
| Display 独立 | `archery serve` | 启动独立 Display 服务进程 |
| CLI Embed | `archery serve --embed` | CLI 进程内嵌 Display 服务（同进程） |

### 1.3 关键数据流

```
Archery API ←──── 登录/查询 ─────→ Archery.Core.Auth + Query
                                      │
                                      ▼
CLI 命令层 (CliFx) ←── 读取结果 ───→ ResultService
      │                                │
      ├─ --full: stdout JSON           │
      ├─ --file: 保存文件，输出路径     │
      └─ --display: 保存文件 + POST → Display → 输出 FilePath + SessionId + URL     │
                                      │
Display 服务 ←── SignalR ──→ 浏览器 Tab 渲染
      │
      ├─ RenderRequest (含查询参数 + 结果 + 自定义元信息)
      ├─ 每个 Tab 展示: SQL | Instance | DB | QueryTime | ...
      ├─ 动态 Antd Table (排序/筛选/分页)
      ├─ 导出按钮 (CSV/JSON/Excel)
      └─ 自定义额外信息区
```

---

## 二、项目结构

```
E:\Work\ai\console\archery-cli\
│
├── ArcheryCli.sln                        # 解决方案文件
├── Directory.Build.props                  # 共享构建属性
├── global.json                            # .NET 10 SDK 版本锁定
├── .gitignore
├── README.md
│
├── src\
│   ├── Archery.Core\                      # 共享核心库
│   │   ├── Archery.Core.csproj
│   │   ├── Auth\
│   │   │   ├── ArcheryAuthService.cs      # 两步登录 + Cookie 缓存
│   │   │   ├── CookieCache.cs             # ConcurrentDictionary + TTL 管理
│   │   │   └── ArcheryHttpClient.cs       # 带 Cookie/CSRF 的 HttpClient 工厂
│   │   ├── Query\
│   │   │   ├── ArcheryQueryService.cs     # POST /query/ 查询执行
│   │   │   ├── AlertQueryTemplate.cs      # 告警 SQL 模板 + 参数替换
│   │   │   └── QueryResultParser.cs       # 响应解析
│   │   ├── Crypto\
│   │   │   ├── CryptoHelper.cs            # AES-256 + DPAPI 分层加密
│   │   │   └── MachineKeyDerivation.cs    # 机器特征密钥派生
│   │   ├── Config\
│   │   │   ├── ConfigService.cs           # 配置读写（加密存储）
│   │   │   └── ArcheryConfig.cs           # 配置模型
│   │   ├── Result\
│   │   │   ├── ResultService.cs           # 结果文件管理（保存/读取/路径）
│   │   │   └── ResultFileManager.cs       # results/ 目录管理
│   │   ├── Display\
│   │   │   └── DisplayClient.cs           # HTTP client 调 Display API
│   │   └── Models\
│   │       ├── QueryParams.cs             # 查询参数模型
│   │       ├── QueryResponse.cs           # Archery API 响应模型
│   │       ├── RenderRequest.cs           # Display 渲染请求模型
│   │       ├── RenderSession.cs           # Display 渲染会话模型
│   │       └── DynamicTableModel.cs       # 动态表格数据模型
│   │
│   ├── ArcheryCli\                        # CLI 工具项目
│   │   ├── ArcheryCli.csproj              # CliFx + ToolCommand
│   │   ├── Program.cs                     # 入口点
│   │   ├── Commands\
│   │   │   ├── ConfigSetCommand.cs        # archery config set
│   │   │   ├── ConfigGetCommand.cs        # archery config get
│   │   │   ├── ConfigClearCommand.cs      # archery config clear
│   │   │   ├── QueryCommand.cs            # archery query (核心查询命令)
│   │   │   ├── AlertCommand.cs            # archery alert
│   │   │   ├── DisplayCommand.cs          # archery display (推送渲染)
│   │   │   ├── ServeCommand.cs            # archery serve [--embed]
│   │   │   └── McpCommand.cs              # archery mcp (MCP Server 模式)
│   │   ├── Services\
│   │   │   ├── McpServerHost.cs           # MCP Server 运行逻辑
│   │   │   └── DisplayEmbedHost.cs        # CLI 内嵌 Blazor WebApplication
│   │   └── OutputFormatters\
│   │       ├── JsonOutputFormatter.cs     # JSON 格式化输出
│   │       ├── FileOutputFormatter.cs     # 文件保存 + 路径输出
│   │       └── DisplayOutputFormatter.cs  # Display 推送 + 浏览器打开
│   │
│   ├── ArcheryDisplay\                    # Blazor Server 显示服务
│   │   ├── ArcheryDisplay.csproj          # Antd Blazor + SignalR
│   │   ├── Program.cs                     # Blazor Server + Minimal API 启动
│   │   ├── appsettings.json               # 端口/CORS 等配置
│   │   ├── Controllers\
│   │   │   ├── RenderController.cs        # /api/render REST API
│   │   │   ├── SessionController.cs       # /api/sessions
│   │   │   └── ExportController.cs        # /api/export/{sessionId}/{format}
│   │   ├── Hubs\
│   │   │   └── DisplayHub.cs              # SignalR WebSocket Hub
│   │   ├── Services\
│   │   │   ├── SessionManager.cs          # ConcurrentDictionary<sessionId, session>
│   │   │   ├── ExportService.cs           # CSV/JSON/Excel 导出逻辑
│   │   │   └── DisplayNotificationService.cs # SignalR 通知推送
│   │   ├── Pages\
│   │   │   ├── Index.razor                # 首页（Tab 容器入口）
│   │   │   ├── _Host.cshtml               # Blazor Server Host 页面
│   │   │   └── Shared\
│   │   │       ├── DynamicTable.razor     # 动态 Antd Table 组件
│   │   │       ├── QueryInfoPanel.razor   # 查询信息面板 (SQL/Instance/DB/...)
│   │   │       ├── CustomInfoPanel.razor  # 自定义额外信息面板
│   │   │       ├── ExportToolbar.razor    # 导出操作工具栏
│   │   │       └── TabContainer.razor     # Tab 容器组件
│   │   ├── wwwroot\
│   │   │   ├── css\
│   │   │   │   └─ app.css                # 自定义样式
│   │   │   └─ js\
│   │   │       └─ displayInterop.js       # JS interop (自动打开Tab/导出)
│
├── tests\
│   ├── Archery.Core.Tests\                # Core 单元测试
│   └── ArcheryDisplay.Tests\              # Display 组件测试 (bUnit)
│
└── samples\
    └─ sample-results\                     # 示例结果 JSON 文件
```

> **重要**: .NET 10 的 `dotnet new blazor` 创建的是 Blazor Web App（统一模板，支持 Server/Wasm/Auto 三种渲染模式）。本项目使用**纯 Server 渲染模式**。需在 Program.cs 中明确配置:
> ```csharp
> builder.Services.AddRazorComponents().AddInteractiveServerComponents();
> // App.razor: <Routes @rendermode="InteractiveServer"/>
> ```
> 不使用 WebAssembly 或 Auto 模式。

---

## 三、核心模型设计

### 3.1 配置模型

```csharp
// Archery.Core/Config/ArcheryConfig.cs
public class ArcheryConfig
{
    public string Host { get; set; } = "archery.rezen.work";
    public string Username { get; set; } = "";
    
    // 密码加密存储，读取时解密
    public string EncryptedPassword { get; set; } = "";
    
    // 明文密码由 ConfigService 提供解密方法，不在此处暴露计算属性
    
    // 默认值
    public string DefaultInstance { get; set; } = "";
    public string DefaultDb { get; set; } = "";
    
    // Display 服务地址
    public string DisplayServiceUrl { get; set; } = "http://localhost:5100";
    
    // 输出模式默认值
    public OutputMode DefaultOutputMode { get; set; } = OutputMode.Full;
}

public enum OutputMode
{
    Full,    // 完整 JSON → stdout
    File,    // 保存文件 → 输出路径
    Display  // 保存文件 + 推送 Display 服务 → 输出文件路径 + SessionId + URL
}
```

### 3.2 Archery API 响应模型

```csharp
// Archery.Core/Models/QueryResponse.cs
public class QueryResponse
{
    public int Status { get; set; }
    public string Msg { get; set; } = "";
    public QueryData? Data { get; set; }
}

public class QueryData
{
    public string FullSql { get; set; } = "";
    public bool IsExecute { get; set; }
    public string? Checked { get; set; }
    public bool IsMasked { get; set; }
    public double QueryTime { get; set; }
    public bool MaskRuleHit { get; set; }
    public string MaskTime { get; set; } = "";
    public string? Warning { get; set; }
    public string? Error { get; set; }
    public bool IsCritical { get; set; }
    
    // 核心数据
    public List<string> ColumnList { get; set; } = [];
    public List<List<object?>> Rows { get; set; } = [];
    [JsonPropertyName("status")]
public string? InnerStatus { get; set; }   // Archery data 层的 status 字段（与外层 Status 区分）
    public int AffectedRows { get; set; }
    public int? SecondsBehindMaster { get; set; }
}
```

### 3.3 RenderRequest 模型（CLI → Display 交互核心）

```csharp
// Archery.Core/Models/RenderRequest.cs
public class RenderRequest
{
    /// <summary>渲染 SessionId，不传则自动生成，传入则更新已有 Tab</summary>
    public string? SessionId { get; set; }
    
    /// <summary>Tab 标题，不传则自动生成（如 "查询-20260616_1030"）</summary>
    public string? Title { get; set; }
    
    /// <summary>Archery 查询结果原始 JSON</summary>
    public QueryResponse Data { get; set; } = new();
    
    /// <summary>查询参数上下文（用于 Tab 内展示请求信息）</summary>
    public QueryContext? Context { get; set; }
    
    /// <summary>自定义额外信息（key-value 形式，渲染在 Tab 信息区）</summary>
    public Dictionary<string, string>? CustomInfo { get; set; }
}

/// <summary>查询上下文：记录是谁发的什么查询，方便 Tab 对比</summary>
public class QueryContext
{
    public string InstanceName { get; set; } = "";
    public string DbName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string SqlContent { get; set; } = "";
    public int LimitNumber { get; set; } = 100;
    public DateTime QueryTimestamp { get; set; } = DateTime.Now;
    
    /// <summary>查询来源（CLI/MCP/手动等）</summary>
    public string Source { get; set; } = "CLI";
}
```

### 3.4 RenderSession 模型（Display 服务端会话）

```csharp
// Archery.Core/Models/RenderSession.cs
public class RenderSession
{
    public string SessionId { get; set; } = System.Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    
    // 查询结果数据
    public QueryResponse Data { get; set; } = new();
    
    // 查询参数上下文
    public QueryContext? Context { get; set; }
    
    // 自定义额外信息
    public Dictionary<string, string> CustomInfo { get; set; } = new();
    
    // 会话元数据
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    
    // 转换为 Antd Table 可用的行字典列表
    public List<Dictionary<string, object?>> GetRowDictionaries()
        => Data.Data?.Rows.Select(row =>
            Data.Data.ColumnList.Zip(row, (col, val) => (col, val))
                .ToDictionary(p => p.col, p => p.val))
            .ToList() ?? [];
}
```

### 3.5 RenderResult 模型（Display 交互响应）

```csharp
// Archery.Core/Models/RenderResult.cs
public class RenderResult
{
    /// <summary>渲染会话 ID</summary>
    public string SessionId { get; set; } = "";
    
    /// <summary>结果文件路径（--display 模式下）</summary>
    public string FilePath { get; set; } = "";
    
    /// <summary>浏览器访问 URL</summary>
    public string Url { get; set; } = "";
}
```

---

## 四、认证模块设计

### 4.1 两步登录流程（与现有 MCP 完全一致）

```
┌─────────────────────────────────────────────────────────────┐
│                    Archery 两步登录流程                        │
│                                                              │
│  Step 1: GET /login/                                         │
│    → 解析 Set-Cookie: csrftoken=XXX                         │
│                                                              │
│  Step 2: POST /authenticate/                                 │
│    → Headers: Cookie=csrftoken=XXX, X-Csrftoken=XXX         │
│    → Body: username=xxx&password=yyy                         │
│    → 解析 Set-Cookie: csrftoken=YYY; sessionid=ZZZ          │
│    → 合并: "csrftoken=YYY; sessionid=ZZZ"                   │
│                                                              │
│  缓存: ConcurrentDictionary<baseUrl, CookieEntry>           │
│  TTL: 25 分钟                                                │
│  过期: 自动重新登录                                           │
│  401 响应: 清除缓存 + 重新登录 + 重试一次                     │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 Cookie 缓存策略

```csharp
// Archery.Core/Auth/CookieCache.cs
// 双层缓存: 内存 ConcurrentDictionary + 文件持久化
// 内存: 快速访问, TTL 25分钟
// 文件: 重启后恢复, 避免重复登录

public class CookieCache
{
    private readonly ConcurrentDictionary<string, CookieEntry> _cache = new();
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(25);
    private readonly string _cacheFilePath;
    
    public record CookieEntry(string Cookie, DateTimeOffset ExpiresAt);
    
    public CookieCache()
    {
        _cacheFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "archery-cli", "cache", "cookies.json");
        LoadFromFile();
    }
    
    public string? Get(string baseUrl)
        => _cache.TryGetValue(baseUrl, out var entry) 
           && entry.ExpiresAt > DateTimeOffset.Now 
           ? entry.Cookie : null;
    
    public void Set(string baseUrl, string cookie)
    {
        _cache[baseUrl] = new(cookie, DateTimeOffset.Now + CacheTtl);
        SaveToFile();
    }
    
    public void Clear(string baseUrl)
    {
        _cache.TryRemove(baseUrl, out _);
        SaveToFile();
    }
    
    public void ClearAll()
    {
        _cache.Clear();
        SaveToFile();
    }
    
    private void LoadFromFile()
    {
        if (!File.Exists(_cacheFilePath)) return;
        try {
            var json = File.ReadAllText(_cacheFilePath);
            var entries = JsonSerializer.Deserialize<Dictionary<string, CookieEntry>>(json);
            if (entries != null)
                foreach (var (key, value) in entries)
                    if (value.ExpiresAt > DateTimeOffset.Now)
                        _cache[key] = value;
        } catch { /* 文件损坏则忽略，重新登录即可 */ }
    }
    
    private void SaveToFile()
    {
        try {
            var dir = Path.GetDirectoryName(_cacheFilePath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            // 仅保存未过期的条目
            var valid = _cache.Where(kv => kv.Value.ExpiresAt > DateTimeOffset.Now)
                              .ToDictionary(kv => kv.Key, kv => kv.Value);
            var json = JsonSerializer.Serialize(valid);
            File.WriteAllText(_cacheFilePath, json);
        } catch { /* 写入失败不影响运行 */ }
    }
}
```

### 4.3 401 自动重试机制

```csharp
// 查询遇到 401 时：
// 1. 清除该 baseUrl 的 Cookie 缓存
// 2. 重新登录
// 3. 重试原查询（仅重试一次）
// 4. 若仍失败，抛出异常

async Task<string> QueryWithAutoRetry(...)
{
    var cookie = await EnsureLoggedIn(baseUrl);
    var result = await ExecuteQuery(baseUrl, cookie, params);
    
    if (result.StatusCode == 401)
    {
        _cookieCache.Clear(baseUrl);
        cookie = await EnsureLoggedIn(baseUrl); // 重新登录
        result = await ExecuteQuery(baseUrl, cookie, params);
    }
    
    return result.Body;
}
```

---

## 五、加密存储设计

### 5.1 分层加密策略

```csharp
// Archery.Core/Crypto/CryptoHelper.cs
public static class CryptoHelper
{
    // Windows: DPAPI (CurrentUser scope) — 最安全，无需管理密钥
    // Linux/macOS: AES-256-GCM + 机器密钥派生
    
    public static string Encrypt(string plaintext)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return DpapiEncrypt(plaintext);  // DPAPI CurrentUser
        else
            return AesGcmEncrypt(plaintext, DeriveMachineKey());
    }
    
    public static string Decrypt(string ciphertext)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return DpapiDecrypt(ciphertext);
        else
            return AesGcmDecrypt(ciphertext, DeriveMachineKey());
    }
    
    // 机器密钥派生: hostname + username + 随机 salt → 32 bytes
    // Salt 存储在配置目录: %APPDATA%/archery-cli/cache/.key_salt（16 bytes 随机数）
    // 首次使用时自动生成，后续读取复用

    private static byte[] DeriveMachineKey()
    {
        var saltPath = Path.Combine(GetConfigDir(), "cache", ".key_salt");
        byte[] salt;
        
        if (File.Exists(saltPath))
            salt = File.ReadAllBytes(saltPath);
        else
        {
            salt = RandomNumberGenerator.GetBytes(16);
            var dir = Path.GetDirectoryName(saltPath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(saltPath, salt);
        }
        
        var input = Encoding.UTF8.GetBytes($"{Environment.MachineName}:{Environment.UserName}");
        return HMACSHA256.HashData(salt, input);
    }
}
```

### 5.2 配置文件位置

```
Windows: %APPDATA%/archery-cli/config.enc.json
Linux:   ~/.config/archery-cli/config.enc.json
macOS:   ~/.config/archery-cli/config.enc.json

Cache:   %APPDATA%/archery-cli/cache/cookies.json    (Cookie缓存文件，启动时恢复，过期条目自动清理)
Results: %APPDATA%/archery-cli/results/               (查询结果文件)
Logs:    %APPDATA%/archery-cli/logs/                   (运行日志)
```

---

## 六、CLI 命令设计

### 6.1 命令树

```
archery
├── config
│   ├── set       [--host] [--username] [--password] [--display-url] [--default-instance] [--default-db]
│   ├── get       [--show-password]          # 默认密码掩码显示
│   └── clear     [--keep-host]              # 清除凭据但保留 host
├── query        --instance <name> --db <name> --sql <sql>
│               [--schema <s>] [--table <t>] [--limit <n>]
│               [--full | --file | --display]
│               [--session-id <sessionId>]   # Display 模式下更新已有 Tab
│               [--title <title>]            # Display 模式下 Tab 标题
│               [--custom-info <key=value>]  # 自定义额外信息，可多次传入
│               例: --custom-info 来源=MCP --custom-info 环境=生产
├── alert        <timeStart> <timeEnd>
│               [--full | --file | --display]
│               [--session-id <sessionId>] [--title <title>]
├── display      <filepath-or-json>
│               [--session-id <sessionId>] [--title <title>]
│               [--custom-info <key=value>]
├── serve        [--port 5100] [--embed]     # --embed: CLI 进程内嵌
└── mcp          # MCP Server 模式 (stdio transport)
```

### 6.2 输出模式详解

#### `--full` (默认)

```bash
$ archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT 1"

# stdout 输出完整 JSON:
{"status":0,"msg":"ok","data":{"column_list":["1"],"rows":[[1]],...}}
```

#### `--file`

```bash
$ archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT 1" --file

# stdout 仅输出文件路径:
%APPDATA%/archery-cli/results/20260616_103000_a1b2c3d4.json
```

#### `--display`

```bash
$ archery query --instance RZ_BJ_OPS_ADMIN --db devops_center \
    --sql "SELECT * FROM report_document_source WHERE document_code='HK023'" \
    --display --title "HK023查询" --custom-info "来源=MCP,环境=生产"

# stdout 输出:
FilePath: %APPDATA%/archery-cli/results/20260616_103000_a1b2c3d4.json
SessionId: a1b2c3d4-e5f6-7890-abcd-ef1234567890
URL: http://localhost:5100/display/a1b2c3d4-e5f6-7890-abcd-ef1234567890
# 浏览器自动打开该 URL
```

### 6.3 Embed 模式

```bash
# 启动 CLI + 内嵌 Display 服务（同进程）
$ archery serve --embed --port 5100

# 内部流程：
# 1. 创建 WebApplication (Blazor Server + Minimal API + SignalR)
# 2. CLI 注册为 CliFx 命令处理器
# 3. Display 服务和 CLI 共享同一个 Archery.Core 实例
# 4. CLI 命令通过内部 Service 直接调用（不走 HTTP）
# 5. 退出: Ctrl+C 同时关闭 CLI + Display

# 优势:
# - 无需启动两个进程
# - 共享认证缓存（CLI 登录后 Display 自动可用）
# - 部署简化（单 exe 包含所有功能）
```

---

## 七、Display 服务设计

### 7.1 Blazor Server 启动架构

```csharp
// ArcheryDisplay/Program.cs (或 ArcheryCli/Services/DisplayEmbedHost.cs 用于 embed 模式)
var builder = WebApplication.CreateBuilder(args);

// Antd Blazor
builder.Services.AddAntDesign();

// Blazor Server
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// SignalR
builder.Services.AddSignalR();

// 业务服务
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<ExportService>();
builder.Services.AddSingleton<DisplayNotificationService>();

// Archery.Core 服务 (embed 模式下共享)
builder.Services.AddSingleton<ArcheryAuthService>();
builder.Services.AddSingleton<CookieCache>();
builder.Services.AddSingleton<ConfigService>();
builder.Services.AddSingleton<ArcheryQueryService>();
builder.Services.AddSingleton<ResultService>();

var app = builder.Build();

// Minimal API: Render 端点
app.MapPost("/api/render", RenderController.Create);
app.MapPut("/api/render/{sessionId}", RenderController.Update);
app.MapGet("/api/sessions", SessionController.List);
app.MapDelete("/api/render/{sessionId}", RenderController.Delete);
app.MapGet("/api/export/{sessionId}/{format}", ExportController.Export);

// SignalR Hub
app.MapHub<DisplayHub>("/hubs/display");

// Blazor
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

// CORS: Display 仅绑定 localhost，安全性由绑定保证，CORS 放开
app.UseCors(policy => policy
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());
// 注意: AllowCredentials 不与 AllowAnyOrigin 同时使用
// 如需 Credentials，改为固定端口: .WithOrigins("http://localhost:5100").AllowCredentials()

app.Run();
```

### 7.2 REST API 设计

```yaml
# === 渲染 API ===

POST /api/render:
  请求体: RenderRequest
    sessionId?: string         # 不传=新建, 传入=更新已有Tab
    title?: string             # Tab标题
    data: QueryResponse        # Archery查询结果
    context?: QueryContext     # 查询参数上下文
    customInfo?: Dict<string,string>  # 自定义额外信息
  响应: RenderResult
    sessionId: string         # 渲染会话ID
    filePath: string          # 结果文件路径（--display模式下）
    url: string               # 浏览器访问URL

PUT /api/render/{sessionId}:
  请求体: RenderRequest (仅 data/context/customInfo 需更新)
  响应: RenderResult

GET /api/sessions:
  响应: List<SessionSummary>
    - sessionId, title, rowsCount, queryTime, sqlPreview, createdAt

DELETE /api/render/{sessionId}:
  响应: { success: true }

# === 导出 API ===

GET /api/export/{sessionId}/csv:
  响应: CSV 文件 (Content-Disposition: attachment)

GET /api/export/{sessionId}/json:
  响应: JSON 文件

GET /api/export/{sessionId}/excel:
  响应: .xlsx 文件 (使用 ClosedXML 或 MiniExcel)

# === 文件渲染 API ===

POST /api/render/file:
  请求体: { filePath: string, sessionId?: string, title?: string, customInfo?: Dict }
  响应: RenderResult
  说明: Display 服务直接读取指定路径的 JSON 文件并渲染
```

### 7.3 SignalR Hub 设计

```csharp
// ArcheryDisplay/Hubs/DisplayHub.cs
public class DisplayHub : Hub
{
    // 客户端可订阅的方法:
    // 1. OnSessionCreated(sessionId, title)    — 新 Tab 创建
    // 2. OnSessionUpdated(sessionId)            — Tab 数据更新
    // 3. OnSessionDeleted(sessionId)            — Tab 删除
}

// 服务端推送:
public class DisplayNotificationService
{
    private readonly IHubContext<DisplayHub> _hubContext;
    
    public async Task NotifyCreated(string sessionId, string title)
        => await _hubContext.Clients.All.SendAsync("OnSessionCreated", sessionId, title);
    
    public async Task NotifyUpdated(string sessionId)
        => await _hubContext.Clients.All.SendAsync("OnSessionUpdated", sessionId);
    
    public async Task NotifyDeleted(string sessionId)
        => await _hubContext.Clients.All.SendAsync("OnSessionDeleted", sessionId);
}
```

### 7.4 SessionManager 设计

```csharp
// ArcheryDisplay/Services/SessionManager.cs
public class SessionManager
{
    private readonly ConcurrentDictionary<string, RenderSession> _sessions = new();
    
    public RenderSession Create(RenderRequest request)
    {
        var sessionId = request.SessionId ?? System.Guid.NewGuid().ToString();
        var session = new RenderSession
        {
            SessionId = sessionId,
            Title = request.Title ?? $"查询-{DateTime.Now:yyyyMMdd_HHmmss}",
            Data = request.Data,
            Context = request.Context,
            CustomInfo = request.CustomInfo ?? new(),
        };
        _sessions[sessionId] = session;
        return session;
    }
    
    public RenderSession? Get(string sessionId)
        => _sessions.TryGetValue(sessionId, out var s) ? s : null;
    
    public RenderSession Update(string sessionId, RenderRequest request)
    {
        var existing = _sessions[sessionId];
        existing.Data = request.Data;
        existing.Context = request.Context ?? existing.Context;
        existing.CustomInfo = request.CustomInfo ?? existing.CustomInfo;
        existing.UpdatedAt = DateTime.Now;
        _sessions[sessionId] = existing;
        return existing;
    }
    
    public List<RenderSession> GetAll()
        => _sessions.Values.OrderByDescending(s => s.CreatedAt).ToList();
    
    public bool Delete(string sessionId)
        => _sessions.TryRemove(sessionId, out _);
}
```

---

## 八、Display 页面设计（核心 UI）

### 8.1 Tab 页面布局

```
┌──────────────────────────────────────────────────────────────────┐
│  🔍 Archery Query Display                          [深色☀] [全屏] │
├──────────────────────────────────────────────────────────────────┤
│                                                                    │
│  ┌─────────┬────────────┬──────────┬──────────┬─────────────────┐│
│  │ HK023查 │ 告警总览    │ 用户列表 │ ✕(关闭)  │               ││
│  │ 询*     │ 06-16 08h  │          │          │               ││
│  └─────────┴────────────┴──────────┴──────────┴─────────────────┘│
│                                                                    │
│  ┌─── 查询信息面板 (QueryInfoPanel) ─────────────────────────────┐│
│  │                                                                ││
│  │  Instance:  RZ_BJ_OPS_ADMIN   DB: devops_center               ││
│  │  Schema:    (空)              Table: (空)                      ││
│  │  耗时: 0.011s   行数: 1       来源: CLI                       ││
│  │  时间: 2026-06-16 10:30:00                                    ││
│  │                                                                ││
│  │  ┌── SQL ──────────────────────────────────────────────────────┐│
│  │  │ SELECT * FROM report_document_source                        ││
│  │  │ WHERE document_code = 'HK023' limit 100;                   ││
│  │  │                                            [复制] [编辑]   ││
│  │  └────────────────────────────────────────────────────────────┘│
│  └────────────────────────────────────────────────────────────────││
│                                                                    │
│  ┌─── 自定义信息 (CustomInfoPanel) ──────────────────────────────┐│
│  │  来源: MCP    环境: 生产    备注: 仅供测试                     ││
│  └────────────────────────────────────────────────────────────────││
│                                                                    │
│  ┌─── 数据表格 (DynamicTable) ───────────────────────────────────┐│
│  │                                                                ││
│  │  ┌──────┬──────────────┬──────────┬──────────┬──────────────┐ ││
│  │  │ id ▲ │ document_code│ source   │ export   │ _timestamp   │ ││
│  │  ├──────┼──────────────┼──────────┼──────────┼──────────────┤ ││
│  │  │ 1062 │ HK023        │ CORE_... │          │ 2024-09-21   │ ││
│  │  └────────────────────────────────────────────────────────────┘ ││
│  │                                                                ││
│  │  分页: < 1 >  每页: [25▼]  搜索: [🔍___]  行数: 1/1           ││
│  └────────────────────────────────────────────────────────────────││
│                                                                    │
│  ┌─── 导出工具栏 (ExportToolbar) ─────────────────────────────────┐│
│  │  [📋 CSV]  [📦 JSON]  [📊 Excel]  [📋 复制表格]  [📋 复制SQL] ││
│  └────────────────────────────────────────────────────────────────││
│                                                                    │
└──────────────────────────────────────────────────────────────────┘
```

### 8.2 关键 Razor 组件

#### DynamicTable.razor — 动态表格核心

```razor
@* 核心挑战: column_list 和 rows 是动态的，不是固定类型 *@
@* 方案: 转为 Dictionary<string, object?> 列表 + 动态生成 Column *@

<AntDesign.Table DataSource="@_rows"
                 TItem="Dictionary<string, object?>"
                 Total="@_total"
                 PageSize="@_pageSize"
                 OnPageIndexChange="@OnPageChange"
                 ScrollX="@_scrollX">
    
    @* 动态列生成 *@
    <ColumnDefinitions>
        @foreach (var col in _columns)
        {
@* Dictionary<string, object?> 无法通过 FieldName 反射取值，使用 CellRender 自定义渲染 *@
<AntDesign.Column TItem="Dictionary<string, object?>"
                  Title="@col.Key">
    <CellRender Context="row">
        @(row[col.Key]?.ToString() ?? "")
    </CellRender>
</AntDesign.Column>
        }
    </ColumnDefinitions>
</AntDesign.Table>

@code {
    private List<Dictionary<string, object?>> _rows = [];
    private List<KeyValuePair<string, string>> _columns = [];
    private int _total;
    private int _pageSize = 25;
    
    [Parameter] public RenderSession Session { get; set; } = new();
    
    protected override void OnParametersSet()
    {
        if (Session.Data?.Data != null)
        {
            _columns = Session.Data.Data.ColumnList
                .Select(c => new KeyValuePair<string, string>(c, c))
                .ToList();
            _rows = Session.GetRowDictionaries();
            _total = _rows.Count;
        }
    }
}
```

#### QueryInfoPanel.razor — 查询信息面板

```razor
@* 展示 SQL、Instance、DB 等请求上下文，方便 Tab 间对比 *@

<AntDesign.Card Title="查询信息" Size="CardSize.Small">
    <AntDesign.Descriptions Column="3" Size="DescriptionsSize.Small" Bordered>
        <AntDesign.DescriptionsItem Label="Instance">
            @Session?.Context?.InstanceName
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="DB">
            @Session?.Context?.DbName
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="Schema">
            @Session?.Context?.SchemaName ?? "(空)"
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="Table">
            @Session?.Context?.TableName ?? "(空)"
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="耗时">
            <AntDesign.Tag Color="blue">
                @Session?.Data?.Data?.QueryTime 秒
            </AntDesign.Tag>
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="行数">
            <AntDesign.Tag Color="green">
                @Session?.Data?.Data?.AffectedRows 行
            </AntDesign.Tag>
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="来源">
            @Session?.Context?.Source
        </AntDesign.DescriptionsItem>
        <AntDesign.DescriptionsItem Label="时间">
            @Session?.Context?.QueryTimestamp?.ToString("yyyy-MM-dd HH:mm:ss")
        </AntDesign.DescriptionsItem>
    </AntDesign.Descriptions>
    
    @* SQL 展示区（可展开/折叠） *@
    <AntDesign.Card Title="SQL" Size="CardSize.Small" Style="margin-top: 8px;">
        <pre class="sql-block">@Session?.Data?.Data?.FullSql</pre>
        <AntDesign.Space>
            <AntDesign.Button Type="ButtonType.Primary" Size="ButtonSize.Small"
                              OnClick="@CopySql">复制SQL</AntDesign.Button>
        </AntDesign.Space>
    </AntDesign.Card>
</AntDesign.Card>
```

#### CustomInfoPanel.razor — 自定义额外信息

```razor
@* 渲染 RenderRequest 传入的 customInfo key-value *@
@* 不传入则为空，不占空间 *@

@if (Session?.CustomInfo?.Any() == true)
{
    <AntDesign.Card Title="额外信息" Size="CardSize.Small" Style="margin-top: 8px;">
        <AntDesign.Descriptions Column="3" Size="DescriptionsSize.Small" Bordered>
            @foreach (var kv in Session.CustomInfo)
            {
                <AntDesign.DescriptionsItem Label="@kv.Key">
                    @kv.Value
                </AntDesign.DescriptionsItem>
            }
        </AntDesign.Descriptions>
    </AntDesign.Card>
}
```

#### ExportToolbar.razor — 导出工具栏

```razor
<AntDesign.Space Style="margin-top: 8px;">
    <AntDesign.Button Icon="@IconType.Outline.Download" 
                      OnClick="@ExportCsv">CSV</AntDesign.Button>
    <AntDesign.Button Icon="@IconType.Outline.Download"
                      OnClick="@ExportJson">JSON</AntDesign.Button>
    <AntDesign.Button Icon="@IconType.Outline.Download"
                      OnClick="@ExportExcel">Excel</AntDesign.Button>
    <AntDesign.Button Icon="@IconType.Outline.Copy"
                      OnClick="@CopyTable">复制表格</AntDesign.Button>
    <AntDesign.Button Icon="@IconType.Outline.Copy"
                      OnClick="@CopySql">复制SQL</AntDesign.Button>
</AntDesign.Space>

@code {
    [Parameter] public RenderSession Session { get; set; } = new();
    
    private async Task ExportCsv()
        => await Js.InvokeVoidAsync("downloadFile", 
           $"/api/export/{Session.SessionId}/csv", $"{Session.Title}.csv");
    
    private async Task ExportJson()
        => await Js.InvokeVoidAsync("downloadFile",
           $"/api/export/{Session.SessionId}/json", $"{Session.Title}.json");
    
    private async Task ExportExcel()
        => await Js.InvokeVoidAsync("downloadFile",
           $"/api/export/{Session.SessionId}/excel", $"{Session.Title}.xlsx");
}
```

#### Index.razor — Tab 容器主页面

```razor
@* SignalR 实时更新 + Tab 动态管理 *@
@inject SessionManager SessionManager

<AntDesign.Tabs ActiveKey="@_activeKey" OnActiveKeyChange="@OnTabChange">
    @foreach (var session in _sessions)
    {
        <AntDesign.TabPane Key="@session.SessionId" Tab="@session.Title"
                           Closable OnClose="@() => CloseTab(session.SessionId)">
            <div class="tab-content">
                <QueryInfoPanel Session="@session" />
                <CustomInfoPanel Session="@session" />
                <DynamicTable Session="@session" />
                <ExportToolbar Session="@session" />
            </div>
        </AntDesign.TabPane>
    }
</AntDesign.Tabs>

@code {
    private string? _activeKey;
    private List<RenderSession> _sessions = [];
    
    protected override async Task OnInitializedAsync()
    {
        _sessions = SessionManager.GetAll();
        if (_sessions.Any()) _activeKey = _sessions.First().SessionId;
        
        // SignalR 连接
        var hubConnection = new HubConnectionBuilder()
            .WithUrl("/hubs/display")
            .Build();
        
        hubConnection.On<string, string>("OnSessionCreated", (sessionId, title) =>
        {
            _sessions = SessionManager.GetAll();
            _activeKey = sessionId;
            StateHasChanged();
        });
        
        hubConnection.On<string>("OnSessionUpdated", (sessionId) =>
        {
            _sessions = SessionManager.GetAll();
            StateHasChanged();
        });
        
        hubConnection.On<string>("OnSessionDeleted", (sessionId) =>
        {
            _sessions = SessionManager.GetAll();
            if (_activeKey == sessionId && _sessions.Any())
                _activeKey = _sessions.First().SessionId;
            StateHasChanged();
        });
        
        await hubConnection.StartAsync();
    }
}
```

---

## 九、导出功能设计

### 9.1 ExportService

```csharp
// ArcheryDisplay/Services/ExportService.cs
public class ExportService
{
    // CSV 导出
    public string ToCsv(RenderSession session)
    {
        var sb = new StringBuilder();
        // header
        sb.AppendLine(string.Join(",", session.Data.Data.ColumnList));
        // rows
        foreach (var row in session.Data.Data.Rows)
            sb.AppendLine(string.Join(",", row.Select(v => 
                v?.ToString()?.Contains(',') == true ? $"\"{v}\"" : v?.ToString() ?? "")));
        return sb.ToString();
    }
    
    // JSON 导出: 直接序列化原始结果
    public string ToJson(RenderSession session)
        => JsonSerializer.Serialize(session.Data, JsonOptions);
    
    // Excel 导出: 使用 MiniExcel (轻量, 无 COM 依赖)
    public byte[] ToExcel(RenderSession session)
    {
        var stream = new MemoryStream();
        var columns = session.Data.Data.ColumnList.ToArray();
        var rows = session.Data.Data.Rows
            .Select(r => columns.Zip(r, (c, v) => (c, v)).ToDictionary(p => p.c, p => p.v))
            .ToList();
        MiniExcel.SaveAs(stream, rows);
        return stream.ToArray();
    }
}
```

### 9.2 NuGet 依赖选择

| 导出格式 | 库 | 原因 |
|----------|-----|------|
| CSV | 手写 StringBuilder | 无需外部依赖，简单格式 |
| JSON | System.Text.Json | 内置，零依赖 |
| Excel | MiniExcel | 轻量(~50KB)，无 COM/Interop，支持 .NET 10 |

---

## 十、MCP Server 模式设计

### 10.1 MCP 协议兼容

```bash
# 启动 MCP Server (stdio transport)
$ archery mcp

# MCP 配置（Cursor/Claude 等）:
{
  "mcpServers": {
    "archery-cli": {
      "command": "archery",
      "args": ["mcp"]
    }
  }
}
```

### 10.2 MCP Server 实现

```csharp
// ArcheryCli/Services/McpServerHost.cs
// 使用 ModelContextProtocol SDK for .NET
// https://github.com/CopilotMcp/McpDotNet 或自行实现 stdio transport

public class McpServerHost
{
    // 注册的 MCP 工具:
    // 1. archeryQuery    — SQL 查询 (与现有 MCP 一致)
    // 2. queryAlertByTimeRange — 告警查询
    // 3. archeryDisplay  — 推送结果到 Display 服务
    
    // 关键设计:
    // - MCP 模式使用已持久化的配置（无需 env 传递）
    // - archeryQuery 默认 --file 模式（返回文件路径更适合 AI Agent）
    // - archeryDisplay 可选推送（AI Agent 可在后续步骤调用）
    
    // 响应格式:
    // archeryQuery → 返回文件路径 (便于 AI 用 Read 工具读取)
    // archeryDisplay → 返回 SessionId + URL
}
```

### 10.3 MCP 工具定义

完整工具列表与参数见 [docs/mcp-tools.md](docs/mcp-tools.md)。

```json
{
  "tools": [
    {
      "name": "archeryQuery",
      "description": "执行 SQL 查询。配置通过 archery config set 持久化存储。默认返回结果文件路径。",
      "inputSchema": {
        "instanceName": { "type": "string", "description": "实例名称" },
        "dbName": { "type": "string", "description": "数据库名" },
        "sqlContent": { "type": "string", "description": "SQL 内容" },
        "schemaName": { "type": "string", "default": "" },
        "tableName": { "type": "string", "default": "" },
        "limitNumber": { "type": "integer", "default": 100, "minimum": 1, "maximum": 10000 },
        "outputMode": { "type": "string", "enum": ["full", "file"], "default": "file" }
      }
    },
    {
      "name": "queryAlertByTimeRange",
      "description": "查询告警总览",
      "inputSchema": {
        "timeStart": { "type": "string" },
        "timeEnd": { "type": "string" },
        "outputMode": { "type": "string", "enum": ["full", "file"], "default": "file" }
      }
    },
    {
      "name": "archeryDisplay",
      "description": "将查询结果推送至 Display 服务渲染为交互式表格",
      "inputSchema": {
        "filePath": { "type": "string", "description": "结果文件路径" },
        "sessionId": { "type": "string", "description": "可选，更新已有 Tab" },
        "title": { "type": "string", "description": "Tab 标题" },
        "customInfo": { "type": "object", "description": "自定义额外信息" }
      }
    },
    {
      "name": "getInstances",
      "description": "列出缓存中的实例",
      "inputSchema": {
        "dbType": { "type": "string", "description": "按引擎过滤（mysql/tidb 等），省略=全部" }
      }
    },
    {
      "name": "getDatabases",
      "description": "列出实例下的库",
      "inputSchema": {
        "instanceName": { "type": "string", "description": "实例名称" }
      }
    },
    {
      "name": "findInstancesByDb",
      "description": "按库名精确反查实例",
      "inputSchema": {
        "dbName": { "type": "string", "description": "完整库名" }
      }
    },
    {
      "name": "searchDatabases",
      "description": "搜索数据库（模糊/正则，含实例信息）。过滤依据 catalog 的 DbType/InstanceType 字段。",
      "inputSchema": {
        "pattern": { "type": "string", "description": "搜索模式" },
        "regex": { "type": "boolean", "default": false },
        "dbType": { "type": "string", "default": "mysql", "description": "数据库引擎，all=不过滤" },
        "type": { "type": "string", "default": "slave", "description": "实例角色 slave/master/RO/RW，all=不过滤" },
        "instanceName": { "type": "string", "description": "限定单个实例" }
      }
    },
    {
      "name": "refreshInstanceCatalog",
      "description": "全量刷新实例/库缓存",
      "inputSchema": {}
    }
  ]
}
```

---

## 十一、Embed Display 模式设计

### 11.1 核心思路

CLI 进程内同时运行：
- CliFx 命令处理（交互式终端）
- Blazor Server WebApplication（后台服务）

两者共享同一个 DI 容器和 Archery.Core 服务实例。

```csharp
// ArcheryCli/Services/DisplayEmbedHost.cs
public class DisplayEmbedHost
{
    private WebApplication? _app;
    
    public async Task StartAsync(int port, CancellationToken ct)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls($"http://localhost:{port}");
        
        // 注册所有服务（与独立 Display 相同）
        RegisterServices(builder.Services);
        
        _app = builder.Build();
        ConfigureApp(_app);
        
        // 后台启动，不阻塞 CLI
        await _app.StartAsync(ct);
    }
    
    public async Task StopAsync(CancellationToken ct)
    {
        if (_app != null)
            await _app.StopAsync(ct);
    }
    
    // CLI 命令在 embed 模式下直接调用 SessionManager，不走 HTTP
    public RenderSession CreateSession(RenderRequest request)
    {
        var sessionManager = _app!.Services.GetRequiredService<SessionManager>();
        var session = sessionManager.Create(request);
        // 仍然通过 SignalR 通知浏览器
        var notifier = _app.Services.GetRequiredService<DisplayNotificationService>();
        notifier.NotifyCreated(session.SessionId, session.Title);
        return session;
    }
}
```

### 11.2 Embed vs 独立对比

| 维度 | 独立进程 | Embed |
|------|----------|-------|
| 启动 | `archery serve` 单独运行 | `archery serve --embed` CLI 内嵌 |
| 通信 | HTTP POST | 直接方法调用 + SignalR |
| 认证共享 | 不共享（各自登录） | 共享（一次登录全可用） |
| 部署 | 两个 exe | 单 exe |
| 进程管理 | 需管理两个进程 | Ctrl+C 一起退出 |
| 灵活性 | 可独立升级 Display | 需整体升级 |

---

## 十二、NuGet 依赖汇总

| 项目 | 包 | 版本 | 用途 |
|------|-----|------|------|
| **ArcheryCli** | CliFx | 2.1.0+ | CLI 命令框架 |
| | System.Text.Json | 内置 | JSON 序列化 |
| | ModelContextProtocol | 0.1.0-preview | MCP SDK (.NET, stdio transport) |
| 备注: 如 .NET 10 不兼容，fallback 为自实现 stdio transport（参考现有 TS MCP） |
| **Archery.Core** | System.Security | 内置 | DPAPI 加密 |
| | System.Net.Http | 内置 | HTTP 请求 |
| **ArcheryDisplay** | AntDesign | 0.16+ | Antd Blazor UI |
| | MiniExcel | 1.34+ | Excel 导出 |
| | SignalR | 内置 | WebSocket 实时推送 |

---

## 十三、目录布局约定

```
%LOCALAPPDATA%/archery-cli/              # Windows
~/.local/share/archery-cli/             # Linux

├── config.enc.json                      # 加密配置文件
├── cache\
│   └── cookies.json                     # Cookie缓存文件，启动时恢复，过期条目自动清理
├── results\
│   ├── 20260616_103000_a1b2c3d4.json     # 查询结果（时间戳+hex命名）
│   └── 20260616_103001_b4c5d6e7.json
└─ logs\
    └─ archery-cli.log                   # 运行日志
```

结果文件命名规范: `{yyyyMMdd_HHmmss}_{8位随机hex}.json`

---

## 十四、错误处理策略

| 场景 | 处理 |
|------|------|
| 配置文件不存在 | 首次 config set 自动创建 |
| 配置文件损坏 | 提示重建，不自动覆盖 |
| 登录失败 | 清缓存 → 重试一次 → 报错退出 |
| Cookie 过期 | 自动重新登录（透明） |
| Display 服务不可达 | `--display` 模式降级为 `--file` + 提示 |
| SQL 查询返回 error | 展示 error 信息在 Tab |
| 大结果集 (>5000行) | Antd Table virtual scroll + 分页 |
| MCP stdin 无输入 | 正常等待（MCP 协议） |

---

## 十五、构建与发布

```bash
# 构建
dotnet build ArcheryCli.sln

# 发布 CLI (单文件)
dotnet publish src/ArcheryCli -c Release -r win-x64 --self-contained -p:PublishSingleFile=true

# 发布 Display (独立部署)
dotnet publish src/ArcheryDisplay -c Release -r win-x64 --self-contained

# 全局安装 CLI
dotnet tool install --global --add-source ./publish ArcheryCli
```
