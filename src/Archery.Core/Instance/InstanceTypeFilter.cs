using Archery.Core.Models;

namespace Archery.Core.Instance;

public static class InstanceTypeFilter
{
    public const string DefaultDbType = "mysql";
    public const string DefaultInstanceType = "slave";

    public static string? NormalizeDbTypeFilter(string? dbType)
    {
        if (string.IsNullOrWhiteSpace(dbType))
            return DefaultDbType;

        var filter = dbType.Trim();
        return filter.Equals("all", StringComparison.OrdinalIgnoreCase) ? null : filter;
    }

    public static string? NormalizeInstanceTypeFilter(string? instanceType)
    {
        if (string.IsNullOrWhiteSpace(instanceType))
            return DefaultInstanceType;

        var filter = instanceType.Trim();
        if (filter.Equals("all", StringComparison.OrdinalIgnoreCase))
            return null;
        if (filter.Equals("RO", StringComparison.OrdinalIgnoreCase))
            return "slave";
        if (filter.Equals("RW", StringComparison.OrdinalIgnoreCase))
            return "master";
        return filter;
    }

    public static bool MatchesDbType(InstanceCatalogEntry instance, string? dbTypeFilter)
    {
        if (dbTypeFilter is null)
            return true;

        if (string.IsNullOrWhiteSpace(instance.DbType))
            return dbTypeFilter.Equals(DefaultDbType, StringComparison.OrdinalIgnoreCase);

        return instance.DbType.Equals(dbTypeFilter, StringComparison.OrdinalIgnoreCase);
    }

    public static bool MatchesInstanceType(InstanceCatalogEntry instance, string? instanceTypeFilter)
    {
        if (instanceTypeFilter is null)
            return true;

        return instance.InstanceType.Equals(instanceTypeFilter, StringComparison.OrdinalIgnoreCase);
    }

    public static string ResolveInstanceType(InstanceCatalogEntry instance)
        => instance.InstanceType;

    public static string InferFromName(string instanceName)
    {
        if (string.IsNullOrWhiteSpace(instanceName)) return "";

        var upper = instanceName.ToUpperInvariant();
        if (upper.Contains("SLAVE") || upper.EndsWith("_RO") || upper.Contains("_RO_"))
            return "slave";
        if (upper.Contains("MASTER") || upper.EndsWith("_RW") || upper.Contains("_RW_"))
            return "master";
        return "";
    }

    public static void NormalizeCatalogEntry(InstanceCatalogEntry instance)
    {
        if (string.IsNullOrWhiteSpace(instance.DbType))
            instance.DbType = DefaultDbType;

        if (string.IsNullOrWhiteSpace(instance.InstanceType))
            instance.InstanceType = InferFromName(instance.InstanceName);
    }
}
