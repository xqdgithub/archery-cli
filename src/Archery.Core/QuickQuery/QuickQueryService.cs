using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Config;
using Archery.Core.Paths;

namespace Archery.Core.QuickQuery;

public class QuickQueryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public virtual string GetStoreFilePath()
        => ArcheryPaths.GetConfigFilePath("quick-queries.json");

    public virtual QuickQueryStore Load()
    {
        var path = GetStoreFilePath();
        if (!File.Exists(path))
            return EnsureDefaults(new QuickQueryStore());

        try
        {
            var json = File.ReadAllText(path);
            var store = JsonSerializer.Deserialize<QuickQueryStore>(json, JsonOptions) ?? new QuickQueryStore();
            return EnsureDefaults(store);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"快捷查询配置文件损坏: {path}。请备份后修复或删除该文件。详情: {ex.Message}");
        }
    }

    public QuickQueryStore EnsureDefaults(QuickQueryStore store)
    {
        var changed = false;
        // 兼容旧数据：原 Display 输出模式已移除，降级为 Full
        foreach (var entry in store.Queries.Values)
        {
            if (entry.DefaultOutputMode.HasValue && !Enum.IsDefined(entry.DefaultOutputMode.Value))
            {
                entry.DefaultOutputMode = OutputMode.Full;
                changed = true;
            }
        }

        foreach (var builtin in QuickQueryDefaults.CreateBuiltinEntries())
        {
            if (store.Queries.ContainsKey(builtin.Name))
                continue;

            store.Queries[builtin.Name] = builtin;
            changed = true;
        }

        if (changed)
            Save(store);

        return store;
    }

    public virtual void Save(QuickQueryStore store)
    {
        var path = GetStoreFilePath();
        ArcheryPaths.EnsureDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(store, JsonOptions);
        File.WriteAllText(path, json);
    }

    public static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("快捷查询名称不能为空");

        if (name.Length > 64)
            throw new ArgumentException("快捷查询名称长度不能超过 64 字符");

        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch) || ch is '_' or '-')
                continue;
            throw new ArgumentException($"快捷查询名称包含非法字符: {name}。仅允许字母、数字、下划线和连字符");
        }
    }

    public static OutputMode ParseOutputMode(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "full" => OutputMode.Full,
            "file" => OutputMode.File,
            _ => throw new ArgumentException($"无效的输出模式: {value}。可选: full, file")
        };
    }

    public QuickQueryEntry Add(QuickQueryStore store, QuickQueryEntry entry)
    {
        ValidateName(entry.Name);
        if (store.Queries.ContainsKey(entry.Name))
            throw new InvalidOperationException($"快捷查询已存在: {entry.Name}。请使用 set 更新");

        ValidateRequiredFields(entry);
        var now = DateTime.Now;
        entry.CreatedAt = now;
        entry.UpdatedAt = now;
        store.Queries[entry.Name] = entry;
        Save(store);
        return entry;
    }

    public QuickQueryEntry Update(QuickQueryStore store, string name, Action<QuickQueryEntry> update)
    {
        ValidateName(name);
        if (!store.Queries.TryGetValue(name, out var entry))
            throw new InvalidOperationException($"快捷查询不存在: {name}");

        update(entry);
        entry.UpdatedAt = DateTime.Now;
        store.Queries[name] = entry;
        Save(store);
        return entry;
    }

    public void Remove(QuickQueryStore store, string name)
    {
        ValidateName(name);
        if (!store.Queries.Remove(name))
            throw new InvalidOperationException($"快捷查询不存在: {name}");

        Save(store);
    }

    public QuickQueryEntry Get(QuickQueryStore store, string name)
    {
        ValidateName(name);
        if (!store.Queries.TryGetValue(name, out var entry))
            throw new InvalidOperationException($"快捷查询不存在: {name}");

        return entry;
    }

    private static void ValidateRequiredFields(QuickQueryEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.InstanceName))
            throw new ArgumentException("instance 不能为空");
        if (string.IsNullOrWhiteSpace(entry.DbName))
            throw new ArgumentException("db 不能为空");
        if (string.IsNullOrWhiteSpace(entry.SqlContent))
            throw new ArgumentException("sql 不能为空");
    }
}
