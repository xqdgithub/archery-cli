using System.Text.RegularExpressions;
using System.Text.Encodings.Web;
using System.Text.Json;
using Archery.Core.Config;
using Archery.Core.Models;

namespace Archery.Core.Instance;

public class InstanceCatalogService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ArcheryInstanceService _instanceService;
    private readonly ConfigService _configService;

    public InstanceCatalogService(ArcheryInstanceService instanceService, ConfigService configService)
    {
        _instanceService = instanceService;
        _configService = configService;
    }

    public string GetCatalogFilePath()
    {
        var dir = Path.Combine(_configService.GetConfigDir(), "cache");
        return Path.Combine(dir, "instance-catalog.json");
    }

    public InstanceCatalog? LoadCatalog()
    {
        var path = GetCatalogFilePath();
        if (!File.Exists(path)) return null;
        try
        {
            var json = File.ReadAllText(path);
            var catalog = JsonSerializer.Deserialize<InstanceCatalog>(json, JsonOpts);
            if (catalog is not null)
                MigrateCatalogEntries(catalog);
            return catalog;
        }
        catch
        {
            return null;
        }
    }

    private static void MigrateCatalogEntries(InstanceCatalog catalog)
    {
        foreach (var inst in catalog.Instances)
            InstanceTypeFilter.NormalizeCatalogEntry(inst);
    }

    public void SaveCatalog(InstanceCatalog catalog)
    {
        var path = GetCatalogFilePath();
        var dir = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(catalog, JsonOpts);
        File.WriteAllText(path, json);
    }

    public bool IsStale(InstanceCatalog? catalog, ArcheryConfig config)
    {
        if (catalog is null) return true;
        if (!catalog.Host.Equals(config.Host, StringComparison.OrdinalIgnoreCase)) return true;
        return catalog.ExpiresAt <= DateTimeOffset.Now;
    }

    public async Task<InstanceCatalog> GetCatalogAsync(bool refreshIfStale = true)
    {
        var config = _configService.Load();
        var catalog = LoadCatalog();
        if (catalog is not null && (!refreshIfStale || !IsStale(catalog, config)))
            return catalog;

        await RefreshAsync();
        return LoadCatalog() ?? throw new InvalidOperationException("实例缓存刷新后仍无法加载");
    }

    public async Task<InstanceRefreshResult> RefreshAsync()
    {
        var config = _configService.Load();
        var credentialError = _configService.ValidateCredentials(config);
        if (credentialError is not null)
            throw new InvalidOperationException(credentialError);

        var password = _configService.GetDecryptedPassword(config);
        var allInstances = await _instanceService.GetInstancesAsync(config.Username, password);
        var remoteMap = allInstances.ToDictionary(i => i.InstanceName, StringComparer.OrdinalIgnoreCase);
        var filtered = InstanceFilterHelper.ApplyFilter(allInstances, i => i.InstanceName, config);

        var include = InstanceFilterHelper.NormalizeList(config.InstanceIncludeList);
        if (include.Count > 0)
        {
            foreach (var name in include)
            {
                if (filtered.Any(i => i.InstanceName.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    continue;
                filtered.Add(new InstanceCatalogEntry { InstanceName = name });
            }
        }

        foreach (var inst in filtered)
            EnrichInstanceMetadata(inst, remoteMap);

        var missingFromRemote = include
            .Where(name => !allInstances.Any(i => i.InstanceName.Equals(name, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var result = new InstanceRefreshResult
        {
            Filter = InstanceFilterHelper.ToFilterInfo(config),
            Skipped = missingFromRemote
        };

        var refreshedEntries = new List<InstanceCatalogEntry>();
        foreach (var inst in filtered)
        {
            try
            {
                var dbs = await _instanceService.GetDatabasesAsync(inst.InstanceName, config.Username, password);
                refreshedEntries.Add(new InstanceCatalogEntry
                {
                    InstanceName = inst.InstanceName,
                    DbType = inst.DbType,
                    InstanceType = inst.InstanceType,
                    Databases = dbs.OrderBy(d => d).ToList()
                });
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{inst.InstanceName}: {ex.Message}");
            }
        }

        var now = DateTimeOffset.Now;
        var ttlDays = config.CatalogCacheTtlDays > 0 ? config.CatalogCacheTtlDays : 7;
        var catalog = new InstanceCatalog
        {
            Host = config.Host,
            UpdatedAt = now,
            ExpiresAt = now.AddDays(ttlDays),
            Instances = refreshedEntries,
            DbIndex = BuildDbIndex(refreshedEntries)
        };

        SaveCatalog(catalog);

        result.Refreshed = refreshedEntries.Count;
        result.Instances = refreshedEntries.Select(e => e.InstanceName).ToList();
        result.TotalDatabases = refreshedEntries.Sum(e => e.Databases.Count);
        result.UpdatedAt = catalog.UpdatedAt;
        result.ExpiresAt = catalog.ExpiresAt;
        return result;
    }

    public List<InstanceCatalogEntry> GetInstancesFromCatalog(InstanceCatalog catalog, string? dbType = null)
    {
        if (string.IsNullOrEmpty(dbType)) return catalog.Instances;
        return catalog.Instances
            .Where(i => i.DbType.Equals(dbType, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public List<string> GetDatabasesFromCatalog(InstanceCatalog catalog, string instanceName)
    {
        var entry = catalog.Instances.FirstOrDefault(i =>
            i.InstanceName.Equals(instanceName, StringComparison.OrdinalIgnoreCase));
        return entry?.Databases ?? [];
    }

    public List<string> FindInstancesByDb(InstanceCatalog catalog, string dbName)
    {
        if (catalog.DbIndex.TryGetValue(dbName, out var instances))
            return instances.ToList();
        return [];
    }

    public string ResolveInstance(InstanceCatalog catalog, string dbName, string? instanceName)
    {
        if (!string.IsNullOrWhiteSpace(instanceName))
            return instanceName;

        var matches = FindInstancesByDb(catalog, dbName);
        return matches.Count switch
        {
            0 => throw new InvalidOperationException(
                $"未在缓存中找到库 '{dbName}' 对应的实例。请运行 archery instance refresh 或手动指定 --instance"),
            1 => matches[0],
            _ => throw new InvalidOperationException(
                $"库 '{dbName}' 对应多个实例: {string.Join(", ", matches)}。请显式指定 --instance")
        };
    }

    public List<DatabaseSearchResult> SearchDatabases(
        InstanceCatalog catalog,
        string pattern,
        bool useRegex = false,
        string? instanceFilter = null,
        string? dbTypeFilter = InstanceTypeFilter.DefaultDbType,
        string? instanceTypeFilter = InstanceTypeFilter.DefaultInstanceType)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new ArgumentException("搜索模式不能为空");

        var normalizedDbType = InstanceTypeFilter.NormalizeDbTypeFilter(dbTypeFilter);
        var normalizedInstanceType = InstanceTypeFilter.NormalizeInstanceTypeFilter(instanceTypeFilter);
        var matcher = CreateMatcher(pattern.Trim(), useRegex);
        var results = new List<DatabaseSearchResult>();

        foreach (var inst in catalog.Instances)
        {
            if (!string.IsNullOrEmpty(instanceFilter)
                && !inst.InstanceName.Equals(instanceFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!InstanceTypeFilter.MatchesDbType(inst, normalizedDbType))
                continue;

            if (!InstanceTypeFilter.MatchesInstanceType(inst, normalizedInstanceType))
                continue;

            foreach (var db in inst.Databases)
            {
                if (!matcher(db)) continue;
                results.Add(new DatabaseSearchResult
                {
                    Database = db,
                    InstanceName = inst.InstanceName,
                    DbType = inst.DbType,
                    InstanceType = InstanceTypeFilter.ResolveInstanceType(inst)
                });
            }
        }

        return results
            .OrderBy(r => r.Database, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.InstanceName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Func<string, bool> CreateMatcher(string pattern, bool useRegex)
    {
        if (useRegex)
        {
            Regex regex;
            try
            {
                regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"无效的正则表达式: {ex.Message}");
            }

            return db => regex.IsMatch(db);
        }

        return db => db.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, List<string>> BuildDbIndex(IEnumerable<InstanceCatalogEntry> instances)
    {
        var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var inst in instances)
        {
            foreach (var db in inst.Databases)
            {
                if (!index.ContainsKey(db)) index[db] = [];
                if (!index[db].Contains(inst.InstanceName, StringComparer.OrdinalIgnoreCase))
                    index[db].Add(inst.InstanceName);
            }
        }
        return index;
    }

    private static void EnrichInstanceMetadata(
        InstanceCatalogEntry inst,
        IReadOnlyDictionary<string, InstanceCatalogEntry> remoteMap)
    {
        if (remoteMap.TryGetValue(inst.InstanceName, out var remote))
        {
            if (string.IsNullOrWhiteSpace(inst.DbType) && !string.IsNullOrWhiteSpace(remote.DbType))
                inst.DbType = remote.DbType;
            if (string.IsNullOrWhiteSpace(inst.InstanceType) && !string.IsNullOrWhiteSpace(remote.InstanceType))
                inst.InstanceType = remote.InstanceType;
        }

        InstanceTypeFilter.NormalizeCatalogEntry(inst);
    }
}
