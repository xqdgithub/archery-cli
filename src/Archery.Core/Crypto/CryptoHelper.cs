using System.Security.Cryptography;

namespace Archery.Core.Crypto;

public static class CryptoHelper
{
    private static string? _saltPath;

    private static string GetSaltPath()
    {
        if (_saltPath is not null) return _saltPath;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _saltPath = Path.Combine(appData, "archery-cli", "cache", ".key_salt");
        return _saltPath;
    }

    private static byte[] DeriveMachineKey()
    {
        var saltPath = GetSaltPath();
        byte[] salt;
        if (File.Exists(saltPath))
        {
            salt = File.ReadAllBytes(saltPath);
        }
        else
        {
            salt = RandomNumberGenerator.GetBytes(16);
            var dir = Path.GetDirectoryName(saltPath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(saltPath, salt);
        }
        var input = System.Text.Encoding.UTF8.GetBytes(
            $"{Environment.MachineName}:{Environment.UserName}");
        return HMACSHA256.HashData(salt, input);
    }

    public static string Encrypt(string plaintext)
        => AesGcmEncrypt(plaintext, DeriveMachineKey());

    public static string Decrypt(string ciphertext)
        => AesGcmDecrypt(ciphertext, DeriveMachineKey());

    private static string AesGcmEncrypt(string plaintext, byte[] key)
    {
        var plainBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, tag.Length);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);
        var result = new byte[12 + plainBytes.Length + 16];
        Buffer.BlockCopy(nonce, 0, result, 0, 12);
        Buffer.BlockCopy(cipherBytes, 0, result, 12, cipherBytes.Length);
        Buffer.BlockCopy(tag, 0, result, 12 + cipherBytes.Length, 16);
        return Convert.ToBase64String(result);
    }

    private static string AesGcmDecrypt(string ciphertext, byte[] key)
    {
        var data = Convert.FromBase64String(ciphertext);
        var nonce = data[..12];
        var tag = data[^16..];
        var cipherBytes = data[12..^16];
        var plainBytes = new byte[cipherBytes.Length];
        using var aes = new AesGcm(key, tag.Length);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
        return System.Text.Encoding.UTF8.GetString(plainBytes);
    }
}

