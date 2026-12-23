# archery-config 常见错误

| 现象 | 原因 | 处理 |
|------|------|------|
| `query`/`quick-query` 认证失败 | 未执行 `config set` 或凭据过期 | 重新 `config set` |
| 配置路径无写权限 | APPDATA 目录不可写 | 检查目录权限 |
| 密码显示为 `****` | 默认安全行为 | 用户明确要求时用 `--show-password` |
