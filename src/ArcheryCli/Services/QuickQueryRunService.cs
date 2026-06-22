using Archery.Core.Config;
using Archery.Core.QuickQuery;
using Archery.Core.Models;
using CliFx.Infrastructure;

namespace ArcheryCli.Services;

public sealed class QuickQueryRunOptions
{
    public required string Name { get; init; }
    public string? Instance { get; init; }
    public string? Db { get; init; }
    public string? Sql { get; init; }
    public string? Schema { get; init; }
    public string? Table { get; init; }
    public int? Limit { get; init; }
    public IReadOnlyList<string>? Params { get; init; }
    public bool Full { get; init; }
    public bool File { get; init; }
    public bool Display { get; init; }
    public string? Title { get; init; }
    public string? SessionId { get; init; }
    public IReadOnlyList<string>? CustomInfo { get; init; }
}

public class QuickQueryRunService
{
    public required QuickQueryService QuickQueryService { get; set; }
    public required QueryExecutionService QueryExecutionService { get; set; }

    public async Task ExecuteAsync(QuickQueryRunOptions options, IConsole console)
    {
        var store = QuickQueryService.Load();
        var entry = QuickQueryService.Get(store, options.Name);

        var sql = options.Sql ?? entry.SqlContent;
        var parameters = ParseParams(options.Params);
        var allPlaceholders = PlaceholderResolver.ExtractPlaceholders(sql);
        var missing = allPlaceholders.Where(name => !parameters.ContainsKey(name)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(BuildMissingPlaceholderMessage(options.Name, sql, allPlaceholders, missing, parameters));

        sql = PlaceholderResolver.Replace(sql, parameters);

        var queryParams = new QueryParams
        {
            InstanceName = options.Instance ?? entry.InstanceName,
            DbName = options.Db ?? entry.DbName,
            SchemaName = options.Schema ?? entry.SchemaName,
            TableName = options.Table ?? entry.TableName,
            SqlContent = sql,
            LimitNumber = options.Limit ?? entry.LimitNumber
        };

        var title = options.Title ?? entry.DefaultDisplayTitle ?? $"快捷查询-{entry.Name}";

        await QueryExecutionService.ExecuteAsync(new QueryExecutionRequest
        {
            QueryParams = queryParams,
            Full = options.Full,
            File = options.File,
            Display = options.Display,
            EntryDefaultOutputMode = entry.DefaultOutputMode,
            SessionId = options.SessionId,
            Title = title,
            CustomInfo = options.CustomInfo,
            Source = "quick-query"
        }, console);
    }

    private static Dictionary<string, string> ParseParams(IReadOnlyList<string>? paramItems)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (paramItems is null)
            return result;

        foreach (var item in paramItems)
        {
            var parts = item.Split('=', 2);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]))
                throw new ArgumentException($"无效的 --param 格式: {item}。应为 key=value");

            result[parts[0].Trim()] = parts[1];
        }

        return result;
    }

    private static string BuildMissingPlaceholderMessage(
        string queryName,
        string sql,
        IReadOnlyList<string> allPlaceholders,
        IReadOnlyList<string> missing,
        IReadOnlyDictionary<string, string> provided)
    {
        var lines = new List<string>
        {
            $"缺少占位符参数：{string.Join(", ", missing)}",
            "",
            "SQL 中的占位符："
        };

        foreach (var placeholder in allPlaceholders)
        {
            var status = provided.ContainsKey(placeholder)
                ? $"✓ 已提供 ({provided[placeholder]})"
                : "✗ 缺失";
            lines.Add($"  - {{{{{placeholder}}}}}  {status}");
        }

        lines.Add("");
        lines.Add("示例命令：");

        var exampleParams = string.Join(" ", allPlaceholders.Select(p =>
            provided.TryGetValue(p, out var val) ? $"--param {p}={val}" : $"--param {p}=<{p}>"));

        lines.Add($"  archery quick-query {queryName} {exampleParams}");

        return string.Join(Environment.NewLine, lines);
    }
}
