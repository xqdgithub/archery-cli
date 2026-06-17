using Archery.Core.Config;

namespace Archery.Core.FastQuery;

public class FastQueryEntry
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string InstanceName { get; set; } = "";
    public string DbName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string SqlContent { get; set; } = "";
    public int LimitNumber { get; set; } = 100;
    public OutputMode? DefaultOutputMode { get; set; }
    public string? DefaultDisplayTitle { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class FastQueryStore
{
    public int Version { get; set; } = 1;
    public Dictionary<string, FastQueryEntry> Queries { get; set; } = new(StringComparer.Ordinal);
}
