using Archery.Core.Config;
using Archery.Core.QuickQuery;

namespace Archery.Core.Tests;

public class QuickQueryServiceTests : IDisposable
{
    private readonly string _storePath;
    private readonly TestQuickQueryService _service;

    public QuickQueryServiceTests()
    {
        _storePath = Path.Combine(Path.GetTempPath(), "archery-cli-test", Guid.NewGuid().ToString("N"), "quick-queries.json");
        _service = new TestQuickQueryService(_storePath);
    }

    public void Dispose()
    {
        var dir = Path.GetDirectoryName(_storePath);
        if (dir is not null && Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }

    [Fact]
    public void Load_首次加载时自动写入内置条目()
    {
        // Act
        var store = _service.Load();

        // Assert
        Assert.Equal(3, store.Queries.Count);
        Assert.Equal(1, store.Version);
        Assert.True(File.Exists(_service.GetStoreFilePath()));
    }

    [Fact]
    public void Add_保存后可重新加载()
    {
        // Arrange
        var store = _service.Load();
        var entry = CreateEntry("hk023");

        // Act
        _service.Add(store, entry);
        var loaded = _service.Load();

        // Assert
        Assert.Equal(4, loaded.Queries.Count);
        Assert.Equal("hk023", loaded.Queries["hk023"].Name);
        Assert.Equal("INST", loaded.Queries["hk023"].InstanceName);
    }

    [Fact]
    public void Add_重名时抛出异常()
    {
        // Arrange
        var store = _service.Load();
        _service.Add(store, CreateEntry("dup"));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _service.Add(_service.Load(), CreateEntry("dup")));
    }

    [Fact]
    public void Update_不存在时抛出异常()
    {
        // Arrange
        var store = _service.Load();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            _service.Update(store, "missing", e => e.Description = "x"));
    }

    [Fact]
    public void Remove_删除后不存在()
    {
        // Arrange
        var store = _service.Load();
        _service.Add(store, CreateEntry("temp"));

        // Act
        _service.Remove(_service.Load(), "temp");

        // Assert
        Assert.Equal(3, _service.Load().Queries.Count);
    }

    [Fact]
    public void ValidateName_非法字符抛出异常()
    {
        Assert.Throws<ArgumentException>(() => QuickQueryService.ValidateName("bad name"));
    }

    [Fact]
    public void ParseOutputMode_解析full和file()
    {
        Assert.Equal(OutputMode.File, QuickQueryService.ParseOutputMode("file"));
        Assert.Equal(OutputMode.Full, QuickQueryService.ParseOutputMode("FULL"));
        Assert.Throws<ArgumentException>(() => QuickQueryService.ParseOutputMode("display"));
    }

    [Fact]
    public void EnsureDefaults_旧Display默认输出降级为Full()
    {
        // Arrange
        var store = new QuickQueryStore
        {
            Queries =
            {
                ["legacy"] = new QuickQueryEntry
                {
                    Name = "legacy",
                    Description = "legacy",
                    InstanceName = "INST",
                    DbName = "db1",
                    SqlContent = "SELECT 1",
                    DefaultOutputMode = (OutputMode)2 // 旧版 Display
                }
            }
        };

        // Act
        var ensured = _service.EnsureDefaults(store);

        // Assert
        Assert.Equal(OutputMode.Full, ensured.Queries["legacy"].DefaultOutputMode);
    }

    [Fact]
    public void EnsureDefaults_缺失内置条目时自动补齐()
    {
        // Arrange
        var store = new QuickQueryStore();

        // Act
        var ensured = _service.EnsureDefaults(store);

        // Assert
        Assert.Equal(3, ensured.Queries.Count);
        Assert.True(ensured.Queries.ContainsKey(QuickQueryDefaults.PmsHotelDbName));
        Assert.True(ensured.Queries.ContainsKey(QuickQueryDefaults.ReportDocumentSourceName));
        Assert.True(ensured.Queries.ContainsKey(QuickQueryDefaults.AlertOverviewName));
        Assert.Contains("{{hotel}}", ensured.Queries[QuickQueryDefaults.PmsHotelDbName].SqlContent);
        Assert.Contains("{{code}}", ensured.Queries[QuickQueryDefaults.ReportDocumentSourceName].SqlContent);
        var alertEntry = ensured.Queries[QuickQueryDefaults.AlertOverviewName];
        Assert.Contains("{{timeStart}}", alertEntry.SqlContent);
        Assert.Contains("{{timeEnd}}", alertEntry.SqlContent);
        Assert.Contains("alert_group_id in (9,17)", alertEntry.SqlContent);
        Assert.Equal("RZ_BJ_OPS_ADMIN", alertEntry.InstanceName);
        Assert.Equal("devops_center", alertEntry.DbName);
        Assert.Equal(100, ensured.Queries[QuickQueryDefaults.PmsHotelDbName].LimitNumber);
        Assert.Equal(100, ensured.Queries[QuickQueryDefaults.ReportDocumentSourceName].LimitNumber);
        Assert.Equal(100, alertEntry.LimitNumber);
    }

    [Fact]
    public void EnsureDefaults_已有同名条目时不覆盖()
    {
        // Arrange
        var store = new QuickQueryStore
        {
            Queries =
            {
                [QuickQueryDefaults.PmsHotelDbName] = new QuickQueryEntry
                {
                    Name = QuickQueryDefaults.PmsHotelDbName,
                    Description = "custom",
                    InstanceName = "CUSTOM",
                    DbName = "custom_db",
                    SqlContent = "SELECT 1"
                }
            }
        };

        // Act
        var ensured = _service.EnsureDefaults(store);

        // Assert
        Assert.Equal("CUSTOM", ensured.Queries[QuickQueryDefaults.PmsHotelDbName].InstanceName);
        Assert.True(ensured.Queries.ContainsKey(QuickQueryDefaults.ReportDocumentSourceName));
        Assert.True(ensured.Queries.ContainsKey(QuickQueryDefaults.AlertOverviewName));
    }

    private static QuickQueryEntry CreateEntry(string name) => new()
    {
        Name = name,
        Description = "test",
        InstanceName = "INST",
        DbName = "db1",
        SqlContent = "SELECT 1"
    };

    private sealed class TestQuickQueryService(string storePath) : QuickQueryService
    {
        public override string GetStoreFilePath() => storePath;
    }
}
