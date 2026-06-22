# archery-table-schema 命令参数

## instance table-schema

| 参数 | 说明 |
|------|------|
| `<instance>` | 实例名（positional，可省略；按 `--db` 从缓存解析，唯一匹配时自动使用） |
| `--db` | 数据库名（必填） |
| `--table` | 表名（必填） |
| `--schema` | Schema 名（PostgreSQL/Oracle 等，默认空） |

实时调用 Archery `POST /instance/describetable/`。

## JSON 响应示例

```json
{
  "status": 0,
  "msg": "ok",
  "data": {
    "column_list": ["Field", "Type", "Null", "Key", "Default", "Extra"],
    "rows": [
      ["id", "bigint(20)", "NO", "PRI", null, "auto_increment"],
      ["name", "varchar(255)", "NO", "", null, ""]
    ],
    "query_time": 0.01,
    "affected_rows": 0
  }
}
```

## MCP 工具

详见 [mcp.md](mcp.md)。

| 工具 | 参数 |
|------|------|
| `getTableSchema` | `instanceName`（可省略，按 dbName 从缓存解析）、`dbName`、`tableName`（必填）；`schemaName`（可选） |
