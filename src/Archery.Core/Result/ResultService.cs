using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Models;

namespace Archery.Core.Result;

public class ResultService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping  // 中文不编码为 \uXXXX
    };

    public virtual string GetResultDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "archery-cli", "results");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    public virtual async Task<string> SaveResultAsync(QueryResponse response)
    {
        var dir = GetResultDirectory();
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var suffix = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var fileName = timestamp + "_" + suffix + ".json";
        var filePath = Path.Combine(dir, fileName);
        var json = JsonSerializer.Serialize(response, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    public virtual async Task<QueryResponse?> ReadResultAsync(string filePath)
    {
        if (!File.Exists(filePath)) return null;
        var json = await File.ReadAllTextAsync(filePath);
        return JsonSerializer.Deserialize<QueryResponse>(json, JsonOptions);
    }
}
