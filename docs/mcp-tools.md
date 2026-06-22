# Archery CLI MCP 工具参考

启动：`archery mcp`（stdio JSON-RPC transport）

凭据通过 `archery config set` 持久化，MCP 配置无需传递用户名/密码。

## 配置示例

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

## 工具总览

| 工具 | 说明 | 对应 Skill |
|------|------|------------|
| `archeryQuery` | 执行 SQL 查询 | `archery-query` |
| `queryAlertByTimeRange` | 查询告警总览 | `archery-alert` |
| `archeryDisplay` | 推送结果到 Display | `archery-display` |
| `getInstances` | 列出缓存实例 | `archery-instance` |
| `getDatabases` | 列出实例下的库 | `archery-instance` |
| `getTables` | 列出库下的表 | `archery-instance` |
| `getTableSchema` | 查看表结构 | `archery-table-schema` |
| `findInstancesByDb` | 按库名反查实例 | `archery-instance` |
| `refreshInstanceCatalog` | 刷新实例/库缓存 | `archery-instance` |
| `getResourceGroups` | 列出资源组 | `archery-workflow` |
| `getGroupInstances` | 列出资源组实例 | `archery-workflow` |
| `searchDatabases` | 搜索数据库（模糊/正则） | `archery-database-search` |
| `getQueryHistory` | 查询历史 | `archery-sql-audit` |
| `sqlCheck` | SQL 语法检查 | `archery-sql-audit` |
| `sqlReview` | 提交 SQL 审核 | `archery-sql-audit` |
| `checkSql` | 工单 SQL 检查 | `archery-workflow` |
| `submitWorkflow` | 提交 SQL 工单 | `archery-workflow` |
| `getWorkflowList` | 列出工单 | `archery-workflow` |
| `getWorkflowDetail` | 工单详情 | `archery-workflow` |

---

## 查询

### archeryQuery

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `dbName` | 是 | - | 数据库名 |
| `sqlContent` | 是 | - | SQL 内容 |
| `instanceName` | 否 | - | 实例名（可省略，按 dbName 从缓存解析） |
| `schemaName` | 否 | `""` | Schema |
| `tableName` | 否 | `""` | 表名 |
| `limitNumber` | 否 | `100` | 行数上限 |

### queryAlertByTimeRange

| 参数 | 必填 | 说明 |
|------|------|------|
| `timeStart` | 是 | 开始时间 |
| `timeEnd` | 是 | 结束时间 |

---

## 实例与库缓存

### getInstances

| 参数 | 必填 | 说明 |
|------|------|------|
| `dbType` | 否 | 按引擎过滤（mysql/tidb 等），省略=全部 |

### getDatabases

| 参数 | 必填 | 说明 |
|------|------|------|
| `instanceName` | 是 | 实例名称 |

### getTables

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `instanceName` | 否 | - | 实例名称（可省略，按 dbName 从缓存解析） |
| `dbName` | 是 | - | 数据库名 |
| `schemaName` | 否 | - | Schema 名 |
| `resourceType` | 否 | `table` | 资源类型 |

### getTableSchema

| 参数 | 必填 | 说明 |
|------|------|------|
| `instanceName` | 否 | 实例名称（可省略，按 dbName 从缓存解析） |
| `dbName` | 是 | 数据库名 |
| `tableName` | 是 | 表名 |
| `schemaName` | 否 | Schema 名 |

### findInstancesByDb

| 参数 | 必填 | 说明 |
|------|------|------|
| `dbName` | 是 | 完整库名（精确匹配） |

### refreshInstanceCatalog

无参数。全量刷新实例/库映射缓存。

### getResourceGroups

无参数。列出资源组名称。

### getGroupInstances

| 参数 | 必填 | 说明 |
|------|------|------|
| `groupName` | 是 | 资源组名称 |

响应中每个实例含 `DbType`（引擎）和 `Type`（`master`/`slave`）。

---

## searchDatabases

在本地 catalog 中模糊或正则搜索数据库。详见 [`skills/archery-database-search/reference/mcp.md`](../skills/archery-database-search/reference/mcp.md)。

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `pattern` | 是 | - | 搜索模式 |
| `regex` | 否 | `false` | 正则匹配 |
| `dbType` | 否 | `mysql` | 数据库引擎；`all` = 不过滤 |
| `type` | 否 | `slave` | 实例角色；`all` = 不过滤 |
| `instanceName` | 否 | - | 限定单个实例 |

过滤依据 catalog 存储的 `DbType` / `InstanceType` 字段，不从实例名推断。

```json
{
  "pattern": "devops",
  "dbType": "mysql",
  "type": "slave"
}
```

---

## SQL 审核与历史

### getQueryHistory

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `instanceName` | 否 | - | 实例过滤 |
| `dbName` | 否 | - | 库过滤 |
| `limit` | 否 | `50` | 条数上限 |

### sqlCheck

| 参数 | 必填 | 说明 |
|------|------|------|
| `sqlContent` | 是 | SQL 内容 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |

### sqlReview

| 参数 | 必填 | 说明 |
|------|------|------|
| `sqlContent` | 是 | SQL 内容 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |
| `workflowName` | 否 | 工单名称 |

---

## 工单

### checkSql

| 参数 | 必填 | 说明 |
|------|------|------|
| `groupName` | 是 | 资源组 |
| `instanceName` | 是 | 实例 |
| `dbName` | 是 | 数据库 |
| `sqlContent` | 是 | SQL 内容 |

### submitWorkflow

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `workflowName` | 是 | - | 工单名称 |
| `groupName` | 是 | - | 资源组 |
| `instanceName` | 是 | - | 实例 |
| `dbName` | 是 | - | 数据库 |
| `sqlContent` | 是 | - | SQL 内容 |
| `isBackup` | 否 | `true` | 是否备份 |
| `demandUrl` | 否 | - | 需求链接 |

### getWorkflowList

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `status` | 否 | - | 状态过滤 |
| `startDate` | 否 | - | 开始日期 |
| `endDate` | 否 | - | 结束日期 |
| `limit` | 否 | `50` | 条数上限 |

### getWorkflowDetail

| 参数 | 必填 | 说明 |
|------|------|------|
| `workflowId` | 是 | 工单 ID |

---

## Display

### archeryDisplay

| 参数 | 必填 | 说明 |
|------|------|------|
| `filePath` | 是 | 结果文件路径 |
| `sessionId` | 否 | 更新已有 Tab |
| `title` | 否 | Tab 标题 |
