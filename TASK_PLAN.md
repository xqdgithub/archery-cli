# Archery CLI 任务拆分计划

> 基于架构设计文档 ARCHITECTURE.md | 技术栈: .NET 10 + CliFx + Blazor Server + Antd Blazor + SignalR

---

## Phase 0: 项目脚手架

### T0.1 创建解决方案和项目结构
- **输出**: ArcheryCli.sln + 4 个 csproj + Directory.Build.props + global.json
- **操作**:
  1. `dotnet new sln -n ArcheryCli`
  2. `dotnet new classlib -n Archery.Core -f net10.0`
  3. `dotnet new console -n ArcheryCli -f net10.0` (CliFx 入口)
4. `dotnet new blazor -n ArcheryDisplay -f net10.0` (Blazor Web App，使用纯 Server 渲染模式)
   5. 在 Program.cs 中: `builder.Services.AddRazorComponents().AddInteractiveServerComponents()`
   6. 创建 Directory.Build.props（共享版本、Nullable、ImplicitUsings）
   7. 创建 global.json（锁定 .NET 10 SDK）
   8. 添加 sln 项目引用关系
- **依赖**: 无
- **验证**: `dotnet build` 成功

### T0.2 添加 NuGet 依赖
- **输出**: 所有 csproj 包含正确的 PackageReference
- **操作**:
  - ArcheryCli: CliFx (2.1+)
  - Archery.Core: 无额外包（仅标准库）
  - ArcheryDisplay: AntDesign (0.16+), MiniExcel (1.34+)
  - 所有项目: 添加对 Archery.Core 的 ProjectReference
- **依赖**: T0.1
- **验证**: `dotnet restore` + `dotnet build` 成功

### T0.3 创建目录结构和空文件
- **输出**: 按架构文档的目录树创建所有 .cs / .razor 空文件
- **操作**: 创建 Auth/、Query/、Crypto/、Config/、Result/、Display/、Models/ 等目录及空类文件
- **依赖**: T0.1
- **验证**: 目录结构匹配 ARCHITECTURE.md

---

## Phase 1: Archery.Core 共享库

### T1.1 模型层 (Models/)
- **文件**: QueryParams.cs, QueryResponse.cs, QueryData.cs, RenderRequest.cs, QueryContext.cs, RenderSession.cs, RenderResult.cs, DynamicTableModel.cs, ArcheryConfig.cs
- **内容**: 完整实现所有模型类，包含 JSON 序列化属性、默认值、验证逻辑
- **关键点**:
  - QueryResponse 忠实映射 Archery API 返回结构（status/msg/data/column_list/rows）
  - RenderRequest 包含 SessionId/Title/Data/Context/CustomInfo 全部字段
  - QueryContext 包含 InstanceName/DbName/SchemaName/TableName/SqlContent/LimitNumber/QueryTimestamp/Source
- **依赖**: T0.3
- **验证**: 编译成功，模型类属性完整

### T1.2 加密模块 (Crypto/)
- **文件**: CryptoHelper.cs, MachineKeyDerivation.cs
- **内容**:
  - Windows: DPAPI CurrentUser 加密/解密
  - Linux/macOS: AES-256-GCM + SHA256(hostname:username) 密钥派生
  - Encrypt/Decrypt 公共方法
- **依赖**: T0.3
- **验证**: 单元测试加密→解密→原文一致

### T1.3 配置服务 (Config/)
- **文件**: ConfigService.cs, ArcheryConfig.cs (移自 Models)
- **内容**:
  - 配置文件路径: %APPDATA%/archery-cli/config.enc.json (Win) / ~/.config/archery-cli/ (Linux)
  - Load/Save/Clear 方法
  - 密码加密存储（调用 CryptoHelper）
  - 首次使用自动创建目录和空配置
- **依赖**: T1.2
- **验证**: 保存配置→重新加载→字段一致（密码解密正确）

### T1.4 Cookie 缓存 (Auth/CookieCache.cs)
- **文件**: CookieCache.cs
- **内容**:
  - 双层缓存: 内存 ConcurrentDictionary + 文件持久化
  - 内存: 快速访问, TTL 25分钟
  - 文件: 重启后恢复, 避免重复登录
  - Get/Set/Clear/ClearAll 方法
  - LoadFromFile/SaveToFile 持久化方法
  - 过期条目自动清理
- **依赖**: T0.3
- **验证**: 缓存存取→过期后返回 null

### T1.5 认证服务 (Auth/ArcheryAuthService.cs)
- **文件**: ArcheryAuthService.cs, ArcheryHttpClient.cs
- **内容**:
  - 两步登录: GET /login/ → 取 csrftoken → POST /authenticate/ → 取 sessionid+csrftoken
  - Cookie 合并: "csrftoken=YYY; sessionid=ZZZ"
  - 请求头构建: Host/Origin/Referer/X-Csrftoken/X-Requested-With/Cookie/UserAgent
  - 401 自动重试: 清缓存 → 重新登录 → 重试一次
  - Cookie 解析: Set-Cookie 多值提取
- **依赖**: T1.4, T1.3
- **验证**: 模拟测试登录流程（可后续集成测试验证真实登录）

### T1.6 查询服务 (Query/ArcheryQueryService.cs)
- **文件**: ArcheryQueryService.cs, AlertQueryTemplate.cs, QueryResultParser.cs
- **内容**:
  - POST /query/ 表单请求: instance_name/db_name/schema_name/tb_name/sql_content/limit_num
  - 告警 SQL 模板: 与现有 MCP 完全一致的 ALERT_OVERVIEW_SQL_TEMPLATE
  - 查询结果解析: JSON → QueryResponse 对象
  - 查询参数: QueryParams → URLSearchParams
- **依赖**: T1.5
- **验证**: 模拟 HTTP 请求测试（集成测试验证真实查询）

### T1.7 结果文件服务 (Result/ResultService.cs)
- **文件**: ResultService.cs, ResultFileManager.cs
- **内容**:
  - 结果文件保存: JSON 序列化 → %APPDATA%/archery-cli/results/{timestamp}_{8位hex}.json
  - 结果文件读取: 文件路径 → QueryResponse 对象
  - 文件路径生成: yyyyMMdd_HHmmss 时间戳格式
  - 目录自动创建
- **依赖**: T1.1
- **验证**: 保存→读取→数据一致

### T1.8 Display 客户端 (Display/DisplayClient.cs)
- **文件**: DisplayClient.cs
- **内容**:
  - DisplayClient: HTTP client 调用 /api/render (POST/PUT)
  - 返回 RenderResult (sessionId + filePath + url)
  - 服务降级: Display 不可达时 fallback 为 --file 模式
- **注意**: DisplayEmbedHost 已移至 ArcheryCli/Services/（与 McpServerHost.cs 同级）
- **依赖**: T1.1, T1.7
- **验证**: HTTP client 可正确 POST 到模拟端点

---

## Phase 2: ArcheryCli CLI 工具

### T2.1 Program.cs 入口点
- **文件**: Program.cs
- **内容**: CliFx 入口，注册所有子命令，配置 DI 容器
- **依赖**: T1.x 全部完成
- **验证**: `archery --help` 输出命令列表

### T2.2 ConfigSetCommand
- **文件**: Commands/ConfigSetCommand.cs
- **内容**:
  - Options: --host, --username, --password, --display-url, --default-instance, --default-db
  - 逻辑: 读取输入 → 加密密码 → ConfigService.Save → 输出确认信息
  - 输出: "配置已保存到 {path}"
- **依赖**: T1.3, T2.1
- **验证**: `archery config set --host xxx --username xxx --password xxx` → 配置文件生成

### T2.3 ConfigGetCommand
- **文件**: Commands/ConfigGetCommand.cs
- **内容**:
  - Options: --show-password (默认掩码显示)
  - 逻辑: ConfigService.Load → 格式化输出 (密码掩码或明文)
  - 输出: 表格展示当前配置
- **依赖**: T1.3, T2.1
- **验证**: 显示配置（密码默认掩码为 ****）

### T2.4 ConfigClearCommand
- **文件**: Commands/ConfigClearCommand.cs
- **内容**:
  - Options: --keep-host (清除凭据但保留 host)
  - 逻辑: 删除或清空配置文件
- **依赖**: T1.3, T2.1

### T2.5 QueryCommand (核心命令)
- **文件**: Commands/QueryCommand.cs
- **内容**:
  - Required: --instance, --db, --sql
  - Optional: --schema, --table, --limit (默认100)
  - Output: --full (默认) | --file | --display
  - Display: --session-id, --title, --custom-info (key=value, 可多次传入)
  - 逻辑:
    1. ConfigService.Load → 获取凭据
    2. ArcheryAuthService.Login → 获取 Cookie
    3. ArcheryQueryService.Query → 获取 QueryResponse
    4. 按输出模式处理结果:
       - --full: JSON → stdout
       - --file: ResultService.Save → 输出文件路径
       - --display: ResultService.Save → 构建 RenderRequest (含 QueryContext + CustomInfo) → DisplayClient.Render → 输出 FilePath + SessionId + URL → 打开浏览器
  - **关键**: RenderRequest 必须携带 QueryContext (含 SQL/Instance/DB 等全部请求参数)
- **依赖**: T1.5, T1.6, T1.7, T1.8, T2.1
- **验证**: 完整查询流程测试（--full/--file/--display 三种模式）

### T2.6 AlertCommand
- **文件**: Commands/AlertCommand.cs
- **内容**:
  - Required: timeStart, timeEnd ( positional arguments)
  - Output: --full | --file | --display (同 QueryCommand)
  - 逻辑: 组装告警 SQL → 调用 ArcheryQueryService → 按输出模式处理
- **依赖**: T1.6, T2.5 (复用输出逻辑)
- **验证**: 告警查询流程

### T2.7 DisplayCommand
- **文件**: Commands/DisplayCommand.cs
- **内容**:
  - Required: filepath-or-json ( positional)
  - Optional: --session-id, --title, --custom-info
  - 逻辑:
    - 传入文件路径 → ResultService.Read → 获取 QueryResponse
    - 传入 JSON 字符串 → 直接解析
    - 构建 RenderRequest → DisplayClient.Render → 输出 FilePath + SessionId + URL
- **依赖**: T1.7, T1.8, T2.1
- **验证**: 文件推送和 JSON 推送

### T2.8 ServeCommand (独立 Display 服务)
- **文件**: Commands/ServeCommand.cs
- **内容**:
  - Options: --port (默认 5100), --embed
  - 逻辑:
    - 无 --embed: 启动独立 ArcheryDisplay 进程
    - --embed: 在当前 CLI 进程内启动 WebApplication
  - 输出: "Display 服务已启动: http://localhost:{port}"
- **依赖**: T2.1, Phase 3b (ArcheryDisplay 项目)
- **验证**: 服务启动 + 浏览器可访问

### T2.9 McpCommand (MCP Server)
- **文件**: Commands/McpCommand.cs, Services/McpServerHost.cs
- **内容**:
  - MCP Server stdio transport
  - 注册 3 个工具: archeryQuery, queryAlertByTimeRange, archeryDisplay
  - archeryQuery 默认 --file 输出模式（更适合 AI Agent）
  - 配置从持久化存储读取（无需 env 传递）
- **依赖**: T1.5, T1.6, T1.7, T1.8, T2.1
- **验证**: MCP 协议通信测试

---

## Phase 3: ArcheryDisplay Blazor Server

### T3.1 Program.cs 启动配置
- **文件**: Program.cs, appsettings.json
- **内容**:
  - Blazor Server + Antd Blazor + SignalR + Minimal API
  - CORS: 仅 localhost
  - 端口配置: 默认 5100
  - DI 注册所有服务
- **依赖**: T0.2
- **验证**: `dotnet run` → 浏览器可访问

### T3.2 SessionManager
- **文件**: Services/SessionManager.cs
- **内容**: ConcurrentDictionary<sessionId, RenderSession> + CRUD 方法
- **依赖**: T1.1
- **验证**: 创建/读取/更新/删除会话

### T3.3 DisplayNotificationService + DisplayHub
- **文件**: Services/DisplayNotificationService.cs, Hubs/DisplayHub.cs
- **内容**:
  - SignalR Hub: OnSessionCreated/OnSessionUpdated/OnSessionDeleted
  - NotificationService: IHubContext 推送
- **依赖**: T3.1
- **验证**: 浏览器 WebSocket 连接成功

### T3.4 RenderController (REST API)
- **文件**: Controllers/RenderController.cs, SessionController.cs
- **内容**: POST/PUT/GET/DELETE /api/render 端点
- **依赖**: T3.2, T3.3
- **验证**: HTTP POST → 返回 GUID + URL

### T3.5 ExportController + ExportService
- **文件**: Controllers/ExportController.cs, Services/ExportService.cs
- **内容**:
  - CSV 导出: StringBuilder 手写
  - JSON 导出: System.Text.Json 序列化
  - Excel 导出: MiniExcel 库
  - GET /api/export/{sessionId}/csv|json|excel
- **依赖**: T3.2, MiniExcel NuGet
- **验证**: 下载 CSV/JSON/Excel 文件

### T3.6 _Host.cshtml + Index.razor (主页面框架)
- **文件**: Pages/_Host.cshtml, Pages/Index.razor
- **内容**: Blazor Server Host 页面 + Tab 容器主页面 + SignalR 连接
- **依赖**: T3.1, T3.3
- **验证**: 浏览器打开 → 显示 Tab 界面

### T3.7 TabContainer.razor
- **文件**: Pages/Shared/TabContainer.razor
- **内容**: AntDesign.Tabs + 动态 TabPane + 关闭按钮 + 活跃 Tab 管理
- **依赖**: T3.6
- **验证**: Tab 创建/切换/关闭

### T3.8 QueryInfoPanel.razor (查询信息面板)
- **文件**: Pages/Shared/QueryInfoPanel.razor
- **内容**:
  - AntDesign.Descriptions 展示: Instance/DB/Schema/Table/耗时/行数/来源/时间
  - SQL 展示区 (可展开/折叠)
  - 复制 SQL 按钮
  - Tag 标签: 耗时(蓝)、行数(绿)
- **依赖**: T3.7, T1.1 (QueryContext 模型)
- **验证**: Tab 内展示查询上下文信息

### T3.9 DynamicTable.razor (动态表格核心)
- **文件**: Pages/Shared/DynamicTable.razor
- **内容**:
  - column_list → 动态 AntDesign.Column 定义（使用 CellRender 自定义渲染，Dictionary<string, object?> 无法通过 FieldName 反射取值）
  - rows → Dictionary<string, object?> 列表
  - 分页/排序/筛选
  - 搜索框
  - 大结果集 virtual scroll (>5000 行)
- **依赖**: T3.7, T1.1
- **验证**: 动态列渲染 + 分页交互

### T3.10 CustomInfoPanel.razor (自定义额外信息)
- **文件**: Pages/Shared/CustomInfoPanel.razor
- **内容**:
  - 渲染 RenderRequest.customInfo 的 key-value
  - 无 customInfo 时不渲染（不占空间）
  - AntDesign.Descriptions 展示
- **依赖**: T3.7
- **验证**: 传入 customInfo → 展示额外信息

### T3.11 ExportToolbar.razor (导出工具栏)
- **文件**: Pages/Shared/ExportToolbar.razor
- **内容**:
  - CSV/JSON/Excel 导出按钮
  - 复制表格/复制SQL 按钮
  - JS interop 调用 /api/export/{sessionId}/{format}
- **依赖**: T3.5, T3.7
- **验证**: 点击按钮 → 下载对应格式文件

### T3.12 样式和 JS interop
- **文件**: wwwroot/css/app.css, wwwroot/js/displayInterop.js
- **内容**:
  - SQL 块样式 (code-block)
  - Tab 内容间距
  - JS: downloadFile (触发浏览器下载), openUrl (打开 URL), copyToClipboard (复制)
- **依赖**: T3.x
- **验证**: 样式正确 + JS 功能可用

---

## Phase 4: 集成对接

### T4.1 CLI → Display HTTP 交互验证
- **内容**: 启动 Display 服务 → CLI 执行 --display 查询 → 浏览器 Tab 渲染
- **依赖**: Phase 2 + Phase 3 全部完成
- **验证**: 完整端到端流程

### T4.2 Embed 模式集成
- **内容**: `archery serve --embed` → CLI + Display 同进程 → 查询 → 渲染
- **依赖**: T2.8, T1.8 (DisplayEmbedHost)
- **验证**: Embed 模式下 CLI 命令和 Display 页面共享认证

### T4.3 MCP Server 集成验证
- **内容**: `archery mcp` → MCP 协议通信 → 工具调用 → 结果返回
- **依赖**: T2.9
- **验证**: MCP 工具调用成功返回文件路径

### T4.4 SignalR 实时更新验证
- **内容**: CLI 更新已有 Tab (--session-id) → 浏览器 Tab 数据实时刷新
- **依赖**: T3.3, T4.1
- **验证**: 数据更新后浏览器自动刷新

---

## Phase 5: 构建验证与测试

### T5.1 单元测试 (Archery.Core.Tests)
- **覆盖**:
  - CryptoHelper 加密/解密
  - CookieCache 存取/过期
  - ConfigService 读写配置
  - ResultService 保存/读取
  - QueryResponse 解析

### T5.2 bUnit 组件测试 (ArcheryDisplay.Tests)
- **覆盖**:
  - DynamicTable 渲染不同列数
  - QueryInfoPanel 渲染不同上下文
  - CustomInfoPanel 渲染/隐藏
  - ExportToolbar 按钮存在性

### T5.3 集成测试
- **覆盖**:
  - CLI → Display 完整流程
  - MCP 模式完整流程
  - Embed 模式流程
  - 401 自动重试
  - 导出 CSV/JSON/Excel

### T5.4 构建发布验证
- **内容**:
  - `dotnet build` 无错误
  - `dotnet publish` 单文件发布
  - 发布后 CLI 可独立运行

---

## 执行策略

### 并行化分组

```
Group A (Sequential): ── T0.1 → T0.2 → T0.3

Group B (Parallel, after Group A):
  ── T1.1 (模型层)    ── T1.4 (Cookie缓存)  ── T1.2 (加密模块)

Group C (Sequential, after Group B):
  ── T1.3 → T1.5 → T1.6 → T1.7 → T1.8

Group D (Parallel, after Group C):
  ── T2.x (CLI 命令)  ── T3.x (Display 服务)

Group E (Sequential, after Group D):
  ── T4.1 → T4.2 → T4.3 → T4.4

Group F (Parallel, after Group E):
  ── T5.1  ── T5.2  ── T5.3  ── T5.4
```

### 预估工作量

| Phase | 预估时间 | 优先级 |
|-------|----------|--------|
| Phase 0 | 30min | 🔴 必须 |
| Phase 1 | 2-3h | 🔴 必须 |
| Phase 2 | 1-2h | 🔴 必须 |
| Phase 3 | 3-4h | 🔴 必须 |
| Phase 4 | 1-2h | 🔴 必须 |
| Phase 5 | 1-2h | 🟡 推荐 |

**总预估**: 8-13h

### 关键路径

```
T0.1 → T0.2 → T1.2 → T1.3 → T1.5 → T1.6 → T2.5 → T3.9 → T4.1
```

最关键的依赖链: 脚手架 → 加密 → 配置 → 认证 → 查询 → CLI核心命令 → 动态表格 → 集成验证

---

## 风险与缓解

| 风险 | 缓解 |
|------|------|
| Antd Blazor 动态 Table 不支持 Dictionary<string, object?> | 优先使用 CellRender 方案，HTML table 为备选 |
| .NET 10 与 Antd Blazor 版本兼容问题 | 降级 net8.0 或使用最新 Antd preview |
| DPAPI 在某些 Windows 环境不可用 | fallback 到 AES-256 加密 |
| MCP .NET SDK 不成熟 | 自实现 stdio transport (参考现有 TS MCP) |
| MiniExcel 与 net10.0 不兼容 | 使用 ClosedXML 或手写 CSV only |
