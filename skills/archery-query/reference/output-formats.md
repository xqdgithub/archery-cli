# archery-query 输出格式

## --full

stdout 输出完整 `QueryResponse` JSON，中文不转义。

## --file

stdout 单行绝对路径，例如：

```
C:\Users\xxx\AppData\Roaming\archery-cli\results\20260616_120000_abc.json
```

## --display

stdout 三行（Display 不可达时可能只有 FilePath + 警告）：

```
FilePath: C:\Users\xxx\AppData\Roaming\archery-cli\results\20260616_120000_abc.json
SessionId: a1b2c3d4-...
URL: http://localhost:5100/?session=a1b2c3d4-...
```

解析时按行前缀提取值。浏览器可能自动打开 URL。
