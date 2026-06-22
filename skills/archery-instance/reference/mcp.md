# archery-instance MCP 工具

## 缓存相关

### refreshInstanceCatalog

全量刷新实例/库映射缓存。搜索或查询前应先调用。

- **参数：** 无
- **CLI 对应：** `archery instance refresh`

### getInstances

列出缓存中的实例。

| 参数 | 必填 | 说明 |
|------|------|------|
| `dbType` | 否 | 按引擎过滤（mysql/tidb 等），省略=全部 |

- **CLI 对应：** `archery instance ls [--db-type mysql]`

### getDatabases

列出指定实例下的库。

| 参数 | 必填 | 说明 |
|------|------|------|
| `instanceName` | 否 | 实例名称（可省略，按 dbName 从缓存解析） |

- **CLI 对应：** `archery instance databases <实例>`

### getTables

列出指定实例、数据库下的表名（实时 API）。

| 参数 | 必填 | 说明 |
|------|------|------|
| `instanceName` | 否 | 实例名称（可省略，按 dbName 从缓存解析） |
| `dbName` | 是 | 数据库名 |
| `schemaName` | 否 | Schema 名 |
| `resourceType` | 否 | 资源类型，默认 `table` |

- **CLI 对应：** `archery instance tables --db <库>` 或 `archery instance tables <实例> --db <库>`

表结构见 `getTableSchema`（`archery-table-schema` skill）：[archery-table-schema/reference/mcp.md](../../archery-table-schema/reference/mcp.md)

### findInstancesByDb

按完整库名精确反查实例。

| 参数 | 必填 | 说明 |
|------|------|------|
| `dbName` | 是 | 完整库名 |

- **CLI 对应：** `archery instance find --db <库>`

## 资源组（实时 API）

### getResourceGroups

- **参数：** 无
- **CLI 对应：** `archery group ls`

### getGroupInstances

| 参数 | 必填 | 说明 |
|------|------|------|
| `groupName` | 是 | 资源组名称 |

响应示例：

```json
{
  "success": true,
  "groupName": "PMS开发组",
  "count": 2,
  "instances": [
    {
      "Id": 70,
      "InstanceName": "RZ_PMS_BSN_C1_RO",
      "DbType": "mysql",
      "Type": "slave"
    }
  ]
}
```

- **CLI 对应：** `archery group instances <资源组>`

## 数据库搜索

模糊/正则搜索见 `searchDatabases`（`archery-database-search` skill），完整文档：[archery-database-search/reference/mcp.md](../../archery-database-search/reference/mcp.md)。
