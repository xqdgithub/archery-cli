# archery-database-search 命令参数

## database search

| 参数 | 说明 |
|------|------|
| `<pattern>` | 搜索模式（positional，模糊子串匹配，忽略大小写） |
| `--pattern` / `-p` | 搜索模式（与 positional 二选一） |
| `--regex` | 使用正则表达式（忽略大小写） |
| `--db-type` | 数据库引擎过滤，默认 `mysql`；`all`=不过滤 |
| `--type` | 实例角色过滤，默认 `slave`；`all`=不过滤 |
| `--instance` | 限定单个实例 |
| `--refresh` | 缓存过期时自动 refresh（默认开启） |
| `--table` | 表格输出 |

过滤依据 catalog 中存储的 `DbType` / `InstanceType` 字段，不从实例名推断。

## JSON 响应示例

```json
{
  "pattern": "devops",
  "regex": false,
  "dbType": "mysql",
  "type": "slave",
  "count": 1,
  "results": [
    {
      "database": "devops_backup",
      "instanceName": "OL_SET_PMS_RO",
      "dbType": "mysql",
      "instanceType": "slave"
    }
  ]
}
```

## MCP 工具

详见 [mcp.md](mcp.md)。

| 工具 | 参数 |
|------|------|
| `searchDatabases` | `pattern`（必填）、`regex`、`dbType`（默认 mysql）、`type`（默认 slave）、`instanceName` |
| `refreshInstanceCatalog` | 无（刷新缓存，搜索前置步骤） |
