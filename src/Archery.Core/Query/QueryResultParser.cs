using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Models;

namespace Archery.Core.Query;

public static class QueryResultParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping  // 中文不编码为 \uXXXX
    };

    public static QueryResponse Parse(string json)
    {
        var result = JsonSerializer.Deserialize<QueryResponse>(json, Options);
        if (result is null) throw new InvalidOperationException("无法解析查询结果: JSON 反序列化返回 null");
        return result;
    }

    public static bool IsSuccess(QueryResponse response) => response.Status == 0;
}
