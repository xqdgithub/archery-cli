using Archery.Core.FastQuery;
using Archery.Core.Config;

namespace Archery.Core.Tests;

public class FastQueryServiceTests : IDisposable
{
    private readonly string _storePath;
    private readonly TestFastQueryService _service;

    public FastQueryServiceTests()
    {
        _storePath = Path.Combine(Path.GetTempPath(), "archery-cli-test", Guid.NewGuid().ToString("N"), "fast-queries.json");
        _service = new TestFastQueryService(_storePath);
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
        Assert.Equal(2, store.Queries.Count);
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
        Assert.Equal(3, loaded.Queries.Count);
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
        Assert.Equal(2, _service.Load().Queries.Count);
    }

    [Fact]
    public void ValidateName_非法字符抛出异常()
    {
        Assert.Throws<ArgumentException>(() => FastQueryService.ValidateName("bad name"));
    }

    [Fact]
    public void ParseOutputMode_解析三种模式()
    {
        Assert.Equal(OutputMode.File, FastQueryService.ParseOutputMode("file"));
        Assert.Equal(OutputMode.Display, FastQueryService.ParseOutputMode("DISPLAY"));
    }

    [Fact]
    public void EnsureDefaults_缺失内置条目时自动补齐()
    {
        // Arrange
        var store = new FastQueryStore();

        // Act
        var ensured = _service.EnsureDefaults(store);

        // Assert
        Assert.Equal(2, ensured.Queries.Count);
        Assert.True(ensured.Queries.ContainsKey(FastQueryDefaults.PmsHotelDbName));
        Assert.True(ensured.Queries.ContainsKey(FastQueryDefaults.ReportDocumentSourceName));
        Assert.Contains("{{hotel_code}}", ensured.Queries[FastQueryDefaults.PmsHotelDbName].SqlContent);
        Assert.Contains("{{document_code}}", ensured.Queries[FastQueryDefaults.ReportDocumentSourceName].SqlContent);
        Assert.Equal(0, ensured.Queries[FastQueryDefaults.PmsHotelDbName].LimitNumber);
        Assert.Equal(100, ensured.Queries[FastQueryDefaults.ReportDocumentSourceName].LimitNumber);
    }

    [Fact]
    public void EnsureDefaults_已有同名条目时不覆盖()
    {
        // Arrange
        var store = new FastQueryStore
        {
            Queries =
            {
                [FastQueryDefaults.PmsHotelDbName] = new FastQueryEntry
                {
                    Name = FastQueryDefaults.PmsHotelDbName,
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
        Assert.Equal("CUSTOM", ensured.Queries[FastQueryDefaults.PmsHotelDbName].InstanceName);
        Assert.True(ensured.Queries.ContainsKey(FastQueryDefaults.ReportDocumentSourceName));
    }

    private static FastQueryEntry CreateEntry(string name) => new()
    {
        Name = name,
        Description = "test",
        InstanceName = "INST",
        DbName = "db1",
        SqlContent = "SELECT 1"
    };

    private sealed class TestFastQueryService(string storePath) : FastQueryService
    {
        public override string GetStoreFilePath() => storePath;
    }
}
