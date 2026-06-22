# archery-instance 常见错误

## 缓存为空或过期

**现象：** `instance ls` 无数据。

**处理：** 运行 `archery instance refresh`。检查 `config get` 凭据与 `--instance-include` 白名单。

## 未找到库（instance find）

**现象：** `instance find --db xxx` 返回空。

**处理：**

1. `archery instance refresh --force`
2. 库名不完整时用 `archery-database-search`：`database search xxx --type all`

## 库名对应多个实例

**现象：** `query` / `instance tables` / `instance table-schema` 报错「对应多个实例」。

**处理：** 显式指定实例（如 `query --instance` 或 `instance tables <实例>`），或用 `archery-database-search` 查看全部匹配。
