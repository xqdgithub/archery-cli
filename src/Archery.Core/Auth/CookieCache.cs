using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace Archery.Core.Auth;

public class CookieCache
{
    private readonly ConcurrentDictionary<string, CookieEntry> _cache = new();
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(25);
    private readonly string _cacheFilePath;
    // 紧凑 + 中文不编码
    private static readonly JsonSerializerOptions JsonOpts = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public record CookieEntry(string Cookie, DateTimeOffset ExpiresAt);

    public CookieCache()
    {
        _cacheFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "archery-cli", "cache", "cookies.json");
        LoadFromFile();
    }

    public string? Get(string baseUrl)
        => _cache.TryGetValue(baseUrl, out var entry)
           && entry.ExpiresAt > DateTimeOffset.Now
           ? entry.Cookie : null;

    public void Set(string baseUrl, string cookie)
    {
        _cache[baseUrl] = new(cookie, DateTimeOffset.Now + CacheTtl);
        SaveToFile();
    }

    public void Clear(string baseUrl)
    {
        _cache.TryRemove(baseUrl, out _);
        SaveToFile();
    }

    public void ClearAll()
    {
        _cache.Clear();
        SaveToFile();
    }

    private void LoadFromFile()
    {
        if (!File.Exists(_cacheFilePath)) return;
        try
        {
            var json = File.ReadAllText(_cacheFilePath);
            var entries = JsonSerializer.Deserialize<Dictionary<string, CookieEntry>>(json, JsonOpts);
            if (entries is not null)
                foreach (var (key, value) in entries)
                    if (value.ExpiresAt > DateTimeOffset.Now)
                        _cache[key] = value;
        }
        catch { /* 文件损坏则忽略，重新登录即可 */ }
    }

    private void SaveToFile()
    {
        try
        {
            var dir = Path.GetDirectoryName(_cacheFilePath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var valid = _cache.Where(kv => kv.Value.ExpiresAt > DateTimeOffset.Now)
                              .ToDictionary(kv => kv.Key, kv => kv.Value);
            var json = JsonSerializer.Serialize(valid, JsonOpts);
            File.WriteAllText(_cacheFilePath, json);
        }
        catch { /* 写入失败不影响运行 */ }
    }
}
