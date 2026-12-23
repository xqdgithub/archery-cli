---
name: archery-display
description: Manages Archery Display visualization service. Use when starting the Display web UI, pushing query results to interactive tables, or updating existing Display tabs. Commands archery serve and archery display.
---

# Archery Display 可视化

## 何时使用

- 启动 Display 可视化 Web 服务
- 将已有查询结果文件推送到 Display
- 更新已有 Display Tab

**不要使用本 Skill：**

- 查库并展示（用 `archery query --display` 或 `archery quick-query alert-overview --display`）
- 修改 Display URL（用 `archery config set --display-url`）

## 命令速查

```bash
# 启动 Display（推荐 embed，CLI+Display 同进程）
archery serve --embed

# 独立进程（需 archery-display.exe 在 archery 同目录）
archery serve
archery serve --port 5100

# 推送已有结果到 Display
archery display <文件路径> --title "标题"
archery display <文件路径> --session-id <id> --title "更新"
archery display <文件路径> --custom-info env=prod --custom-info owner=team-a
```

## serve 模式

| 模式 | 命令 | 说明 |
|------|------|------|
| Embed（推荐） | `archery serve --embed` | 同进程，单 exe，共享认证 |
| 独立进程 | `archery serve` | 需 `archery-display.exe` 同级目录 |

## 自动启动

`query --display` / `quick-query --display` / `display` 执行前自动检测 Display；不可达时尝试启动独立进程。

## 参考

- 完整参数表：[reference/commands.md](reference/commands.md)
- serve 模式详解：[reference/serve-modes.md](reference/serve-modes.md)
