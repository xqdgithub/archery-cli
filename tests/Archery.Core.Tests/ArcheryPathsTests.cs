using Archery.Core.Paths;
using Xunit;

namespace Archery.Core.Tests;

[Collection("ArcheryPaths")]
public class ArcheryPathsTests : IDisposable
{
    private readonly string _root;
    private readonly string? _oldUserProfile;
    private readonly string? _oldAppData;
    private readonly string? _oldXdgConfig;
    private readonly string? _oldXdgData;

    public ArcheryPathsTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "archery-cli-path-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);

        _oldUserProfile = Environment.GetEnvironmentVariable("USERPROFILE");
        _oldAppData = Environment.GetEnvironmentVariable("APPDATA");
        _oldXdgConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        _oldXdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");

        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", null);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", null);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("USERPROFILE", _oldUserProfile);
        Environment.SetEnvironmentVariable("APPDATA", _oldAppData);
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", _oldXdgConfig);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", _oldXdgData);

        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void GetConfigDirectory_使用UserProfile下的config目录()
    {
        // Act
        var configDir = ArcheryPaths.GetConfigDirectory();

        // Assert
        Assert.Equal(Path.Combine(_root, ".config", "archery-cli"), configDir);
    }

    [Fact]
    public void GetDataDirectory_Windows使用AppData()
    {
        if (!OperatingSystem.IsWindows())
            return;

        // Arrange
        var appData = Path.Combine(_root, "AppData", "Roaming");
        Directory.CreateDirectory(appData);
        Environment.SetEnvironmentVariable("APPDATA", appData);

        // Act
        var dataDir = ArcheryPaths.GetDataDirectory();

        // Assert
        Assert.Equal(Path.Combine(appData, "archery-cli"), dataDir);
        Assert.NotEqual(ArcheryPaths.GetConfigDirectory(), dataDir);
    }

    [Fact]
    public void GetConfigFilePath_与GetDataFilePath_分属不同根目录()
    {
        // Arrange
        if (OperatingSystem.IsWindows())
        {
            var appData = Path.Combine(_root, "AppData", "Roaming");
            Directory.CreateDirectory(appData);
            Environment.SetEnvironmentVariable("APPDATA", appData);
        }

        // Act
        var configFile = ArcheryPaths.GetConfigFilePath("config.enc.json");
        var dataFile = ArcheryPaths.GetDataFilePath("cache", "cookies.json");

        // Assert
        Assert.Contains(".config", configFile);
        Assert.Contains("cookies.json", dataFile);
        Assert.DoesNotContain(".config", dataFile);
    }
}

[CollectionDefinition("ArcheryPaths", DisableParallelization = true)]
public class ArcheryPathsCollection;
