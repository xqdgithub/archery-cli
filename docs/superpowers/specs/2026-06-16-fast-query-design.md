# Archery CLI Fast-Query 快捷查询设计

> 版本: v1.0 | 日期: 2026-06-16 | 状态: 已实现

## 1. 背景与目标

Archery CLI 已有 `archery query` 执行任意 SQL，以及 `archery alert` 内置固定模板查询。用户希望新增 **fast-query**：将常用 SQL 保存为用户级配置，后续通过名称一键执行，内部仍走现有 query 链路（认证、结果保存、输出模式、Display）。

### 目标

1. 支持快捷查询的 CRUD（`ls` / `show` / `add` / `set` / `remove`）
2. 支持按名称执行（`run <name>` 及简写 `<name>`），内部复用 query 执行逻辑
3. 支持 SQL 占位符 `{{var}}` + 运行时 `--param`
4. 支持运行时覆盖 `instance` / `db` / `sql` 等字段
5. 每条快捷查询保存完整 QueryParams + 默认输出选项
6. `archery init` 部署 skills 时，根据当前 `fast-queries.json` **动态生成** `archery-fast-query` skill

### 非目标（v1 明确不做）

- 项目级 `.archery/fast-queries.json`（团队共享）
- **fast-query 相关 MCP 工具**（不新增 `archeryFastQuery` 等 MCP 接口；现有 MCP 三工具不变）
- SQL 加密存储
- 占位符默认值语法（如 `{{code:HK023}}`）
- 配置变更后自动刷新 skill（需手动 `archery init --force`）
- init 后文件监听 / 热更新

## 2. 已确认决策

| 项 | 选择 |
|---|---|
| 存储位置 | 用户级 `%APPDATA%/archery-cli/fast-queries.json` |
| 存储格式 | 明文 JSON，与 `config.enc.json` 分离 |
| 架构方案 | 独立文件 + `FastQueryService` + 抽取 `QueryExecutionService` |
| 占位符 | `{{varName}}`，执行时 `--param key=value` 替换 |
| 运行时覆盖 | 支持 `--instance` / `--db` / `--sql` / `--schema` / `--table` / `--limit` |
| 条目字段 | 完整 QueryParams + `defaultOutputMode` + `defaultDisplayTitle` |
| add / set 语义 | `add` 重名报错；`set` 不存在报错（非 upsert） |
| name 规则 | `[a-zA-Z0-9_-]`，1–64 字符，大小写敏感 |
| init skill | 模板 + `FastQuerySkillGenerator` 动态渲染 catalog |
| MCP | v1 不实现 fast-query MCP |

## 3. 命令设计

### 3.1 命令树

```
archery fast-query ls [--json]
archery fast-query show <name> [--json]
archery fast-query add <name> [options]
archery fast-query set <name> [options]
archery fast-query remove <name>
archery fast-query run <name> [options]
archery fast-query <name> [options]          # run 简写
```

**简写路由**：若第一个参数不是保留子命令（`ls` | `show` | `add` | `set` | `remove` | `run`），则视为 `run <name>`。name 与保留字冲突时须使用 `run`。

### 3.2 add / set 选项

| 选项 | 说明 | add 必填 |
|------|------|----------|
| `--desc` | 描述 | 否 |
| `--instance` | 实例名 | **是** |
| `--db` | 数据库名 | **是** |
| `--sql` | SQL（可含 `{{var}}`） | **是** |
| `--schema` | Schema | 否 |
| `--table` | 表名 | 否 |
| `--limit` | 行数上限，默认 100 | 否 |
| `--output` | 默认输出：`full` / `file` / `display` | 否 |
| `--title` | Display 默认 Tab 标题 | 否 |

`set` 仅更新传入的选项，未传字段保持原值。

### 3.3 run 选项

| 选项 | 说明 |
|------|------|
| `--instance` / `--db` / `--sql` / `--schema` / `--table` / `--limit` | 运行时覆盖（CLI 优先于条目默认值） |
| `--param key=value` | 可多次；替换 SQL 中 `{{key}}` |
| `--full` / `--file` / `--display` | 覆盖输出模式 |
| `--title` / `--session-id` / `--custom-info` | Display 相关，与 `query` 一致 |

### 3.4 输出模式优先级

```
--full | --file | --display  >  条目 defaultOutputMode  >  ArcheryConfig.DefaultOutputMode
```

Display title 优先级：

```
--title  >  条目 defaultDisplayTitle  >  "快捷查询-{name}"
```

### 3.5 示例

```bash
# 新增
archery fast-query add hk023 \
  --desc "HK023 报表源" \
  --instance RZ_BJ_OPS_ADMIN \
  --db devops_center \
  --sql "SELECT * FROM report_document_source WHERE document_code='{{code}}' LIMIT 100" \
  --output display \
  --title "HK023"

# 列表
archery fast-query ls

# 执行（占位符 + 覆盖输出）
archery fast-query hk023 --param code=HK024 --file

# 临时改 SQL
archery fast-query run hk023 --sql "SELECT count(*) FROM report_document_source"

# 删除
archery fast-query remove hk023
```

## 4. 数据模型与存储

### 4.1 文件路径

```
Windows: %APPDATA%/archery-cli/fast-queries.json
Linux:   ~/.config/archery-cli/fast-queries.json
macOS:   ~/.config/archery-cli/fast-queries.json
```

### 4.2 JSON 结构

```json
{
  "version": 1,
  "queries": {
    "hk023": {
      "name": "hk023",
      "description": "HK023 报表源",
      "instanceName": "RZ_BJ_OPS_ADMIN",
      "dbName": "devops_center",
      "schemaName": "",
      "tableName": "",
      "sqlContent": "SELECT * FROM report_document_source WHERE document_code='{{code}}'",
      "limitNumber": 100,
      "defaultOutputMode": "display",
      "defaultDisplayTitle": "HK023",
      "createdAt": "2026-06-16T10:00:00",
      "updatedAt": "2026-06-16T10:00:00"
    }
  }
}
```

### 4.3 C# 模型（Archery.Core）

```csharp
public class FastQueryStore
{
    public int Version { get; set; } = 1;
    public Dictionary<string, FastQueryEntry> Queries { get; set; } = new();
}

public class FastQueryEntry
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string InstanceName { get; set; } = "";
    public string DbName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string SqlContent { get; set; } = "";
    public int LimitNumber { get; set; } = 100;
    public OutputMode? DefaultOutputMode { get; set; }
    public string? DefaultDisplayTitle { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### 4.4 占位符规则

- 语法：`{{varName}}`，`varName` 匹配 `[a-zA-Z_][a-zA-Z0-9_]*`
- 执行前扫描最终 SQL，列出所有占位符；缺失 `--param` 则报错并提示缺失变量名
- 替换为字面量字符串，不做 SQL 解析或自动转义（由用户保证安全）
- v1 不支持默认值、类型校验、嵌套占位符

## 5. 架构与组件

### 5.1 组件划分

| 组件 | 项目 | 职责 |
|------|------|------|
| `FastQueryService` | Archery.Core | JSON 读写、CRUD、命名校验 |
| `PlaceholderResolver` | Archery.Core | 解析并替换 `{{var}}` |
| `QueryExecutionService` | Archery.Core 或 ArcheryCli | 从 QueryCommand 抽取：查库 → 存文件 → 按模式输出 |
| `FastQuerySkillGenerator` | ArcheryCli | 读 fast-queries，渲染 skill 模板 |
| `FastQuery*Command` | ArcheryCli | ls / show / add / set / remove / run 命令 |
| `FastQueryRouterCommand` | ArcheryCli | 可选：处理 `fast-query <name>` 简写路由 |

### 5.2 执行流程

```
fast-query run <name>
  → FastQueryService.Get(name)
  → 合并 CLI 覆盖项（instance/db/sql/schema/table/limit）
  → PlaceholderResolver.Replace(sql, params)
  → QueryExecutionService.Execute(queryParams, outputOptions)
  → ArcheryQueryService.QueryAsync → ResultService → Full/File/Display
```

`QueryCommand` 与 `FastQueryRunCommand` 均委托 `QueryExecutionService`，避免复制 Display / 文件输出逻辑。

### 5.3 ls / show 输出

**ls 默认（表格）**：

```
NAME     DESCRIPTION          INSTANCE           DB              OUTPUT
hk023    HK023 报表源         RZ_BJ_OPS_ADMIN    devops_center   display
```

**show**：输出完整字段（含 SQL、占位符列表、时间戳）。

**--json**：机器可读 JSON，便于脚本与 Agent 解析。

## 6. Init 动态 Skill 部署

### 6.1 模板目录结构

bundled 模板随 exe 发布（`skills/archery-fast-query/`）：

```
archery-fast-query/
├── SKILL.md.template
└── reference/
    ├── commands.md              # 静态
    ├── output-formats.md        # 静态
    ├── errors.md                # 静态
    └── catalog.md.template      # 动态
```

### 6.2 生成逻辑

`archery init` 时，对 `archery-fast-query` 特殊处理：

1. `FastQueryService.Load()` 读取用户配置（不存在则空 catalog）
2. `FastQuerySkillGenerator.Render(store)` 生成 `SKILL.md` 与 `reference/catalog.md`
3. 复制静态 reference 文件到目标目录
4. 写入 `.cursor/skills/`、`.opencode/skills/`、`.agents/skills/`（按 `--target`）

### 6.3 动态内容

**SKILL.md frontmatter 示例**：

```yaml
---
name: archery-fast-query
description: Runs saved Archery fast queries (3 configured). Use when the task matches: hk023, user-list, ... Commands: archery fast-query run <name>. NOT for ad-hoc SQL (use archery-query).
---
```

**catalog.md 每条目包含**：

| 字段 | 写入 skill |
|------|------------|
| name / description | 是 |
| instance / db | 是 |
| 占位符列表 | 是 |
| 默认 output / title | 是 |
| 示例执行命令 | 是 |
| SQL 全文 | 截断预览（前 120 字符）；完整 SQL 用 `archery fast-query show <name>` |

**空 catalog**：仍部署 skill，catalog 说明「当前无快捷查询」，并指引 `fast-query add` 与 `init --force` 刷新。

### 6.4 SkillInstaller 变更

- `SkillPathHelper.BundledSkillNames` 增加 `archery-fast-query`
- `IsValidSkillsSource` 要求存在模板目录（含 `.template` 文件）
- `InstallOne` 对 `archery-fast-query` 调用生成器而非纯复制
- init 输出示例：`✓ installed archery-fast-query (generated, 3 queries)`

### 6.5 与现有 skills 关系

- **archery-query**（静态）：任意 SQL；SKILL.md 增加一句——若任务匹配已配置 fast-query，优先 `archery-fast-query`
- **archery-fast-query**（动态）：已保存快捷查询的一键执行
- **archery-report-query**：不变，init 不部署

### 6.6 用户提示

`fast-query add` / `set` / `remove` 成功后 stdout 提示：

```
已保存。运行 archery init --force 可刷新 Agent skill 目录。
```

## 7. 错误处理

| 场景 | 行为 |
|------|------|
| fast-queries.json 不存在 | 视为空库；ls 空列表；add 创建文件 |
| JSON 损坏 | 报错，提示备份修复，不静默覆盖 |
| add 重名 | 报错，提示使用 `set` |
| set / run / remove 不存在 | 报错 |
| name 不符合规则 | 校验失败 |
| add 缺少 instance/db/sql | 校验失败 |
| 占位符未提供 | 报错并列出缺失变量 |
| 查询 API 失败 | 与 `query` 命令相同错误处理 |

## 8. 测试计划

### 8.1 Archery.Core.Tests

- `FastQueryService`：CRUD、命名校验、JSON  round-trip、文件不存在
- `PlaceholderResolver`：单/多占位符、缺失 param、非法占位符名、重复 param

### 8.2 ArcheryCli.Tests

- run 集成：覆盖 instance/db/sql、输出优先级、占位符替换
- 简写路由：`<name>` vs 保留子命令
- `FastQuerySkillGenerator`：空 catalog、多条目、SQL 截断、frontmatter 生成
- init 集成：`archery-fast-query` 生成目录结构正确

单元测试遵循 AAA 模式。

## 9. 文档更新

实现完成后更新：

- `README.md`：命令表增加 fast-query；init skill 列表增加 archery-fast-query
- `ARCHITECTURE.md`：命令树与目录结构
- `skills/archery-query/SKILL.md`：交叉引用 archery-fast-query

## 10. 实现顺序建议

1. Core：`FastQueryEntry` / `FastQueryStore` / `FastQueryService` / `PlaceholderResolver`
2. 抽取 `QueryExecutionService`，重构 `QueryCommand`
3. CLI：`fast-query` 子命令（ls / show / add / set / remove / run + 简写）
4. Skill 模板 + `FastQuerySkillGenerator` + `SkillInstaller` 扩展
5. 测试 + README 更新
