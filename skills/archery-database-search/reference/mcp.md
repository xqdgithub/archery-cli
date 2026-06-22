# archery-database-search MCP 工具

## searchDatabases

在本地 instance catalog 中模糊或正则搜索数据库，返回匹配的库名及所在实例信息。

**前置条件：** 先调用 `refreshInstanceCatalog` 或 CLI `archery instance refresh`。

### 参数

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `pattern` | 是 | - | 搜索模式（模糊子串匹配，忽略大小写） |
| `regex` | 否 | `false` | 设为 `true` 时按正则匹配 |
| `dbType` | 否 | `mysql` | 数据库引擎过滤；`all` = 不过滤 |
| `type` | 否 | `slave` | 实例角色过滤；`all` = 不过滤 |
| `instanceName` | 否 | - | 限定单个实例范围 |

### `dbType`（数据库引擎）

| 值 | 说明 |
|------|------|
| `mysql` | **默认** |
| `tidb` 等 | 其他 Archery 引擎类型 |
| `all` | 不过滤引擎 |

### `type`（实例角色）

| 值 | 说明 |
|------|------|
| `slave` | **默认** |
| `master` / `RW` | 主库 |
| `RO` | 同 `slave` |
| `all` | 不过滤角色 |

过滤直接匹配 catalog 中存储的 `DbType` / `InstanceType` 字段（与 `group instances` API 的 `db_type` / `type` 一致），不从实例名推断。

### 请求示例

```json
{
  "pattern": "devops",
  "dbType": "mysql",
  "type": "slave"
}
```

搜索全部角色：

```json
{
  "pattern": "devops",
  "type": "all"
}
```

正则搜索：

```json
{
  "pattern": "^report_.*",
  "regex": true,
  "dbType": "mysql",
  "type": "all"
}
```

### 响应示例

```json
{
  "success": true,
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

### 与 CLI 对应

| MCP | CLI |
|-----|-----|
| `searchDatabases` | `archery database search <pattern> [--db-type mysql] [--type slave]` |
| `refreshInstanceCatalog` | `archery instance refresh` |

### 常见场景

| 场景 | 参数 |
|------|------|
| 默认从库搜索 | `{ "pattern": "pms" }` |
| 含主库 | `{ "pattern": "pms", "type": "all" }` |
| 仅主库 | `{ "pattern": "pms", "type": "master" }` |
| 非 MySQL 引擎 | `{ "pattern": "pms", "dbType": "tidb", "type": "all" }` |
