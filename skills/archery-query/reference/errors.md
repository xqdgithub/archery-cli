# archery-query 常见错误

| 现象 | 原因 | 处理 |
|------|------|------|
| 认证失败 | 未配置凭据 | `archery config set` |
| SQL 语法错误 | SQL 无效 | 检查 SQL，注意引号转义 |
| 表/列不存在 | 对象名错误或库不对 | 核对 instance/db/表名 |
| Display 不可达 | 服务未启动且找不到 archery-display.exe | `archery serve --embed` 或放置 archery-display.exe |
| 结果为空 | 条件过严或数据确实为空 | 说明使用的过滤条件 |
| 未找到实例 / 多实例歧义 | 缓存无库或库对应多个实例 | `archery instance refresh`；`archery database search <片段> --type all`（见 `archery-database-search`）；或显式 `--instance` |
