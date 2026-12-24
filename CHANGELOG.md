# Changelog

本项目的所有重要变更均记录于此。格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [Unreleased]

### Added

- 内置快捷查询 `alert-overview`：按时间范围查询告警总览，参数 `timeStart` / `timeEnd`

### Changed

- CLI 剥离 Display 功能：移除 `display` / `serve` 命令、`--display` / `--session-id` / `--title` / `--custom-info` 选项、MCP `archeryDisplay` 工具、`archery-display` skill 及 `DisplayServiceUrl` 配置
- 旧配置或快捷查询中保存的 Display 输出模式在加载时自动降级为 Full
- `src/ArcheryDisplay` 保留为独立项目，不再由 CLI 内置

### Removed

- 移除 `archery alert` 命令，告警总览改由 `archery quick-query alert-overview` 提供
- 移除 MCP 工具 `queryAlertByTimeRange`
- 移除 bundled skill `archery-alert`

## [1.0.0] - 2026-06-22

首个公开发布版本。面向 [Archery](https://github.com/hhyo/Archery) SQL 审核平台的 CLI 工具，集成 Blazor 可视化展示与 MCP Server，支持 AI Agent 工作流。

### Added

#### CLI 核心

- **配置管理** (`archery config`)：加密存储 Archery 连接凭据；支持实例黑白名单
- **SQL 查询** (`archery query`)：Full / File / Display 三种输出模式；实例名可按库名从缓存自动解析
- **实例与库目录** (`archery instance` / `archery database`)：实例/库缓存、表列表、表结构、按库反查、模糊/正则搜索
- **资源组** (`archery group`)：列出资源组及组内实例
- **SQL 审核** (`archery sql` / `archery history`)：语法检查、审核提交、查询历史
- **SQL 工单** (`archery workflow`)：工单列表、详情、检查、提交
- **快捷查询** (`archery fast-query`)：命名模板查询，支持参数替换与动态 Agent Skill 生成
- **告警查询** (`archery alert`)：按时间范围查询告警总览
- **Display 服务** (`archery serve`)：Embed 同进程 / 独立进程两种模式
- **结果推送** (`archery display`)：将查询结果推送至 Display 可视化
- **MCP Server** (`archery mcp`)：stdio JSON-RPC，供 Cursor 等 AI 工具调用
- **Agent Skills 部署** (`archery init`)：一键部署 bundled skills 到 `.cursor` / `.opencode` / `.agents`

#### Display 可视化

- Blazor Server + Ant Design 动态表格（分页、排序）
- SignalR 实时推送，CLI 更新自动刷新 Tab
- 导出 CSV / JSON / Excel
- REST API：`/api/render`、`/api/sessions`、`/api/export`、`/health`

#### 安全与跨平台

- Windows：DPAPI 加密凭据
- Linux / macOS：AES-256-GCM + HMAC-SHA256 派生密钥
- 单文件自包含发布（`win-x64`、`linux-x64`、`linux-arm64`、`osx-x64`、`osx-arm64`）

#### 安装与发布

- `scripts/publish.ps1`：多平台单文件发布
- `scripts/install.ps1` / `scripts/install.sh`：用户级安装（PATH）
- `scripts/install-package.sh`：Release 包跨平台安装入口

### 文档

- [README.md](README.md)：快速开始与命令参考
- [ARCHITECTURE.md](ARCHITECTURE.md)：架构设计
- [docs/mcp-tools.md](docs/mcp-tools.md)：MCP 工具完整参考

[Unreleased]: https://github.com/xqdgithub/archery-cli/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/xqdgithub/archery-cli/releases/tag/v1.0.0
