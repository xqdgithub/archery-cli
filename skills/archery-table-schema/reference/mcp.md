# archery-table-schema MCP 工具

## getTableSchema

查看指定表的 DESCRIBE 结构（列名、类型、索引等）。

### 参数

| 参数 | 必填 | 说明 |
|------|------|------|
| `instanceName` | 否 | 实例名称（可省略，按 dbName 从缓存解析） |
| `dbName` | 是 | 数据库名 |
| `tableName` | 是 | 表名 |
| `schemaName` | 否 | Schema 名 |

### 请求示例

```json
{
  "instanceName": "OL_SET_PMS_RO",
  "dbName": "devops_center",
  "tableName": "users"
}
```

### 响应示例

```json
{
  "success": true,
  "data": {
    "status": 0,
    "msg": "ok",
    "data": {
      "column_list": ["Field", "Type", "Null", "Key", "Default", "Extra"],
      "rows": [["id", "bigint(20)", "NO", "PRI", null, "auto_increment"]]
    }
  }
}
```

### 与 CLI 对应

| MCP | CLI |
|-----|-----|
| `getTableSchema` | `archery instance table-schema --db <库> --table <表>` |

### 相关工具

| 场景 | 工具 / Skill |
|------|-------------|
| 列出表名 | `getTables`（`archery-instance`） |
| 查数据 | `archeryQuery`（`archery-query`） |
