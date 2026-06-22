using Archery.Core.Result;
using Archery.Core.Models;
using Xunit;

namespace Archery.Core.Tests;

public class ResultServiceTests : IDisposable
{
    private readonly ResultService _service;
    private readonly string _root;
    private readonly string? _oldAppData;

    public ResultServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "archery-cli-result-test", Guid.NewGuid().ToString("N"));
        var appData = Path.Combine(_root, "AppData", "Roaming");
        Directory.CreateDirectory(appData);
        _oldAppData = Environment.GetEnvironmentVariable("APPDATA");
        Environment.SetEnvironmentVariable("APPDATA", appData);
        _service = new ResultService();
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("APPDATA", _oldAppData);
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task 保存后可读取数据一致()
    {
        // Arrange
        var response = new QueryResponse
        {
            Status = 0,
            Msg = "ok",
            Data = new QueryData
            {
                FullSql = "SELECT 1",
                ColumnList = ["id", "name"],
                Rows = [[1, "test"]],
                AffectedRows = 1,
                QueryTime = 0.01
            }
        };

        // Act
        var filePath = await _service.SaveResultAsync(response);

        // Assert
        Assert.NotEmpty(filePath);
        Assert.True(File.Exists(filePath));

        var loaded = await _service.ReadResultAsync(filePath);
        Assert.NotNull(loaded);
        Assert.Equal(0, loaded.Status);
        Assert.Equal("ok", loaded.Msg);
        Assert.Equal("SELECT 1", loaded.Data?.FullSql);
        Assert.Equal(1, loaded.Data?.AffectedRows);
    }

    [Fact]
    public async Task 读取不存在文件返回Null()
    {
        // Act
        var result = await _service.ReadResultAsync("/nonexistent/path/file.json");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task 文件路径包含时间戳和随机后缀()
    {
        // Arrange
        var response = new QueryResponse { Status = 0, Msg = "test" };

        // Act
        var filePath = await _service.SaveResultAsync(response);

        // Assert
        var fileName = Path.GetFileName(filePath);
        Assert.EndsWith(".json", fileName);
        Assert.True(fileName.Length > 20);
    }

    [Fact]
    public void 结果目录存在()
    {
        // Act
        var dir = _service.GetResultDirectory();

        // Assert
        Assert.True(Directory.Exists(dir));
        Assert.Contains("archery-cli", dir);
        Assert.EndsWith("results", dir);
    }
}
