using Archery.Core.Models;
using Archery.Core.Query;
using Xunit;

namespace Archery.Core.Tests;

public class QueryResultParserTests
{
    [Fact]
    public void 解析正常响应()
    {
        var json = /*lang=json,strict*/
            """
            {
                "status": 0,
                "msg": "ok",
                "data": {
                    "full_sql": "SELECT 1",
                    "is_execute": true,
                    "column_list": ["id", "name"],
                    "rows": [[1, "test"]],
                    "affected_rows": 1,
                    "query_time": 0.011,
                    "status": "ok"
                }
            }
            """;

        var result = QueryResultParser.Parse(json);
        Assert.Equal(0, result.Status);
        Assert.Equal("ok", result.Msg);
        Assert.Equal("SELECT 1", result.Data?.FullSql);
        Assert.True(result.Data?.IsExecute);
        Assert.Equal(2, result.Data?.ColumnList.Count);
        Assert.Equal(1, result.Data?.AffectedRows);
    }

    [Fact]
    public void 解析空结果集()
    {
        var json = /*lang=json,strict*/
            """
            {
                "status": 0,
                "msg": "ok",
                "data": {
                    "full_sql": "SELECT * FROM empty_table",
                    "column_list": ["id"],
                    "rows": [],
                    "affected_rows": 0,
                    "query_time": 0.005
                }
            }
            """;

        var result = QueryResultParser.Parse(json);
        Assert.Equal(0, result.Data?.Rows.Count);
        Assert.Equal(0, result.Data?.AffectedRows);
    }

    [Fact]
    public void IsSuccess检查()
    {
        var success = new QueryResponse { Status = 0 };
        var failure = new QueryResponse { Status = 1 };

        Assert.True(QueryResultParser.IsSuccess(success));
        Assert.False(QueryResultParser.IsSuccess(failure));
    }

    [Fact]
    public void 解析NullJson抛出异常()
    {
        Assert.Throws<InvalidOperationException>(() => QueryResultParser.Parse("null"));
    }
}
