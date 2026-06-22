namespace Archery.Core.Models;

public class InstanceCatalog
{
    public string Host { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public List<InstanceCatalogEntry> Instances { get; set; } = [];
    public Dictionary<string, List<string>> DbIndex { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class InstanceCatalogEntry
{
    public string InstanceName { get; set; } = "";
    public string DbType { get; set; } = "";
    public string InstanceType { get; set; } = "";
    public List<string> Databases { get; set; } = [];
}

public class InstanceRefreshResult
{
    public int Refreshed { get; set; }
    public List<string> Instances { get; set; } = [];
    public int TotalDatabases { get; set; }
    public List<string> Skipped { get; set; } = [];
    public List<string> Errors { get; set; } = [];
    public InstanceFilterInfo Filter { get; set; } = new();
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public class InstanceFilterInfo
{
    public List<string> Include { get; set; } = [];
    public List<string> Exclude { get; set; } = [];
}

public class GroupInstanceInfo
{
    public int Id { get; set; }
    public string InstanceName { get; set; } = "";
    public string DbType { get; set; } = "";
    public string Type { get; set; } = "";
}

public class DatabaseSearchResult
{
    public string Database { get; set; } = "";
    public string InstanceName { get; set; } = "";
    public string DbType { get; set; } = "";
    public string InstanceType { get; set; } = "";
}
