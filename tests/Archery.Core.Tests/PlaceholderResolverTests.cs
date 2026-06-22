using Archery.Core.QuickQuery;

namespace Archery.Core.Tests;

public class PlaceholderResolverTests
{
    [Fact]
    public void ExtractPlaceholders_去重并保持顺序()
    {
        // Arrange
        const string sql = "SELECT * FROM t WHERE a='{{code}}' AND b='{{id}}' AND c='{{code}}'";

        // Act
        var names = PlaceholderResolver.ExtractPlaceholders(sql);

        // Assert
        Assert.Equal(["code", "id"], names);
    }

    [Fact]
    public void Replace_替换所有占位符()
    {
        // Arrange
        const string sql = "SELECT * FROM t WHERE code='{{code}}'";

        // Act
        var result = PlaceholderResolver.Replace(sql, new Dictionary<string, string> { ["code"] = "HK023" });

        // Assert
        Assert.Equal("SELECT * FROM t WHERE code='HK023'", result);
    }

    [Fact]
    public void GetMissingPlaceholders_返回缺失变量()
    {
        // Arrange
        const string sql = "WHERE code='{{code}}' AND id={{id}}";

        // Act
        var missing = PlaceholderResolver.GetMissingPlaceholders(sql, new Dictionary<string, string> { ["code"] = "A" });

        // Assert
        Assert.Equal(["id"], missing);
    }
}
