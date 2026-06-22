# archery-table-schema 常见错误

## 表不存在

**现象：** `获取表结构失败` 或 Archery 返回非零 status。

**处理：**

1. 确认表名大小写：`archery instance tables --db <库> --table` 列出可用表
2. 确认 `--db` 正确；省略实例时确保库名在缓存中唯一匹配，否则显式指定 `<实例>`

## 权限不足

**现象：** status 非 0，msg 含 permission / denied。

**处理：** 确认当前账号对该实例/库有读权限；换有权限的从库实例。

## 多 Schema 引擎

**现象：** PostgreSQL/Oracle 表找不到。

**处理：** 添加 `--schema <schema名>`。
