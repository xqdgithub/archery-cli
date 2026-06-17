using Archery.Core.Result;
using Archery.Core.Models;
using Xunit;

namespace Archery.Core.Tests;

public class ResultServiceTests
{
    private readonly ResultService _service;

    public ResultServiceTests()
    {
        _service = new ResultService();
    }

    [Fact]
    public async Task 保存后可读取数据一致()
    {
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

        var filePath = await _service.SaveResultAsync(response);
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
        var result = await _service.ReadResultAsync("/nonexistent/path/file.json");
        Assert.Null(result);
    }

    [Fact]
    public async Task 文件路径包含时间戳和随机后缀()
    {
        var response = new QueryResponse { Status = 0, Msg = "test" };
        var filePath = await _service.SaveResultAsync(response);

        var fileName = Path.GetFileName(filePath);
        // 格式: yyyyMMdd_HHmmss_8位hex.json
        Assert.EndsWith(".json", fileName);
        Assert.True(fileName.Length > 20); // 至少有时间戳+后缀+扩展名
    }

    [Fact]
    public void 结果目录存在()
    {
        var dir = _service.GetResultDirectory();
        Assert.True(Directory.Exists(dir));
        Assert.Contains("archery-cli", dir);
        Assert.EndsWith("results", dir);
    }
}
