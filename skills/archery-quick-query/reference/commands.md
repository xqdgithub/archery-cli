# Quick Query 命令参考

## 管理

| 命令 | 说明 |
|------|------|
| `archery quick-query ls [--json]` | 列出快捷查询 |
| `archery quick-query show <name> [--json]` | 查看详情 |
| `archery quick-query add <name> [options]` | 新增（重名报错） |
| `archery quick-query set <name> [options]` | 更新（不存在报错） |
| `archery quick-query remove <name>` | 删除 |

### add / set 选项

| 选项 | add 必填 | 说明 |
|------|----------|------|
| `--desc` | 否 | 描述 |
| `--instance` | add 是 | 实例名 |
| `--db` | add 是 | 数据库名 |
| `--sql` | add 是 | SQL（可含 `{{var}}`） |
| `--schema` | 否 | Schema |
| `--table` | 否 | 表名 |
| `--limit` | 否 | 默认 100 |
| `--output` | 否 | full / file / display |
| `--title` | 否 | Display 默认标题 |

## 执行

| 命令 | 说明 |
|------|------|
| `archery quick-query run <name> [options]` | 执行 |
| `archery quick-query <name> [options]` | 简写 |

### run 选项

| 选项 | 说明 |
|------|------|
| `--instance` / `--db` / `--sql` / `--schema` / `--table` / `--limit` | 运行时覆盖 |
| `--param key=value` | 占位符参数，可多次 |
| `--full` / `--file` / `--display` | 输出模式 |
| `--title` / `--session-id` / `--custom-info` | Display 相关 |

输出优先级：`--full|--file|--display` > 条目默认 > 全局 config 默认。
