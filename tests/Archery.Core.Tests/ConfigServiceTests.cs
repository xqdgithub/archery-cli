using Archery.Core.Config;
using Xunit;

namespace Archery.Core.Tests;

public class ConfigServiceTests
{
    private readonly ConfigService _service;

    public ConfigServiceTests()
    {
        _service = new ConfigService();
        // 清理测试前可能存在的配置文件
        var path = _service.GetConfigFilePath();
        if (File.Exists(path))
            File.Delete(path);
    }

    [Fact]
    public void 加载不存在文件时返回默认配置()
    {
        var config = _service.Load();
        Assert.NotNull(config);
        Assert.Equal("localhost", config.Host);
        Assert.Equal("", config.Username);
        Assert.Equal(OutputMode.Full, config.DefaultOutputMode);
    }

    [Fact]
    public void 保存后重新加载字段一致()
    {
        var config = new ArcheryConfig
        {
            Host = "test.example.com",
            Username = "testuser",
            EncryptedPassword = "testpass",  // 明文密码，Save 时会自动加密
            DefaultInstance = "RZ_BJ_OPS_ADMIN",
            DefaultDb = "devops_center",
            DefaultOutputMode = OutputMode.File
        };

        _service.Save(config);
        var loaded = _service.Load();

        Assert.Equal("test.example.com", loaded.Host);
        Assert.Equal("testuser", loaded.Username);
        Assert.Equal("RZ_BJ_OPS_ADMIN", loaded.DefaultInstance);
        Assert.Equal("devops_center", loaded.DefaultDb);
        Assert.Equal(OutputMode.File, loaded.DefaultOutputMode);
        // 密码已加密，不应等于原文
        Assert.NotEqual("testpass", loaded.EncryptedPassword);
    }

    [Fact]
    public void 加载旧配置的Display输出模式时降级为Full()
    {
        var config = new ArcheryConfig
        {
            Username = "testuser",
            DefaultOutputMode = (OutputMode)2 // 旧版 Display
        };

        _service.Save(config);
        var loaded = _service.Load();

        Assert.Equal(OutputMode.Full, loaded.DefaultOutputMode);
    }

    [Fact]
    public void 加密密码解密后与原文一致()
    {
        var config = new ArcheryConfig
        {
            Username = "testuser",
            EncryptedPassword = "mypassword123"
        };

        _service.Save(config);
        var loaded = _service.Load();

        var decrypted = _service.GetDecryptedPassword(loaded);
        Assert.Equal("mypassword123", decrypted);
    }

    [Fact]
    public void 清除后加载返回默认配置()
    {
        var config = new ArcheryConfig
        {
            Host = "custom.host",
            Username = "user"
        };
        _service.Save(config);
        _service.Clear();

        var loaded = _service.Load();
        Assert.Equal("localhost", loaded.Host);
        Assert.Equal("", loaded.Username);
    }

    [Fact]
    public void 空密码解密返回空字符串()
    {
        var config = new ArcheryConfig { EncryptedPassword = "" };
        var result = _service.GetDecryptedPassword(config);
        Assert.Equal("", result);
    }

    [Fact]
    public void 配置文件路径正确()
    {
        var path = _service.GetConfigFilePath();
        Assert.Contains("archery-cli", path);
        Assert.EndsWith("config.enc.json", path);
    }
}
