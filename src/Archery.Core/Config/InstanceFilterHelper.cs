namespace Archery.Core.Config;

using Archery.Core.Models;

public static class InstanceFilterHelper
{
    public static List<string> NormalizeList(IEnumerable<string>? items)
    {
        if (items is null) return [];
        return items
            .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static List<T> ApplyFilter<T>(
        IEnumerable<T> items,
        Func<T, string> nameSelector,
        ArcheryConfig config)
    {
        var include = NormalizeList(config.InstanceIncludeList);
        var exclude = NormalizeList(config.InstanceExcludeList);
        var list = items.ToList();

        if (include.Count > 0)
        {
            var includeSet = new HashSet<string>(include, StringComparer.OrdinalIgnoreCase);
            return list.Where(i => includeSet.Contains(nameSelector(i))).ToList();
        }

        if (exclude.Count > 0)
        {
            var excludeSet = new HashSet<string>(exclude, StringComparer.OrdinalIgnoreCase);
            return list.Where(i => !excludeSet.Contains(nameSelector(i))).ToList();
        }

        return list;
    }

    public static InstanceFilterInfo ToFilterInfo(ArcheryConfig config)
        => new()
        {
            Include = NormalizeList(config.InstanceIncludeList),
            Exclude = NormalizeList(config.InstanceExcludeList)
        };
}
