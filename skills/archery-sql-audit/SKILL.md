---
name: archery-sql-audit
description: SQL syntax check, review submission, and query history. Commands sql check/review and history ls.
---

# Archery SQL 审核与历史

## 命令速查

```bash
archery sql check --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "SELECT 1"
archery sql review --instance RZ_BJ_OPS_ADMIN --db devops_center --sql "ALTER TABLE ..." --name "变更说明"
archery history ls --instance RZ_BJ_OPS_ADMIN --limit 20
```

## 约束

1. 只读查询用 `archery query`，不要用 sql review
2. DDL/DML 工单用 `archery-workflow` skill

## 参考

- MCP 工具：[reference/mcp.md](reference/mcp.md)
