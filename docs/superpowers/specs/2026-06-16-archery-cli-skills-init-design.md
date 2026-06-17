# Archery CLI Skills + Init 命令设计

> 版本: v1.0 | 日期: 2026-06-16 | 状态: 待实现

## 1. 背景与目标

Archery CLI 提供 8 个子命令（config/query/alert/display/serve/mcp），Agent 需要准确知道何时、如何调用对应 CLI 命令。本设计将 CLI 能力浓缩为 4 个 Agent Skill，并新增 `archery init` 命令将 skill 部署到项目的 Agent 配置目录。

### 目标

1. Agent 通过 Skill 准确调用 `archery` CLI 命令（纯 Shell，不走 MCP）
2. `archery init` 一键部署 skill 到 `.cursor/skills/`、`.opencode/skills/`、`.agents/skills/`
3. 已存在的 skill 目录跳过；`--force` 可强制覆盖
4. 与现有 `archery-report-query` skill 共存，init 不部署后者

### 非目标

- 不生成或修改 MCP 配置（`mcp.json`）
- 不将 `archery mcp` 封装为 skill（已选定纯 CLI 路线）
- 不自动部署 `archery-report-query`（报表领域 skill，手动维护）

## 2. 已确认决策

| 项 | 选择 |
|---|---|
| 调用方式 | 纯 CLI Shell（`archery <cmd>`） |
| Skill 拆分 | 4 个功能域 skill |
| init 目标 | `--target cursor\|opencode\|agents\|all`，默认 `all` |
| 跳过策略 | skill 目录存在则跳过；`--force` 强制覆盖整个目录 |
| 工作目录 | 当前工作目录（项目根执行 init） |
| 旧 skill 关系 | 与 `archery-report-query` 共存，init 不部署后者 |
| skill 打包方式 | 发布目录旁挂 `skills/`（方案 A） |

## 3. CLI 命令全景

| 命令 | 说明 | 对应 Skill |
|---|---|---|
| `archery config set` | 设置连接配置（加密存储） | archery-config |
| `archery config get` | 查看当前配置 | archery-config |
| `archery config clear` | 清除配置 | archery-config |
| `archery query` | 执行 SQL 查询 | archery-query |
| `archery alert` | 查询告警总览 | archery-alert |
| `archery display` | 推送结果到 Display | archery-display |
| `archery serve` | 启动 Display 服务 | archery-display |
| `archery mcp` | MCP Server 模式 | **无 skill** |
| `archery init` | 部署 Agent Skills | **新增** |

## 4. Skill 路由决策树

Agent 选择 skill 的快速判断：

```
用户意图？
├─ 配置/凭据/首次使用        → archery-config
├─ 执行 SQL 查数据
│   ├─ 报表 XML/数据源/元数据  → archery-report-query（手动维护，非 init 部署）
│   └─ 通用 SQL 查询           → archery-query
├─ 告警总览/按时间查告警       → archery-alert
└─ 可视化/Display 服务        → archery-display
```

## 5. Skill 详细设计

### 5.1 通用结构

每个 skill 目录：

```
archery-<domain>/
├── SKILL.md              # 主指令（Agent 必读，< 500 行）
└── reference/
    ├── commands.md       # 完整参数表
    ├── output-formats.md # 输出格式与解析（query/alert）
    └── errors.md         # 常见错误与处理
```

### 5.2 archery-config

**name:** `archery-config`

**description:**
```
Configures Archery CLI credentials and connection settings. Use when setting up archery for the first time, changing host/username/password, viewing config, or clearing credentials. Commands: archery config set, archery config get, archery config clear.
```

**触发场景:**
- 首次使用 archery 前配置凭据
- 修改 host、用户名、密码
- 查看或清除配置

**不触发:**
- 执行 SQL 查询（用 archery-query）
- 查告警（用 archery-alert）

**命令速查:**

```bash
# 首次配置（必填 host/username/password）
archery config set --host archery.rezen.work --username <user> --password <pass>

# 可选参数
archery config set --display-url http://localhost:5100 --default-instance <实例> --default-db <库>

# 查看配置（密码默认隐藏）
archery config get
archery config get --show-password    # 仅用户明确要求时

# 清除配置
archery config clear                  # 全部清除
archery config clear --keep-host      # 保留 host
```

**约束:**
1. 执行 `query`/`alert` 前必须先 `config set`
2. 禁止在对话或输出中暴露密码明文（除非用户明确要求 `--show-password`）
3. 配置存储路径：`%APPDATA%/archery-cli/config.enc.json`（Windows）/ `~/.config/archery-cli/`（Linux）

**默认配置值:**
- Host: `archery.rezen.work`
- DisplayServiceUrl: `http://localhost:5100`
- DefaultOutputMode: `Full`

---

### 5.3 archery-query

**name:** `archery-query`

**description:**
```
Executes SQL queries against Archery instances via CLI. Use when the user needs to run SELECT queries, inspect database data, or export query results. NOT for report XML, report data sources, or report metadata (use archery-report-query skill instead). Command: archery query.
```

**触发场景:**
- 用户要执行 SQL 查库
- 需要 JSON 结果、保存文件、或可视化展示
- 通用数据查询（非报表领域）

**不触发:**
- 报表 XML / `report_document` / `report_document_source` → 用 `archery-report-query`
- 告警总览 → 用 `archery-alert`
- 仅启动 Display 服务 → 用 `archery-display`

**命令速查:**

```bash
# 完整 JSON 输出到 stdout
archery query --instance <实例> --db <库> --sql "<SQL>" --full

# 保存到文件，stdout 仅输出文件路径
archery query --instance <实例> --db <库> --sql "<SQL>" --file

# 推送 Display 可视化（自动启动 Display 服务）
archery query --instance <实例> --db <库> --sql "<SQL>" --display --title "标题"
```

**参数:**

| 参数 | 必填 | 默认 | 说明 |
|---|---|---|---|
| `--instance` | 是 | - | Archery 实例名 |
| `--db` | 是 | - | 数据库名 |
| `--sql` | 是 | - | SQL 内容 |
| `--schema` | 否 | `""` | Schema 名 |
| `--table` | 否 | `""` | 表名 |
| `--limit` | 否 | `100` | 返回行数上限 |
| `--full` | 否 | - | 输出完整 JSON |
| `--file` | 否 | - | 保存文件并输出路径 |
| `--display` | 否 | - | 推送 Display 并输出 FilePath/SessionId/URL |
| `--session-id` | 否 | - | 更新已有 Display Tab |
| `--title` | 否 | 自动生成 | Display Tab 标题 |
| `--custom-info` | 否 | - | 额外信息 key=value，可多次 |

**输出模式优先级:** `--full` > `--file` > `--display` > 配置默认（DefaultOutputMode）

**输出格式:**

| 模式 | stdout 内容 |
|---|---|
| `--full` | 完整 QueryResponse JSON（中文不转义） |
| `--file` | 单行文件路径 |
| `--display` | 三行：`FilePath: ...` / `SessionId: ...` / `URL: ...` |

结果文件目录：`%APPDATA%/archery-cli/results/`

**约束:**
1. 默认只执行只读 `SELECT`
2. Shell 中 SQL 含引号或特殊字符需正确转义
3. SQL 标识符保持原始命名与大小写
4. 查询失败时区分：参数错误、表/列不存在、权限问题

---

### 5.4 archery-alert

**name:** `archery-alert`

**description:**
```
Queries Archery alert overview by time range. Use when the user asks for alert summary, alert statistics, or alert overview within a time period. Command: archery alert with timeStart and timeEnd positional arguments.
```

**触发场景:**
- 查询告警总览
- 按时间范围统计告警

**不触发:**
- 完整告警排查工作流（逐条调查、企微报告）→ 用 `alert-overview-wecom-report`
- 通用 SQL 查询 → 用 `archery-query`

**命令速查:**

```bash
# 位置参数：开始时间、结束时间（本地时间）
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --full
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --file
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --display --title "告警总览"
```

**参数:**

| 参数 | 必填 | 说明 |
|---|---|---|
| `timeStart`（位置参数 0） | 是 | 开始时间，格式 `yyyy-MM-dd HH:mm:ss` |
| `timeEnd`（位置参数 1） | 是 | 结束时间，格式 `yyyy-MM-dd HH:mm:ss` |
| `--full` / `--file` / `--display` | 否 | 输出模式，同 archery-query |
| `--session-id` / `--title` | 否 | Display 相关 |

**内部固定上下文（Agent 无需传 instance/db）:**
- Instance: `RZ_BJ_OPS_ADMIN`
- Database: `devops_center`

**与 alert-overview-wecom-report 的边界:**
- 本 skill：仅拉取告警总览原始数据
- alert-overview-wecom-report：完整工作流（去重、逐条排查、审核、企微发送）

---

### 5.5 archery-display

**name:** `archery-display`

**description:**
```
Manages Archery Display visualization service. Use when starting the Display web UI, pushing query results to interactive tables, or updating existing Display tabs. Commands: archery serve, archery display.
```

**触发场景:**
- 启动 Display 可视化服务
- 将已有查询结果推送到 Display 页面
- 更新已有 Display Tab

**不触发:**
- 执行查询并展示（query/alert 加 `--display` 即可，参考 archery-query/archery-alert）
- 配置 Display URL（用 archery-config 的 `--display-url`）

**命令速查:**

```bash
# 启动 Display 服务（推荐 embed 模式，CLI+Display 同进程）
archery serve --embed

# 独立进程模式（需 archery-display.exe 在 archery 同目录）
archery serve
archery serve --port 5100

# 推送已有结果文件到 Display
archery display <文件路径> --title "标题"
archery display <文件路径> --session-id <id> --title "更新标题"
archery display <文件路径> --custom-info env=prod --custom-info owner=team-a
```

**serve 模式对比:**

| 模式 | 命令 | 说明 |
|---|---|---|
| Embed（推荐） | `archery serve --embed` | 同进程，单 exe 部署，共享认证 |
| 独立进程 | `archery serve` | 需 `archery-display.exe` 在同级目录 |

**display 命令参数:**

| 参数 | 必填 | 说明 |
|---|---|---|
| `source`（位置参数） | 是 | 结果文件路径或 JSON 字符串 |
| `--session-id` | 否 | 更新已有 Tab |
| `--title` | 否 | Tab 标题 |
| `--custom-info` | 否 | key=value，可多次传入 |

**自动启动行为:**
- `query --display` / `alert --display` / `display` 执行前自动检测 Display 服务
- 不可达时尝试启动独立进程 `archery-display.exe`
- 若找不到可执行文件，降级输出文件路径并警告

**Display 默认 URL:** `http://localhost:5100`（可通过 `config set --display-url` 修改）

## 6. init 命令设计

### 6.1 命令签名

```bash
archery init [--target <cursor|opencode|agents|all>] [--force]
```

| 参数 | 默认值 | 说明 |
|---|---|---|
| `--target` | `all` | 部署目标平台 |
| `--force` | `false` | 强制覆盖已存在的 skill 目录 |

`--target` 支持多次指定或逗号分隔：`--target cursor,opencode`

### 6.2 平台目录映射

| target | 目标路径（相对当前工作目录） |
|---|---|
| `cursor` | `.cursor/skills/` |
| `opencode` | `.opencode/skills/` |
| `agents` | `.agents/skills/` |
| `all` | 以上三个全部 |

### 6.3 执行流程

```
1. 解析 --target → 目标目录列表
2. 定位 skill 源目录：
   a. <archery.exe 所在目录>/skills/
   b. 开发回退：从程序集位置向上搜索 skills/ 目录
3. 验证源目录包含 4 个 skill 子目录，缺失则报错退出
4. 对每个 target × skill：
   a. 创建 <target>/skills/（如不存在）
   b. 若 <target>/skills/<skill-name>/ 已存在：
      - 无 --force → skipped
      - 有 --force → 删除目录后复制 → overwritten
   c. 否则 → 递归复制 → installed
5. 输出汇总报告，返回 exit code 0（全部成功或跳过）/ 1（有错误）
```

### 6.4 输出格式

```
Archery Skills Init
─────────────────────────────────────────
Source:  C:\tools\archery\skills\
Target:  E:\Work\my-project\.cursor\skills\

  ✓ installed   archery-config
  ✓ installed   archery-query
  ⊘ skipped     archery-alert      (already exists, use --force to overwrite)
  ✓ installed   archery-display

Summary: 3 installed, 1 skipped, 0 overwritten, 0 errors
```

### 6.5 错误处理

| 场景 | 行为 |
|---|---|
| skill 源目录不存在 | 报错：`找不到 skill 源目录，请确认 archery 安装完整` |
| 源目录缺少某个 skill | 报错并列出缺失项 |
| 目标路径无写权限 | 报错并指明路径 |
| 部分 target 成功部分失败 | 继续处理其余，最终 exit code 1 |

## 7. 项目结构变更

```
archery-cli/
├── skills/                              # init 部署源
│   ├── archery-config/
│   ├── archery-query/
│   ├── archery-alert/
│   └── archery-display/
├── docs/
│   └── superpowers/
│       └── specs/
│           └── 2026-06-16-archery-cli-skills-init-design.md
├── src/
│   └── ArcheryCli/
│       ├── Commands/
│       │   └── InitCommand.cs           # 新增
│       └── Services/
│           └── SkillInstaller.cs        # 新增
└── tests/
    └── ArcheryCli.Tests/                # 新增测试项目（如无则创建）
        └── SkillInstallerTests.cs
```

### 7.1 发布配置

`ArcheryCli.csproj` 增加：

```xml
<ItemGroup>
  <Content Include="..\..\skills\**\*">
    <Link>skills\%(RecursiveDir)%(Filename)%(Extension)</Link>
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    <CopyToPublishDirectory>PreserveNewest</CopyToPublishDirectory>
  </Content>
</ItemGroup>
```

## 8. 测试策略

### 8.1 SkillInstaller 单元测试（AAA 模式）

| 测试用例 | 验证 |
|---|---|
| 全新目录安装 | 4 个 skill 全部 installed |
| 目录已存在无 force | skipped，原内容不变 |
| 目录已存在有 force | overwritten，内容更新 |
| target=cursor | 仅写入 .cursor/skills/ |
| target=all | 写入三个平台目录 |
| 源目录缺失 | 抛出/返回错误 |

### 8.2 集成验证

```bash
# 发布后在临时目录测试
archery init --target cursor
ls .cursor/skills/archery-config/SKILL.md
archery init --target cursor          # 第二次应全部 skipped
archery init --target cursor --force  # 应全部 overwritten
```

## 9. README 更新

在 CLI 命令表增加：

| 命令 | 说明 |
|---|---|
| `archery init` | 部署 Agent Skills 到项目目录 (--target, --force) |

增加「Agent Skills」章节，说明 init 用法和 4 个 skill 的用途。
