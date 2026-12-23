# Display serve 模式

## Embed 模式（推荐）

```bash
archery serve --embed
```

- CLI 与 Display 同进程，无需额外 exe
- 适合单文件 `archery` 分发
- 进程阻塞直到 Ctrl+C

## 独立进程模式

```bash
archery serve
```

- 启动同目录下的 `archery-display.exe`
- 搜索顺序：archery 同目录 → publish 子目录 → 开发构建输出
- 找不到 exe 时报错并提示发布步骤

## Display URL 配置

默认 `http://localhost:5100`，可通过：

```bash
archery config set --display-url http://localhost:5100
```

## query/quick-query 的 --display 与 serve 关系

- `--display` 会先检测 Display 是否可达（`/health`）
- 不可达时自动尝试启动独立进程 `archery-display.exe`
- 若仍失败，降级为仅输出 FilePath + 警告
