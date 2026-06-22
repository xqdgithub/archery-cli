# archery-sql-audit MCP 工具

## sqlCheck

SQL 语法检查。

| 参数 | 必填 | 说明 |
|------|------|------|
| `sqlContent` | 是 | SQL 内容 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |

- **CLI 对应：** `archery sql check`

## sqlReview

提交 SQL 审核。

| 参数 | 必填 | 说明 |
|------|------|------|
| `sqlContent` | 是 | SQL 内容 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |
| `workflowName` | 否 | 工单名称 |

- **CLI 对应：** `archery sql review`

## getQueryHistory

查询历史记录。

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `instanceName` | 否 | - | 实例过滤 |
| `dbName` | 否 | - | 库过滤 |
| `limit` | 否 | `50` | 条数上限 |

- **CLI 对应：** `archery history ls`
