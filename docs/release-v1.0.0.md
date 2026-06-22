# Archery CLI v1.0.0

首个公开发布版本 —— 面向 [Archery](https://github.com/hhyo/Archery) 的 SQL 查询 CLI，内置 Blazor 可视化展示与 MCP Server，可接入 Cursor 等 AI Agent。

## 亮点

- **一条命令查 SQL**：`archery query`，支持 JSON / 文件 / 浏览器可视化三种输出
- **Embed Display**：`archery serve --embed` 单进程启动 CLI + 可视化，无需额外服务
- **MCP 集成**：`archery mcp` 暴露 18+ 工具，AI 可直接查库、搜库、提交工单
- **Agent Skills**：`archery init` 部署 bundled skills，含动态生成的 `fast-query` catalog
- **跨平台单文件**：Windows / Linux / macOS（x64 & arm64），无需安装 .NET 运行时

## 安装

### 从 Release 下载（推荐）

1. 前往 [Releases](https://github.com/xqdgithub/archery-cli/releases/tag/v1.0.0) 下载对应平台压缩包
2. 解压后安装：

**Windows**

```powershell
.\win-x64\install.ps1
```

**Linux / macOS**

```bash
chmod +x install.sh && ./install.sh
```

3. 打开新终端验证：`archery --help`

### 从源码构建

```bash
git clone https://github.com/xqdgithub/archery-cli.git
cd archery-cli
./scripts/publish.ps1 -Platform all   # 或指定 win-x64 / linux-x64 等
```

## 快速开始

```bash
# 1. 配置 Archery 连接（替换为你的 Archery 地址）
archery config set --host archery.example.com --username myuser --password mypass

# 2. 执行查询
archery query --instance my_instance --db my_db --sql "SELECT 1" --full

# 3. 启动可视化（Embed 模式）
archery serve --embed

# 4. 推送结果到浏览器
archery query --instance my_instance --db my_db --sql "SELECT * FROM users LIMIT 10" --display --title "Users"
```

## MCP 配置（Cursor）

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

凭据通过 `archery config set` 本地加密存储，无需在 MCP 配置中传递密码。

## 支持平台

| 平台 | RID | 产物 |
|------|-----|------|
| Windows x64 | `win-x64` | `archery.exe` |
| Linux x64 | `linux-x64` | `archery` |
| Linux arm64 | `linux-arm64` | `archery` |
| macOS x64 | `osx-x64` | `archery` |
| macOS arm64 | `osx-arm64` | `archery` |

单文件约 60 MB（含 .NET Runtime 与 Display 组件）。

## 完整变更

详见 [CHANGELOG.md](../CHANGELOG.md#100---2026-06-22)。

## 反馈

- [Issue Tracker](https://github.com/xqdgithub/archery-cli/issues)
- [Discussions](https://github.com/xqdgithub/archery-cli/discussions)
