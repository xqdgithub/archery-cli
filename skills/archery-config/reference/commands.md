# archery-config 命令参数

## config set

| 参数 | 必填 | 说明 |
|------|------|------|
| `--host` | 否 | Archery 服务地址 |
| `--username` | 否 | 登录用户名 |
| `--password` | 否 | 登录密码（加密存储） |
| `--display-url` | 否 | Display 服务地址，默认 `http://localhost:5100` |
| `--default-instance` | 否 | 默认实例名 |
| `--default-db` | 否 | 默认数据库名 |
| `--instance-include` | 否 | 实例白名单（逗号分隔），refresh 时仅拉取这些实例 |
| `--instance-exclude` | 否 | 实例黑名单（白名单为空时生效） |
| `--catalog-ttl-days` | 否 | 实例/库缓存 TTL 天数，默认 `7` |

仅更新传入的参数，未传入的保持原值。

白名单优先于黑名单：白名单非空时忽略黑名单。

## config get

| 参数 | 说明 |
|------|------|
| `--show-password` | 显示密码明文（默认 `****`） |

输出字段：Host、Username、Password、DisplayServiceUrl、DefaultInstance、DefaultDb、DefaultOutputMode、InstanceInclude、InstanceExclude、CatalogCacheTtlDays。

## config clear

| 参数 | 说明 |
|------|------|
| `--keep-host` | 清除凭据但保留 Host |
