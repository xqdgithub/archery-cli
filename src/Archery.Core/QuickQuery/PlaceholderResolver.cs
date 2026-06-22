using System.Text.RegularExpressions;

namespace Archery.Core.QuickQuery;

public static partial class PlaceholderResolver
{
    [GeneratedRegex(@"\{\{([a-zA-Z_][a-zA-Z0-9_]*)\}\}", RegexOptions.Compiled)]
    private static partial Regex PlaceholderRegex();

    public static IReadOnlyList<string> ExtractPlaceholders(string sql)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in PlaceholderRegex().Matches(sql))
        {
            var name = match.Groups[1].Value;
            if (seen.Add(name))
                names.Add(name);
        }

        return names;
    }

    public static IReadOnlyList<string> GetMissingPlaceholders(string sql, IReadOnlyDictionary<string, string> parameters)
    {
        return ExtractPlaceholders(sql)
            .Where(name => !parameters.ContainsKey(name))
            .ToList();
    }

    public static string Replace(string sql, IReadOnlyDictionary<string, string> parameters)
    {
        return PlaceholderRegex().Replace(sql, match =>
        {
            var name = match.Groups[1].Value;
            return parameters.TryGetValue(name, out var value) ? value : match.Value;
        });
    }
}
