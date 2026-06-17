# archery-alert 命令参数

## archery alert

| 参数 | 必填 | 说明 |
|------|------|------|
| `timeStart`（位置 0） | 是 | 开始时间 `yyyy-MM-dd HH:mm:ss` |
| `timeEnd`（位置 1） | 是 | 结束时间 `yyyy-MM-dd HH:mm:ss` |
| `--full` | 否 | 输出完整 JSON |
| `--file` | 否 | 保存文件并输出路径 |
| `--display` | 否 | 推送 Display |
| `--session-id` | 否 | 更新已有 Tab |
| `--title` | 否 | Display Tab 标题 |

## 示例

```bash
archery alert "2026-06-16 08:00:00" "2026-06-16 16:00:00" --full
archery alert "2026-06-16 00:00:00" "2026-06-16 23:59:59" --display --title "今日告警"
```
