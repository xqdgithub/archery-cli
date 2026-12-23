---
name: archery-config
description: Configures Archery CLI credentials and connection settings. Use when setting up archery for the first time, changing host/username/password, instance catalog filters (include/exclude), viewing config, or clearing credentials. Commands archery config set, archery config get, archery config clear.
---

# Archery 配置管理

## 何时使用

- 首次使用 `archery` 前配置凭据
- 修改 host、用户名、密码、Display URL、默认实例/库
- 查看或清除配置

**不要使用本 Skill：**

- 执行 SQL 查询 → `archery-query`
- 查询告警总览 → 内置快捷查询 `alert-overview`（`archery quick-query alert-overview`）
- 启动 Display 服务 → `archery-display`

## 前置条件

执行 `query` / `quick-query` 前必须先完成 `config set`。

## 命令速查

```bash
# 首次配置（host/username/password 至少提供需更新的项）
archery config set --host <your-archery-host> --username <user> --password <pass>

# 可选：Display URL、默认实例/库、实例缓存过滤
archery config set --display-url http://localhost:5100 --default-instance <实例> --default-db <库>
archery config set --instance-include "INST_A,INST_B"
archery config set --instance-exclude "test-mysql"
archery config set --catalog-ttl-days 7

# 查看配置（密码默认隐藏）
archery config get
archery config get --show-password

# 清除配置
archery config clear
archery config clear --keep-host
```

## 约束

1. 禁止在对话或输出中暴露密码明文，除非用户明确要求 `--show-password`
2. 配置存储：`%APPDATA%/archery-cli/config.enc.json`（Windows）
3. 默认值：Host=`localhost`，DisplayServiceUrl=`http://localhost:5100`，DefaultOutputMode=`Full`

## 参考

- 完整参数表：[reference/commands.md](reference/commands.md)
- 常见错误：[reference/errors.md](reference/errors.md)
