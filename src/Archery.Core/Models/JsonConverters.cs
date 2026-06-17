using System.Text.Json;
using System.Text.Json.Serialization;

namespace Archery.Core.Models;

/// <summary>
/// 宽容的 double 转换器：空字符串、null、非数字值均返回 0，不会抛异常。
/// Archery API 的 mask_time / query_time 可能返回空字符串或非数字。
/// </summary>
public class TolerantDoubleConverter : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetDouble(),
            JsonTokenType.String => ParseString(reader.GetString()),
            JsonTokenType.Null => 0,
            JsonTokenType.True => 1,
            JsonTokenType.False => 0,
            _ => 0
        };
    }

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }

    private static double ParseString(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        return double.TryParse(s, out var result) ? result : 0;
    }
}

/// <summary>
/// 宽容的 int 转换器：同理，防止 Archery API 返回非数字的整型字段。
/// </summary>
public class TolerantIntConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetInt32(),
            JsonTokenType.String => ParseString(reader.GetString()),
            JsonTokenType.Null => 0,
            JsonTokenType.True => 1,
            JsonTokenType.False => 0,
            _ => 0
        };
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }

    private static int ParseString(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        return int.TryParse(s, out var result) ? result : 0;
    }
}
