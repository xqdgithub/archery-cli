---
name: archery-alert
description: Queries Archery alert overview by time range. Use when the user asks for alert summary, alert statistics, or alert overview within a time period. Command archery alert with timeStart and timeEnd positional arguments.
---

# Archery 告警总览查询

## 何时使用

- 查询告警总览、按时间范围统计告警

**不要使用本 Skill：**

- 完整告警排查工作流（去重、逐条调查、企微报告）→ `alert-overview-wecom-report`
- 通用 SQL 查询 → `archery-query`

## 命令速查

```bash
# 位置参数：开始时间、结束时间（本地时间 yyyy-MM-dd HH:mm:ss）
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --full
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --file
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --display --title "告警总览"
```

## 内部固定上下文

Agent **无需**传 instance/db，命令内部使用：

- Instance: `RZ_BJ_OPS_ADMIN`
- Database: `devops_center`

## 输出模式

同 `archery-query`：`--full` / `--file` / `--display`，优先级相同。

## 约束

1. 时间格式严格为 `yyyy-MM-dd HH:mm:ss`（本地时间）
2. 查询前确认已执行 `archery config set`
3. 本 Skill 仅拉取告警总览数据，不做逐条排查

## 参考

- 完整参数表：[reference/commands.md](reference/commands.md)
- 输出格式：[reference/output-formats.md](reference/output-formats.md)
