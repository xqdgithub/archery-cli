# Archery CLI

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Release](https://img.shields.io/github/v/release/xqdgithub/archery-cli)](https://github.com/xqdgithub/archery-cli/releases)

基于 .NET 10 的 [Archery](https://github.com/hhyo/Archery) SQL 审核平台 CLI 工具，附带 Blazor 可视化展示服务与 MCP Server，适用于终端查询、浏览器可视化及 AI Agent 集成。

**English:** A cross-platform CLI for [Archery](https://github.com/hhyo/Archery) with embedded Blazor visualization and MCP server support for AI agents.

## 特性

- **SQL 查询** — Full JSON / 文件 / Display 浏览器可视化三种输出
- **实例目录** — 实例/库缓存、表结构、按库反查、模糊/正则搜索
- **SQL 工单** — 检查、审核、提交与历史查询
- **快捷查询** — 命名模板 + 参数替换，自动生成 Agent Skill catalog
- **Embed Display** — 单进程启动 CLI + Blazor 可视化（`archery serve --embed`）
- **MCP Server** — stdio JSON-RPC，18+ 工具供 Cursor 等 AI 工具调用
- **Agent Skills** — `archery init` 一键部署 bundled skills
- **跨平台单文件** — Windows / Linux / macOS（x64 & arm64），无需安装 .NET 运行时
- **凭据加密** — Windows DPAPI / Linux·macOS AES-256-GCM

## 架构概览

```
┌─────────────────────────────────────────────────────────────────┐
│                     Archery CLI 生态系统                          │
│                                                                  │
│  ┌──────────────┐     ┌──────────────┐     ┌──────────────┐     │
│  │  ArcheryCli  │────▶│ Archery.Core │◀────│ArcheryDisplay│     │
│  │  (CLI 入口)  │     │  (共享核心)   │     │(Blazor 展示) │     │
│  │  - CliFx     │     │  - Auth      │     │  - AntDesign │     │
│  │  - MCP 模式  │     │  - Query     │     │  - SignalR   │     │
│  │  - Embed模式 │     │  - Crypto    │     │  - REST API  │     │
│  └──────┬───────┘     └──────────────┘     └──────┬───────┘     │
│         │                                         │             │
│         └── HTTP /api/render + SignalR ───────────▶│             │
│         └── Embed 同进程 ─────────────────────────▶│             │
└─────────────────────────────────────────────────────────────────┘
```

详细设计见 [ARCHITECTURE.md](ARCHITECTURE.md)。

## 环境要求

| 场景 | 要求 |
|------|------|
| **使用 Release 二进制** | 无额外依赖 |
| **从源码构建** | [.NET 10 SDK](https://dotnet.microsoft.com/download)（见 [global.json](global.json)） |
| **连接目标** | 可访问的 Archery 实例及有效账号 |

## 安装

### 方式一：GitHub Release（推荐）

1. 从 [Releases](https://github.com/xqdgithub/archery-cli/releases) 下载对应平台压缩包并解压
2. 运行安装脚本：

**Windows**

```powershell
.\win-x64\install.ps1

# 卸载
.\win-x64\install.ps1 -Uninstall
```

**Linux / macOS**

```bash
chmod +x install.sh && ./install.sh

# 卸载
./install.sh --uninstall
```

> Release 包根目录的 `install.sh` 会自动检测 OS 与 CPU 架构（`linux-x64` / `linux-arm64` / `osx-x64` / `osx-arm64`）。

3. 打开**新终端**，验证安装：

```bash
archery --help
```

### 方式二：从源码构建

```powershell
# 克隆仓库
git clone https://github.com/xqdgithub/archery-cli.git
cd archery-cli

# 发布（默认 win-x64；加 -Platform all 发布全平台）
./scripts/publish.ps1

# 安装
./scripts/install.ps1          # Windows
./scripts/install.sh           # Linux/macOS
```

**手动发布指定平台：**

```bash
dotnet publish src/ArcheryCli -c Release -r linux-x64 --self-contained \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
  -o ./publish/linux-x64
```

| 平台 | RID | 产物 |
|------|-----|------|
| Windows x64 | `win-x64` | `archery.exe` (~60 MB) |
| Linux x64 | `linux-x64` | `archery` |
| Linux arm64 | `linux-arm64` | `archery` |
| macOS x64 | `osx-x64` | `archery` |
| macOS arm64 | `osx-arm64` | `archery` |

产物为单文件自包含可执行程序（含 Archery.Core、ArcheryDisplay、.NET Runtime），无需安装 .NET SDK。

## 快速开始

```bash
# 1. 配置凭据（host 替换为你的 Archery 地址）
archery config set --host archery.example.com --username myuser --password mypass

# 2. 查看配置
archery config get

# 3. 执行查询
archery query --instance MY_INSTANCE --db my_db --sql "SELECT 1" --full

# 4. 启动 Display（Embed 模式，推荐）
archery serve --embed

# 5. 推送可视化
archery query --instance MY_INSTANCE --db my_db --sql "SELECT * FROM users LIMIT 10" \
  --display --title "Users"
```

### 开发模式

```bash
dotnet build
dotnet run --project src/ArcheryCli -- config set --host archery.example.com --username myuser --password mypass
dotnet run --project src/ArcheryCli -- query --instance MY_INSTANCE --db my_db --sql "SELECT 1" --full
```

> 安装 Release 二进制后直接使用 `archery` 命令，无需 `dotnet run` 前缀。

## 常用功能

### 快捷查询 (quick-query)

```bash
archery quick-query add my-report \
  --desc "示例报表" \
  --instance MY_INSTANCE \
  --db my_db \
  --sql "SELECT * FROM report WHERE code='{{code}}' LIMIT 100" \
  --output display \
  --title "Report"

archery quick-query ls
archery quick-query my-report --param code=HK023 --file

# 内置快捷查询：pms-hotel-db、report-document-source、alert-overview
archery quick-query alert-overview \
  --param "timeStart=2026-06-16 00:00:00" \
  --param "timeEnd=2026-06-16 23:59:59" --full

# 刷新 Agent skill（动态 catalog）
archery init --force
```

配置存储：`%USERPROFILE%\.config\archery-cli\quick-queries.json`（Linux/macOS：`~/.config/archery-cli/`）  
结果/缓存：`%APPDATA%\archery-cli\`（Linux：`~/.local/share/archery-cli/`）

### 实例/库缓存

```bash
archery config set --instance-include "INSTANCE_A,INSTANCE_B"
archery instance refresh
archery instance find --db my_db
archery database search devops --table
archery instance tables --db my_db --table
archery instance table-schema --db my_db --table users
```

### SQL 工单

```bash
archery workflow submit \
  --name "Add column" \
  --group MyGroup \
  --instance my_instance \
  --db my_db \
  --sql "ALTER TABLE orders ADD COLUMN remark VARCHAR(200);"
```

### MCP Server

```bash
archery mcp
```

Cursor 配置示例：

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

完整 MCP 工具参考见 [docs/mcp-tools.md](docs/mcp-tools.md)。

### Agent Skills

```bash
archery init                  # 部署到 .cursor、.opencode、.agents
archery init --target cursor  # 仅 Cursor
archery init --force          # 覆盖已存在的 skill
```

| Skill | 用途 |
|-------|------|
| `archery-config` | 配置凭据与实例黑白名单 |
| `archery-instance` | 实例/库/表列表与反查 |
| `archery-table-schema` | 表结构查看 |
| `archery-database-search` | 数据库模糊/正则搜索 |
| `archery-workflow` | SQL 工单 |
| `archery-sql-audit` | SQL 检查/审核与历史 |
| `archery-query` | 通用 SQL 查询 |
| `archery-quick-query` | 快捷查询（init 时动态生成，含内置告警总览 `alert-overview`） |
| `archery-display` | Display 服务与可视化 |

## CLI 命令参考

| 命令 | 说明 |
|------|------|
| `archery config set/get/clear` | Archery 连接配置（加密存储） |
| `archery query` | 执行 SQL 查询（`--instance` 可省略） |
| `archery instance refresh/ls/databases/tables/table-schema/find` | 实例/库/表管理 |
| `archery database search` | 搜索数据库（模糊/正则） |
| `archery group ls/instances` | 资源组与组内实例 |
| `archery sql check/review` | SQL 检查/审核 |
| `archery history ls` | 查询历史 |
| `archery workflow ls/show/check/submit` | SQL 工单 |
| `archery quick-query` | 快捷查询 (ls/add/set/remove/run)，内置告警总览 `alert-overview` |
| `archery instance databases` | 列出实例下数据库 |
| `archery instance table-schema` | 查看表结构 |
| `archery database search` | 搜索数据库 |
| `archery display` | 推送结果至 Display |
| `archery serve` | 启动 Display（`--embed` 内嵌） |
| `archery mcp` | MCP Server（stdio） |
| `archery init` | 部署 Agent Skills |

### 输出模式

| 模式 | 标志 | 输出 |
|------|------|------|
| Full | `--full` | stdout 完整 JSON |
| File | `--file` | 结果文件路径 |
| Display | `--display` | FilePath + SessionId + URL，并打开浏览器 |

## Display API

| Method | Path | 说明 |
|--------|------|------|
| POST | `/api/render` | 新建渲染会话 |
| PUT | `/api/render/{sessionId}` | 更新会话 |
| GET | `/api/sessions` | 列出会话 |
| DELETE | `/api/render/{sessionId}` | 删除会话 |
| GET | `/api/export/{sessionId}/{format}` | 导出 CSV/JSON/Excel |
| GET | `/health` | 健康检查 |

## 技术栈

| 层 | 技术 |
|----|------|
| CLI | .NET 10 + CliFx 3.0 |
| Core | .NET 10 classlib |
| Display | Blazor Server + Ant Design 1.6 + SignalR |
| Export | MiniExcel 1.44 |
| Crypto | DPAPI + AES-256-GCM |

## 文档

| 文档 | 说明 |
|------|------|
| [ARCHITECTURE.md](ARCHITECTURE.md) | 架构设计、认证流程、加密策略 |
| [docs/mcp-tools.md](docs/mcp-tools.md) | MCP 工具完整参考 |
| [CHANGELOG.md](CHANGELOG.md) | 版本变更记录 |
| [docs/release-v1.0.0.md](docs/release-v1.0.0.md) | v1.0.0 发布说明（GitHub Release 正文） |

## 参与贡献

欢迎提交 Issue 与 Pull Request。

1. Fork 本仓库
2. 创建特性分支：`git checkout -b feature/my-feature`
3. 提交变更并确保测试通过：`dotnet test`
4. 发起 Pull Request

## 许可证

本项目采用 [MIT License](LICENSE) 开源。

## 相关项目

- [Archery](https://github.com/hhyo/Archery) — SQL 审核查询平台（本项目为其客户端工具，非 Archery 官方项目）
