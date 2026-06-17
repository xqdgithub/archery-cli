# archery-display 命令参数

## archery serve

| 参数 | 默认 | 说明 |
|------|------|------|
| `--port` | `5100` | 服务端口 |
| `--embed` | - | 同进程内嵌模式 |

## archery display

| 参数 | 必填 | 说明 |
|------|------|------|
| `source`（位置 0） | 是 | 结果文件路径或 JSON 字符串 |
| `--session-id` | 否 | 更新已有 Tab |
| `--title` | 否 | Tab 标题 |
| `--custom-info` | 否 | `key=value`，可多次 |

## 成功输出（display）

```
SessionId: <uuid>
URL: http://localhost:5100/?session=<uuid>
```

## 示例

```bash
archery serve --embed --port 5100

archery display "C:\Users\xxx\AppData\Roaming\archery-cli\results\result.json" --title "查询结果"
```
