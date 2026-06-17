# Fast Query 常见错误

| 错误 | 处理 |
|------|------|
| 快捷查询不存在 | `archery fast-query ls` 确认名称 |
| add 重名 | 使用 `archery fast-query set <name>` |
| 缺少占位符参数 | 按报错补充 `--param key=value` |
| instance/db/sql 未填（add） | 补全必填选项 |
| 配置文件损坏 | 检查 `%APPDATA%/archery-cli/fast-queries.json` |

修改快捷查询后，运行 `archery init --force` 刷新 Agent skill。
