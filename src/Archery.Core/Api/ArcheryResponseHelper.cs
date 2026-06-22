using System.Text.Json;

namespace Archery.Core.Api;

public static class ArcheryResponseHelper
{
    public static void EnsureSuccess(JsonElement element, string action)
    {
        if (!element.TryGetProperty("status", out var status))
            return;

        var code = status.ValueKind switch
        {
            JsonValueKind.Number when status.TryGetInt32(out var n) => n,
            JsonValueKind.String when int.TryParse(status.GetString(), out var parsed) => parsed,
            _ => 0
        };

        if (code != 0)
        {
            var msg = element.TryGetProperty("msg", out var msgEl) && msgEl.ValueKind == JsonValueKind.String
                ? msgEl.GetString()
                : null;
            throw new InvalidOperationException(
                string.IsNullOrEmpty(msg) ? $"{action}失败 (status={code})" : $"{action}失败: {msg}");
        }
    }

    public static List<string> ExtractDataStringList(JsonElement element)
    {
        if (element.TryGetProperty("data", out var data))
            return ArcheryApiClient.ExtractStringList(data);

        return ArcheryApiClient.ExtractStringList(element);
    }
}
