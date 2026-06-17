using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Config;

namespace Archery.Core.FastQuery;

public class FastQueryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public virtual string GetStoreFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "archery-cli", "fast-queries.json");
    }

    public virtual FastQueryStore Load()
    {
        var path = GetStoreFilePath();
        if (!File.Exists(path))
            return EnsureDefaults(new FastQueryStore());

        try
        {
            var json = File.ReadAllText(path);
            var store = JsonSerializer.Deserialize<FastQueryStore>(json, JsonOptions) ?? new FastQueryStore();
            return EnsureDefaults(store);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"快捷查询配置文件损坏: {path}。请备份后修复或删除该文件。详情: {ex.Message}");
        }
    }

    /// <summary>
    /// 补齐缺失的内置快捷查询（不覆盖用户已存在或已修改的同名条目）。
    /// </summary>
    public FastQueryStore EnsureDefaults(FastQueryStore store)
    {
        var changed = false;
        foreach (var builtin in FastQueryDefaults.CreateBuiltinEntries())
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

    public virtual void Save(FastQueryStore store)
    {
        var path = GetStoreFilePath();
        var dir = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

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
            "display" => OutputMode.Display,
            _ => throw new ArgumentException($"无效的输出模式: {value}。可选: full, file, display")
        };
    }

    public FastQueryEntry Add(FastQueryStore store, FastQueryEntry entry)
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

    public FastQueryEntry Update(FastQueryStore store, string name, Action<FastQueryEntry> update)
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

    public void Remove(FastQueryStore store, string name)
    {
        ValidateName(name);
        if (!store.Queries.Remove(name))
            throw new InvalidOperationException($"快捷查询不存在: {name}");

        Save(store);
    }

    public FastQueryEntry Get(FastQueryStore store, string name)
    {
        ValidateName(name);
        if (!store.Queries.TryGetValue(name, out var entry))
            throw new InvalidOperationException($"快捷查询不存在: {name}");

        return entry;
    }

    private static void ValidateRequiredFields(FastQueryEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.InstanceName))
            throw new ArgumentException("instance 不能为空");
        if (string.IsNullOrWhiteSpace(entry.DbName))
            throw new ArgumentException("db 不能为空");
        if (string.IsNullOrWhiteSpace(entry.SqlContent))
            throw new ArgumentException("sql 不能为空");
    }
}
