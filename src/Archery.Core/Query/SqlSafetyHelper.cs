namespace Archery.Core.Query;

public static class SqlSafetyHelper
{
    private static readonly string[] DangerousKeywords =
        ["DROP", "DELETE", "TRUNCATE", "UPDATE", "INSERT", "ALTER", "CREATE"];

    private static readonly string[] RedisPrefixes =
        ["GET ", "SET ", "KEYS ", "HGET", "SCAN "];

    public static string PrepareSql(string sqlContent, int limit)
    {
        var stripped = sqlContent.Trim();
        ValidateReadOnly(stripped);

        if (IsMongoDb(stripped) || IsRedis(stripped))
            return stripped;

        var upper = stripped.ToUpperInvariant();
        if (upper.StartsWith("SELECT") && !upper.Contains("LIMIT"))
            return $"{stripped.TrimEnd(';')} LIMIT {limit}";

        return stripped;
    }

    public static void ValidateReadOnly(string sqlContent)
    {
        var stripped = sqlContent.Trim();
        if (IsMongoDb(stripped) || IsRedis(stripped))
            return;

        var upper = stripped.ToUpperInvariant();
        foreach (var keyword in DangerousKeywords)
        {
            if (upper.StartsWith(keyword))
                throw new InvalidOperationException(
                    $"不允许执行 '{keyword}' 操作。DDL/DML 请使用 archery workflow submit 提交审核。");
        }
    }

    private static bool IsMongoDb(string sql) => sql.StartsWith("db.", StringComparison.Ordinal);

    private static bool IsRedis(string sql)
    {
        var upper = sql.ToUpperInvariant();
        return RedisPrefixes.Any(p => upper.StartsWith(p, StringComparison.Ordinal));
    }
}
