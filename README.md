# Archery CLI + Display

基于 .NET 10 的 Archery SQL 查询 CLI 工具 + Blazor 可视化展示服务。

## 架构总览

```
┌─────────────────────────────────────────────────────────────────┐
│                     Archery CLI 生态系统                          │
│                                                                  │
│  ┌──────────────┐     ┌──────────────┐     ┌──────────────┐     │
│  │  ArcheryCli  │────▶│ Archery.Core │◀────│ArcheryDisplay│     │
│  │  (CLI 入口)  │     │  (共享核心)   │     │(Blazor 展示) │     │
│  │  - CliFx     │     │  - Auth      │     │  - AntDesign │     │
│  │  - 7 子命令   │     │  - Query     │     │  - SignalR   │     │
│  │  - MCP 模式  │     │  - Crypto    │     │  - REST API  │     │
│  │  - Embed模式 │     │  - Models    │     │  - Export    │     │
│  └──────┬───────┘     └──────────────┘     └──────┬───────┘     │
│         │                                         │             │
│         └── HTTP /api/render + SignalR ───────────▶│             │
│         └── Embed 同进程 ─────────────────────────▶│             │
└─────────────────────────────────────────────────────────────────┘
```

## 安装与部署

### 方式一：一键安装（推荐）

**Windows:**

```powershell
# 1. 发布
./scripts/publish.ps1

# 2. 安装（添加到 PATH）
./scripts/install.ps1

# 3. 打开新终端，使用
archery --help

# 卸载
./scripts/install.ps1 -Uninstall
```

**Linux/macOS:**

```bash
# 1. 发布
dotnet publish src/ArcheryCli -c Release -r linux-x64 --self-contained

# 2. 安装
chmod +x scripts/install.sh
./scripts/install.sh

# 3. 使用
archery --help

# 卸载
./scripts/install.sh --uninstall
```

### 方式二：手动发布

```bash
# Windows x64
dotnet publish src/ArcheryCli -c Release -r win-x64 --self-contained

# Linux x64
dotnet publish src/ArcheryCli -c Release -r linux-x64 --self-contained

# macOS x64
dotnet publish src/ArcheryCli -c Release -r osx-x64 --self-contained
```

输出目录：`./publish/{platform}/`

### 发布产物

发布后生成单个可执行文件：

| 平台 | 文件 | 大小 |
|------|------|------|
| Windows | `archery.exe` | ~60MB |
| Linux | `archery` | ~60MB |
| macOS | `archery` | ~60MB |

> 包含所有依赖项（Archery.Core、ArcheryDisplay、.NET Runtime），无需安装 .NET SDK。

### 全局安装（手动）

**Windows:**

```powershell
# 复制到用户目录
$dest = "$env:LOCALAPPDATA\archery-cli"
New-Item -ItemType Directory -Force -Path $dest
Copy-Item "./publish/win-x64/*" $dest -Recurse

# 添加到 PATH（新终端生效）
[Environment]::SetEnvironmentVariable("Path", $env:Path + ";$dest", "User")
```

**Linux/macOS:**

```bash
# 复制到 /usr/local/bin（需要 sudo）
sudo cp ./publish/linux-x64/archery /usr/local/bin/
sudo chmod +x /usr/local/bin/archery

# 或用户目录
mkdir -p ~/.local/bin
cp ./publish/linux-x64/archery ~/.local/bin/
echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.bashrc
source ~/.bashrc
```

### 开发模式（需要源码）

```bash
dotnet build
dotnet run --project src/ArcheryCli -- config set --host archery.rezen.work --username myuser --password mypass
```

> **注意**: 开发模式使用 `dotnet run --project src/ArcheryCli` 前缀。部署分发后直接使用 `archery` 命令。

## 快速开始

### 1. 配置凭据

```bash
archery config set --host archery.rezen.work --username myuser --password mypass
```

### 2. 查看配置

```bash
archery config get
```

### 3. 启动 Display 服务

```bash
# Embed 模式（推荐: CLI+Display 同进程，共享认证）
archery serve --embed

# 独立进程模式（需先发布 archery-display.exe）
archery serve
```

### 4. 执行查询

```bash
# 完整 JSON 输出
archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT 1" --full

# 保存到文件
archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT * FROM table limit 10" --file

# 推送 Display 可视化
archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT * FROM table limit 10" --display --title "My Query"
```

### 4.1 快捷查询 (fast-query)

```bash
# 添加快捷查询
archery fast-query add hk023 \
  --desc "HK023 报表源" \
  --instance RZ_BJ_OPS_ADMIN \
  --db devops_center \
  --sql "SELECT * FROM report_document_source WHERE document_code='{{code}}' LIMIT 100" \
  --output display \
  --title "HK023"

# 列表 / 执行
archery fast-query ls
archery fast-query hk023 --param code=HK023 --file

# 刷新 Agent skill（动态 catalog）
archery init --force
```

配置存储：`%APPDATA%/archery-cli/fast-queries.json`

**内置快捷查询**（首次加载自动补齐，不覆盖已存在的同名条目）：

| 名称 | 说明 | 参数 |
|------|------|------|
| `pms-hotel-db` | 查询酒店所在 PMS 数据库 | `--param hotel_code='CODE'` 或 `'A','B'` |
| `report-document-source` | 查询报表数据源 | `--param document_code=HK023` |

```bash
archery fast-query pms-hotel-db --param hotel_code='HK001'
archery fast-query report-document-source --param document_code=HK023
```

### 4.2 实例/库缓存

```bash
# 配置白名单（仅拉取指定实例及其库）
archery config set --instance-include "RZ_BJ_OPS_ADMIN,OL_SET_PMS_RO"

# 全量刷新实例/库映射（TTL 7 天）
archery instance refresh

# 按库反查 + 模糊/正则搜索
archery instance find --db devops_center
archery database search devops --table
archery database search devops --type all --table
archery database search --pattern "^report_.*" --regex --type all

# 省略实例（库名在缓存中唯一匹配时；多匹配需显式指定）
archery query --db devops_center --sql "SELECT 1" --full

# 列出表 / 查看表结构（实例同样可省略）
archery instance tables --db devops_center --table
archery instance table-schema --db devops_center --table users
```

### 4.3 SQL 工单（form 优先）

```bash
archery workflow submit \
  --name "Add column" \
  --group TiDB \
  --instance cepf-tidb \
  --db cepf_order \
  --sql "ALTER TABLE orders ADD COLUMN remark VARCHAR(200);"
```

### 5. 告警查询

```bash
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --display
```

### 6. MCP Server 模式

```bash
archery mcp
```

## CLI 命令表

| 命令 | 说明 |
|------|------|
| `archery config set` | 设置 Archery 连接配置（加密存储） |
| `archery config get` | 查看当前配置 |
| `archery config clear` | 清除配置 |
| `archery query` | 执行 SQL 查询 (--instance 可省略) |
| `archery instance refresh` | 全量刷新实例/库缓存 |
| `archery instance ls` | 列出缓存中的实例 |
| `archery instance databases` | 列出实例下的库 |
| `archery instance tables` | 列出库下的表（实时 API；`<instance>` 可省略） |
| `archery instance table-schema` | 查看表结构（DESCRIBE；`<instance>` 可省略） |
| `archery instance find` | 按库名反查实例 |
| `archery database search` | 搜索数据库（模糊/正则；默认 `--db-type mysql --type slave`） |
| `archery group ls/instances` | 资源组与组内实例 |
| `archery sql check/review` | SQL 检查/审核 |
| `archery history ls` | 查询历史 |
| `archery workflow ls/show/check/submit` | SQL 工单管理 |
| `archery fast-query` | 快捷查询管理 (ls/add/set/remove/run) |
| `archery alert` | 查询告警总览 |
| `archery display` | 将结果文件推送至 Display |
| `archery serve` | 启动 Display 服务 (--embed 内嵌) |
| `archery mcp` | MCP Server 模式 (JSON-RPC stdio) |
| `archery init` | 部署 Agent Skills 到项目目录 (--target, --force) |

## Agent Skills

`archery init` 将 bundled skills 部署到当前工作目录下的 Agent 配置目录：

```bash
# 部署到 .cursor、.opencode、.agents（默认 all）
archery init

# 仅部署到 Cursor
archery init --target cursor

# 强制覆盖已存在的 skill
archery init --force
```

| Skill | 用途 |
|-------|------|
| `archery-config` | 配置凭据 (`config set/get/clear`，含实例黑白名单) |
| `archery-instance` | 实例/库/表列表与精确反查 (`instance`/`group`) |
| `archery-table-schema` | 表结构查看 (`instance table-schema`) |
| `archery-database-search` | 数据库模糊/正则搜索 (`database search`) |
| `archery-workflow` | SQL 工单 (`workflow`) |
| `archery-sql-audit` | SQL 检查/审核与历史 (`sql`/`history`) |
| `archery-query` | 通用 SQL 查询 (`query`) |
| `archery-fast-query` | 快捷查询 (`fast-query`，**init 时动态生成**) |
| `archery-alert` | 告警总览查询 (`alert`) |
| `archery-display` | Display 服务与可视化 (`serve`/`display`) |

> 报表领域查询（`report_document` 等）仍使用手动维护的 `archery-report-query` skill，init 不部署该 skill。

## 输出模式

| 模式 | 标志 | 输出 |
|------|------|------|
| Full | `--full` | stdout 输出完整 JSON |
| File | `--file` | 输出文件路径 |
| Display | `--display` | 输出 **FilePath + SessionId + URL** + 打开浏览器 |

> `--display` 同时保存结果到 `%APPDATA%/archery-cli/results/` 并提供文件路径和会话 ID。

## Display 服务 API

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/render` | 新建渲染会话 |
| PUT | `/api/render/{sessionId}` | 更新会话 |
| GET | `/api/sessions` | 列出所有会话 |
| DELETE | `/api/render/{sessionId}` | 删除会话 |
| GET | `/api/export/{sessionId}/{format}` | 导出(CSV/JSON/Excel) |
| GET | `/health` | 健康检查 |

## 认证流程

```
GET  /login/       → 获取 csrftoken (Set-Cookie)
POST /authenticate/ → 提交 username/password → 获取 sessionid + csrftoken
Cookie 缓存: 内存 25min TTL + 文件持久化重启恢复
401 响应: 自动清除缓存 + 重新登录 + 重试一次
```

## 加密策略

| 平台 | 方案 |
|------|------|
| Windows | DPAPI CurrentUser |
| Linux/macOS | AES-256-GCM + HMAC-SHA256(salt + hostname + username) |

配置存储在 `%APPDATA%/archery-cli/config.enc.json`，密码加密存储。

## Display 页面功能

- **Tab 管理**: 每个查询结果独立 Tab，按 SessionId 切换
- **查询信息**: 展示 Instance/DB/Schema/Table/SQL/耗时/行数
- **动态表格**: AntDesign Table 自动适配 column_list，支持分页、排序
- **自定义信息**: CLI 可传入 key-value 颢外信息展示
- **导出**: CSV / JSON / Excel 一键下载
- **实时更新**: SignalR WebSocket 推送，CLI 更新自动刷新

## 技术栈

| 层 | 技术 |
|----|------|
| CLI | .NET 10 + CliFx 3.0 |
| Core | .NET 10 classlib |
| Display | Blazor Server + AntDesign 1.6 + SignalR |
| Export | MiniExcel 1.44 (Excel) |
| Crypto | DPAPI + AES-256-GCM |

## MCP 配置

```json
{
  "mcpServers": {
    "archery-cli": {
      "command": "archery",
      "args": ["mcp"]
    }
  }
}
```

启动：`archery mcp`（stdio transport）。凭据通过 `archery config set` 持久化，无需在 MCP 配置中传递。

完整 MCP 工具参考见 [docs/mcp-tools.md](docs/mcp-tools.md)。

### MCP 工具列表

| 工具 | 说明 |
|------|------|
| `archeryQuery` | 执行 SQL 查询 |
| `queryAlertByTimeRange` | 查询告警总览 |
| `archeryDisplay` | 推送结果到 Display |
| `getInstances` | 列出缓存中的实例 |
| `getDatabases` | 列出实例下的库 |
| `getTables` | 列出库下的表（`instanceName` 可省略） |
| `getTableSchema` | 查看表结构（`instanceName` 可省略） |
| `findInstancesByDb` | 按库名反查实例 |
| `searchDatabases` | 搜索数据库（模糊/正则） |
| `refreshInstanceCatalog` | 刷新实例/库缓存 |
| `getQueryHistory` | 查询历史 |
| `sqlCheck` / `sqlReview` | SQL 检查/审核 |
| `getResourceGroups` / `getGroupInstances` | 资源组与组内实例 |
| `checkSql` / `submitWorkflow` | 工单检查/提交 |
| `getWorkflowList` / `getWorkflowDetail` | 工单列表/详情 |

### `searchDatabases` 参数

与 CLI `database search` 对应，过滤依据 catalog 中存储的 `DbType` / `InstanceType` 字段：

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `pattern` | 是 | - | 搜索模式（模糊子串或正则） |
| `regex` | 否 | `false` | 是否使用正则 |
| `dbType` | 否 | `mysql` | 数据库引擎；`all` = 不过滤 |
| `type` | 否 | `slave` | 实例角色 `slave`/`master`/`RO`/`RW`；`all` = 不过滤 |
| `instanceName` | 否 | - | 限定单个实例 |

```json
{
  "pattern": "devops",
  "dbType": "mysql",
  "type": "slave"
}
```

响应示例：

```json
{
  "success": true,
  "pattern": "devops",
  "regex": false,
  "dbType": "mysql",
  "type": "slave",
  "count": 1,
  "results": [
    {
      "database": "devops_backup",
      "instanceName": "OL_SET_PMS_RO",
      "dbType": "mysql",
      "instanceType": "slave"
    }
  ]
}
```

## 运行模式对比

| 模式 | 命令 | 说明 |
|------|------|------|
| Embed | `archery serve --embed` | CLI+Display 同进程，共享认证，单 exe |
| 独立进程 | `archery serve` | Display 独立运行，需额外 archery-display.exe |
| MCP | `archery mcp` | 作为 MCP Server 运行 (stdio transport) |
