# archery-query 命令参数

## archery query

| 参数 | 必填 | 默认 | 说明 |
|------|------|------|------|
| `--instance` | 是 | - | 实例名称 |
| `--db` | 是 | - | 数据库名 |
| `--sql` | 是 | - | SQL 内容 |
| `--schema` | 否 | `""` | Schema 名 |
| `--table` | 否 | `""` | 表名 |
| `--limit` | 否 | `100` | 返回行数上限 |
| `--full` | 否 | - | 输出完整 JSON |
| `--file` | 否 | - | 保存文件并输出路径 |
| `--display` | 否 | - | 推送 Display |
| `--session-id` | 否 | - | 更新已有 Display Tab |
| `--title` | 否 | 自动生成 | Display Tab 标题 |
| `--custom-info` | 否 | - | 额外信息 `key=value`，可多次 |

## 示例

```bash
archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT 1" --full

archery query --instance OL_SET_PMS_RO --db pms_base --sql "SELECT * FROM hotel LIMIT 10" --file

archery query --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT * FROM t" --display --title "查询结果" --custom-info env=prod
```
