# 常见错误

| 现象 | 处理 |
|------|------|
| 快捷查询不存在 | `archery quick-query ls` 确认名称 |
| add 重名 | 使用 `archery quick-query set <name>` |
| 缺少占位符 | 按提示补全 `--param key=value` |
| init 后 catalog 未更新 | `archery init --force` |
| 配置文件损坏 | 检查 `%USERPROFILE%\.config\archery-cli\quick-queries.json`（Linux/macOS: `~/.config/archery-cli/`） |
