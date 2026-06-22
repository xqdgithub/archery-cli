# archery-instance 命令参数

## instance refresh

| 参数 | 说明 |
|------|------|
| `--force` | 忽略 TTL，强制全量重建 |

全量拉取每个实例的库列表，应用 `config` 中的实例黑白名单。缓存路径：`%APPDATA%/archery-cli/cache/instance-catalog.json`。

每个实例条目包含 `DbType`（引擎）和 `InstanceType`（`master`/`slave`，来自 API `db_type`/`type` 字段）。

## instance ls

| 参数 | 说明 |
|------|------|
| `--db-type` | 按引擎过滤（mysql/tidb 等） |
| `--refresh` | 过期时自动 refresh（默认开启） |
| `--table` | 表格输出 |

## instance databases

| 参数 | 说明 |
|------|------|
| `<instance>` | 实例名（positional） |
| `--refresh` | 过期时自动 refresh |
| `--table` | 表格输出 |

## instance find

| 参数 | 说明 |
|------|------|
| `--db` | 完整库名（精确匹配） |
| `--refresh` | 过期时自动 refresh |
| `--table` | 表格输出 |

模糊/正则搜索见 `archery-database-search` skill。

## instance tables

| 参数 | 说明 |
|------|------|
| `<instance>` | 实例名（positional，可省略；按 `--db` 从缓存解析，唯一匹配时自动使用） |
| `--db` | 数据库名（必填） |
| `--schema` | Schema 名（PostgreSQL/Oracle 等） |
| `--resource-type` | 资源类型，默认 `table` |
| `--table` | 表格输出（逐行表名） |

实时调用 Archery `GET /instance/instance_resource/`，不读 catalog 缓存。

## group ls / group instances

| 命令 | 说明 |
|------|------|
| `group ls` | 列出资源组（实时 API） |
| `group instances <group>` | 列出资源组下实例（实时 API，含 `DbType`/`Type`） |

## MCP 工具

| 工具 | 对应 CLI | 主要参数 |
|------|----------|----------|
| `getInstances` | `instance ls` | `dbType`（引擎过滤，可选） |
| `getDatabases` | `instance databases` | `instanceName`（必填） |
| `getTables` | `instance tables` | `dbName`（必填）；`instanceName`（可省略，按 dbName 从缓存解析）；`schemaName`、`resourceType`（可选） |
| `findInstancesByDb` | `instance find` | `dbName`（必填） |
| `refreshInstanceCatalog` | `instance refresh` | 无 |
| `getResourceGroups` | `group ls` | 无 |
| `getGroupInstances` | `group instances` | `groupName`（必填） |

搜索数据库见 MCP `searchDatabases`（`archery-database-search` skill）：

| 参数 | 默认 | 说明 |
|------|------|------|
| `pattern` | - | 搜索模式（必填） |
| `regex` | `false` | 正则匹配 |
| `dbType` | `mysql` | 引擎过滤；`all`=不过滤 |
| `type` | `slave` | 角色过滤；`all`=不过滤 |
| `instanceName` | - | 限定实例 |

完整 MCP 文档见 `archery-database-search/reference/mcp.md`。
