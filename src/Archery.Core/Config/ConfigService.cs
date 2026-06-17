using System.Text.Json;
using System.Text.Encodings.Web;
using Archery.Core.Crypto;

namespace Archery.Core.Config;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public virtual string GetConfigFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "archery-cli", "config.enc.json");
    }

    public virtual string GetConfigDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "archery-cli");
    }

    public virtual ArcheryConfig Load()
    {
        var path = GetConfigFilePath();
        if (!File.Exists(path)) return new ArcheryConfig();
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<ArcheryConfig>(json, JsonOptions) ?? new ArcheryConfig();
    }

    public virtual void Save(ArcheryConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.EncryptedPassword) && !IsEncrypted(config.EncryptedPassword))
            config.EncryptedPassword = CryptoHelper.Encrypt(config.EncryptedPassword);
        var dir = Path.GetDirectoryName(GetConfigFilePath())!;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(GetConfigFilePath(), json);
    }

    public virtual void Clear()
    {
        var path = GetConfigFilePath();
        if (File.Exists(path)) File.Delete(path);
    }

    public virtual string GetDecryptedPassword(ArcheryConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.EncryptedPassword)) return "";
        return CryptoHelper.Decrypt(config.EncryptedPassword);
    }

    public virtual string? ValidateCredentials(ArcheryConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrWhiteSpace(config.EncryptedPassword))
            return "请先运行 archery config set --username <用户名> --password <密码> 配置凭据";
        return null;
    }

    private static bool IsEncrypted(string text) => text.Length > 50 && !text.Contains(' ');
}
