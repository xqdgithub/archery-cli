# archery-table-schema 输出格式

## 默认输出

stdout 输出完整 `QueryResponse` JSON，中文不转义。

## 字段说明

| 字段 | 说明 |
|------|------|
| `status` | 0 = 成功 |
| `msg` | Archery 消息 |
| `data.column_list` | DESCRIBE 结果列名 |
| `data.rows` | DESCRIBE 结果行（每行对应一列的元数据） |
| `data.query_time` | 查询耗时（秒） |

MySQL 典型 `column_list`：`Field`, `Type`, `Null`, `Key`, `Default`, `Extra`。

## MCP 输出

MCP `getTableSchema` 返回 `{ success, data: QueryResponse }`，结构与 CLI 一致。
