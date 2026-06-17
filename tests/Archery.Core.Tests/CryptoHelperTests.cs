using Archery.Core.Crypto;
using Xunit;

namespace Archery.Core.Tests;

public class CryptoHelperTests
{
    [Fact]
    public void 加密解密往返_原文一致()
    {
        var plaintext = "测试密码123!@#";
        var encrypted = CryptoHelper.Encrypt(plaintext);
        var decrypted = CryptoHelper.Decrypt(encrypted);
        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void 加密后结果非空且非原文()
    {
        var plaintext = "hello";
        var encrypted = CryptoHelper.Encrypt(plaintext);
        Assert.NotEmpty(encrypted);
        Assert.NotEqual(plaintext, encrypted);
    }

    [Fact]
    public void 不同原文加密结果不同()
    {
        var enc1 = CryptoHelper.Encrypt("password1");
        var enc2 = CryptoHelper.Encrypt("password2");
        Assert.NotEqual(enc1, enc2);
    }

    [Fact]
    public void 空字符串加密解密()
    {
        var plaintext = "";
        var encrypted = CryptoHelper.Encrypt(plaintext);
        var decrypted = CryptoHelper.Decrypt(encrypted);
        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void 长文本加密解密()
    {
        var plaintext = "这是一段很长的测试文本，包含中文字符、英文letters、数字123456789、特殊符号!@#$%^&*()";
        var encrypted = CryptoHelper.Encrypt(plaintext);
        var decrypted = CryptoHelper.Decrypt(encrypted);
        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void 同一原文多次加密结果可能不同_AES_GCM有随机nonce()
    {
        // Windows DPAPI 每次加密结果可能相同，但 AES-GCM 因随机 nonce 每次不同
        // 此测试在非 Windows 上应通过
        if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
            System.Runtime.InteropServices.OSPlatform.Windows))
        {
            var enc1 = CryptoHelper.Encrypt("same_text");
            var enc2 = CryptoHelper.Encrypt("same_text");
            // AES-GCM 使用随机 nonce，每次加密结果应不同
            Assert.NotEqual(enc1, enc2);
            // 但解密后都应是原文
            Assert.Equal("same_text", CryptoHelper.Decrypt(enc1));
            Assert.Equal("same_text", CryptoHelper.Decrypt(enc2));
        }
    }
}
