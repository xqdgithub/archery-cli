using System.Text.Json;
using Archery.Core.Api;
using Archery.Core.Query;

namespace Archery.Core.Tests;

public class ArcheryResponseHelperTests
{
    [Fact]
    public void EnsureSuccess_StatusZero_DoesNotThrow()
    {
        // Arrange
        using var doc = JsonDocument.Parse("""{"status":0,"msg":"ok","data":["t1"]}""");
        var element = doc.RootElement;

        // Act & Assert
        var ex = Record.Exception(() => ArcheryResponseHelper.EnsureSuccess(element, "获取表列表"));
        Assert.Null(ex);
    }

    [Fact]
    public void EnsureSuccess_StatusNonZero_ThrowsWithMessage()
    {
        // Arrange
        using var doc = JsonDocument.Parse("""{"status":1,"msg":"表不存在"}""");
        var element = doc.RootElement;

        // Act
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ArcheryResponseHelper.EnsureSuccess(element, "获取表列表"));

        // Assert
        Assert.Contains("表不存在", ex.Message);
    }

    [Fact]
    public void ExtractDataStringList_ReturnsTableNames()
    {
        // Arrange
        using var doc = JsonDocument.Parse("""{"status":0,"data":["users","orders"]}""");
        var element = doc.RootElement;

        // Act
        var tables = ArcheryResponseHelper.ExtractDataStringList(element);

        // Assert
        Assert.Equal(["users", "orders"], tables);
    }

    [Fact]
    public void ExtractDataStringList_EmptyData_ReturnsEmptyList()
    {
        // Arrange
        using var doc = JsonDocument.Parse("""{"status":0,"data":[]}""");
        var element = doc.RootElement;

        // Act
        var tables = ArcheryResponseHelper.ExtractDataStringList(element);

        // Assert
        Assert.Empty(tables);
    }

    [Fact]
    public void ParseDescribeTableResponse_ParsesColumnMetadata()
    {
        // Arrange
        const string json = """
            {
              "status": 0,
              "msg": "ok",
              "data": {
                "column_list": ["Field", "Type", "Null", "Key"],
                "rows": [["id", "bigint(20)", "NO", "PRI"]],
                "query_time": "0.01",
                "affected_rows": 0
              }
            }
            """;

        // Act
        var result = QueryResultParser.Parse(json);

        // Assert
        Assert.True(QueryResultParser.IsSuccess(result));
        Assert.NotNull(result.Data);
        Assert.Equal(["Field", "Type", "Null", "Key"], result.Data!.ColumnList);
        Assert.Single(result.Data.Rows);
        Assert.Equal("id", result.Data.Rows[0][0]?.ToString());
    }
}
