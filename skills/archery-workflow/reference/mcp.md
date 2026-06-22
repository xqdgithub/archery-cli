# archery-workflow MCP 工具

## getResourceGroups

列出资源组名称（实时 API）。

- **参数：** 无
- **CLI 对应：** `archery group ls`

## getGroupInstances

列出资源组下的实例，含 `DbType`（引擎）和 `Type`（`master`/`slave`）。

| 参数 | 必填 | 说明 |
|------|------|------|
| `groupName` | 是 | 资源组名称 |

- **CLI 对应：** `archery group instances <资源组>`

## checkSql

工单提交前的 SQL 检查。

| 参数 | 必填 | 说明 |
|------|------|------|
| `groupName` | 是 | 资源组 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |
| `sqlContent` | 是 | SQL 内容 |

- **CLI 对应：** `archery workflow check`

## submitWorkflow

提交 SQL 工单。

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `workflowName` | 是 | - | 工单名称 |
| `groupName` | 是 | - | 资源组 |
| `instanceName` | 是 | - | 实例 |
| `dbName` | 是 | - | 数据库 |
| `sqlContent` | 是 | - | SQL 内容 |
| `isBackup` | 否 | `true` | 是否备份 |
| `demandUrl` | 否 | - | 需求链接 |

- **CLI 对应：** `archery workflow submit`

## getWorkflowList

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `status` | 否 | - | 状态过滤 |
| `startDate` | 否 | - | 开始日期 |
| `endDate` | 否 | - | 结束日期 |
| `limit` | 否 | `50` | 条数上限 |

- **CLI 对应：** `archery workflow ls`

## getWorkflowDetail

| 参数 | 必填 | 说明 |
|------|------|------|
| `workflowId` | 是 | 工单 ID |

- **CLI 对应：** `archery workflow show <id>`
