---
name: archery-workflow
description: Submit and manage Archery SQL workflows (DDL/DML) via form-first submission. Commands workflow ls/show/check/submit.
---

# Archery SQL 工单

## 何时使用

- DDL/DML 需要走审核流程
- 查看/提交 SQL 工单

## 命令速查

```bash
archery group ls
archery group instances TiDB
archery workflow check --group TiDB --instance cepf-tidb --db cepf_order --sql "ALTER TABLE ..."
archery workflow submit --name "Add column" --group TiDB --instance cepf-tidb --db cepf_order --sql "ALTER TABLE ..."
archery workflow ls --status pending
archery workflow show 12345
```

## 约束

1. 提交顺序 form `/submitsql/` 优先，REST fallback
2. submit 前会自动执行 workflow check

## 参考

- MCP 工具：[reference/mcp.md](reference/mcp.md)
