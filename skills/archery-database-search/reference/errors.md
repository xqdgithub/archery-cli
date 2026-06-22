# archery-database-search 常见错误

## 无结果（默认 mysql + slave 过滤）

**现象：** `database search xxx` 返回 `count: 0`，但 `--type all` 有结果。

**原因：** 默认只搜 mysql 从库实例，目标库可能在 master 或 `InstanceType` 未填充的实例上。

**处理：** 加 `--type all` 或 `--type master`。

## 缓存为空

**现象：** 任何搜索均无结果。

**处理：** `archery instance refresh`（见 `archery-instance` skill）。

## 无效正则

**现象：** `--regex` 报错「无效的正则表达式」。

**处理：** 检查 pattern；PowerShell 中用单引号包裹正则。

## 与 instance find 的选择

| 场景 | 命令 |
|------|------|
| 完整库名 | `instance find --db <name>` |
| 库名片段 / 批量探索 | `database search <pattern>` |
| 复杂模式 | `database search --pattern "..." --regex` |
