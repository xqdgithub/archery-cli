using Archery.Core.Api;
using Archery.Core.Config;
using Archery.Core.Instance;
using Archery.Core.Models;
using Archery.Core.Query;

namespace Archery.Core.Tests;

public class ArcheryHtmlParserTests
{
    private const string SampleHtml = """
        <select id="group_name">
          <option value="is-empty">请选择</option>
          <option value="TiDB" group-id="6">TiDB</option>
          <option value="MySQL" group-id="3">MySQL</option>
        </select>
        """;

    [Fact]
    public void ParseResourceGroups_ReturnsGroupNames()
    {
        // Arrange
        // Act
        var groups = ArcheryHtmlParser.ParseResourceGroups(SampleHtml);

        // Assert
        Assert.Contains("TiDB", groups);
        Assert.Contains("MySQL", groups);
    }

    [Fact]
    public void ParseGroupId_FindsMatchingGroup()
    {
        // Arrange
        // Act
        var groupId = ArcheryHtmlParser.ParseGroupId(SampleHtml, "TiDB");

        // Assert
        Assert.Equal(6, groupId);
    }
}

public class InstanceFilterHelperTests
{
    [Fact]
    public void ApplyFilter_IncludeList_TakesPrecedence()
    {
        // Arrange
        var config = new ArcheryConfig { InstanceIncludeList = ["A"] };
        var items = new[] { "A", "B", "C" };

        // Act
        var filtered = InstanceFilterHelper.ApplyFilter(items, x => x, config);

        // Assert
        Assert.Equal(["A"], filtered);
    }

    [Fact]
    public void ApplyFilter_ExcludeList_RemovesItems()
    {
        // Arrange
        var config = new ArcheryConfig { InstanceExcludeList = ["B"] };
        var items = new[] { "A", "B", "C" };

        // Act
        var filtered = InstanceFilterHelper.ApplyFilter(items, x => x, config);

        // Assert
        Assert.Equal(["A", "C"], filtered);
    }
}

public class InstanceTypeFilterTests
{
    [Fact]
    public void NormalizeDbTypeFilter_Empty_ReturnsMysql()
    {
        // Arrange
        // Act
        var result = InstanceTypeFilter.NormalizeDbTypeFilter(null);

        // Assert
        Assert.Equal("mysql", result);
    }

    [Fact]
    public void NormalizeDbTypeFilter_All_ReturnsNull()
    {
        // Arrange
        // Act
        var result = InstanceTypeFilter.NormalizeDbTypeFilter("all");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void NormalizeInstanceTypeFilter_RO_ReturnsSlave()
    {
        // Arrange
        // Act
        var result = InstanceTypeFilter.NormalizeInstanceTypeFilter("RO");

        // Assert
        Assert.Equal("slave", result);
    }

    [Fact]
    public void MatchesInstanceType_UsesStoredField_NotNameInference()
    {
        // Arrange
        var instance = new InstanceCatalogEntry
        {
            InstanceName = "OL_SET_PMS_RO",
            InstanceType = ""
        };

        // Act
        var matches = InstanceTypeFilter.MatchesInstanceType(instance, "slave");

        // Assert
        Assert.False(matches);
    }

    [Fact]
    public void MatchesDbType_EmptyDbType_MatchesMysqlDefault()
    {
        // Arrange
        var instance = new InstanceCatalogEntry { DbType = "" };

        // Act & Assert
        Assert.True(InstanceTypeFilter.MatchesDbType(instance, "mysql"));
        Assert.False(InstanceTypeFilter.MatchesDbType(instance, "tidb"));
    }

    [Fact]
    public void NormalizeCatalogEntry_FillsMissingMetadata()
    {
        // Arrange
        var instance = new InstanceCatalogEntry { InstanceName = "RZ_PMS_BSN_C1_RO" };

        // Act
        InstanceTypeFilter.NormalizeCatalogEntry(instance);

        // Assert
        Assert.Equal("mysql", instance.DbType);
        Assert.Equal("slave", instance.InstanceType);
    }

    [Fact]
    public void SearchDatabases_LegacyEmptyDbType_MatchesCorePattern()
    {
        // Arrange
        var catalog = new InstanceCatalog
        {
            Instances =
            [
                new InstanceCatalogEntry
                {
                    InstanceName = "RZ_PMS_BSN_C1_RO",
                    DbType = "",
                    InstanceType = "slave",
                    Databases = ["pms_core_101", "pms_core_102"]
                }
            ]
        };
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "core");

        // Assert
        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void MatchesDbType_FiltersByEngine()
    {
        // Arrange
        var mysql = new InstanceCatalogEntry { DbType = "mysql" };
        var tidb = new InstanceCatalogEntry { DbType = "tidb" };

        // Act & Assert
        Assert.True(InstanceTypeFilter.MatchesDbType(mysql, "mysql"));
        Assert.False(InstanceTypeFilter.MatchesDbType(tidb, "mysql"));
    }
}

public class InstanceCatalogServiceTests
{
    [Fact]
    public void ResolveInstance_UniqueMatch_ReturnsInstance()
    {
        // Arrange
        var catalog = new InstanceCatalog
        {
            DbIndex = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["devops_center"] = ["RZ_BJ_OPS_ADMIN"]
            }
        };
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var instance = service.ResolveInstance(catalog, "devops_center", null);

        // Assert
        Assert.Equal("RZ_BJ_OPS_ADMIN", instance);
    }

    [Fact]
    public void ResolveInstance_AmbiguousMatch_Throws()
    {
        // Arrange
        var catalog = new InstanceCatalog
        {
            DbIndex = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["shared_db"] = ["INST_A", "INST_B"]
            }
        };
        var service = new InstanceCatalogService(null!, null!);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => service.ResolveInstance(catalog, "shared_db", null));
    }

    [Fact]
    public void SearchDatabases_DefaultSlaveFilter_OnlySlaveInstances()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "devops");

        // Assert
        Assert.Single(results);
        Assert.Equal("devops_backup", results[0].Database);
        Assert.Equal("OL_SET_PMS_RO", results[0].InstanceName);
        Assert.Equal("slave", results[0].InstanceType);
    }

    [Fact]
    public void SearchDatabases_DbTypeAll_ReturnsAllMatchingRows()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "devops", instanceTypeFilter: "all");

        // Assert
        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void SearchDatabases_DbTypeMysql_ExcludesNonMysql()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        catalog.Instances.Add(new InstanceCatalogEntry
        {
            InstanceName = "TIDB_RO",
            DbType = "tidb",
            InstanceType = "slave",
            Databases = ["devops_tidb"]
        });
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "devops", instanceTypeFilter: "all");

        // Assert
        Assert.Equal(2, results.Count);
        Assert.DoesNotContain(results, r => r.InstanceName == "TIDB_RO");
    }

    [Fact]
    public void SearchDatabases_TypeMaster_OnlyMasterInstances()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "devops", instanceTypeFilter: "master");

        // Assert
        Assert.Single(results);
        Assert.Equal("devops_center", results[0].Database);
        Assert.Equal("RZ_BJ_OPS_ADMIN", results[0].InstanceName);
        Assert.Equal("master", results[0].InstanceType);
    }

    [Fact]
    public void SearchDatabases_EmptyInstanceType_DoesNotMatchSlaveFilter()
    {
        // Arrange
        var catalog = new InstanceCatalog
        {
            Instances =
            [
                new InstanceCatalogEntry
                {
                    InstanceName = "OL_SET_PMS_RO",
                    DbType = "mysql",
                    Databases = ["devops_backup"]
                }
            ]
        };
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "devops");

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void SearchDatabases_RegexMatch_ReturnsMatchingRows()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "^devops_center$", useRegex: true, instanceTypeFilter: "all");

        // Assert
        Assert.Single(results);
        Assert.Equal("devops_center", results[0].Database);
        Assert.Equal("RZ_BJ_OPS_ADMIN", results[0].InstanceName);
    }

    [Fact]
    public void SearchDatabases_InstanceFilter_LimitsScope()
    {
        // Arrange
        var catalog = CreateSampleCatalog();
        var service = new InstanceCatalogService(null!, null!);

        // Act
        var results = service.SearchDatabases(catalog, "order", instanceFilter: "OL_SET_PMS_RO");

        // Assert
        Assert.Single(results);
        Assert.Equal("OL_SET_PMS_RO", results[0].InstanceName);
    }

    private static InstanceCatalog CreateSampleCatalog()
        => new()
        {
            Instances =
            [
                new InstanceCatalogEntry
                {
                    InstanceName = "RZ_BJ_OPS_ADMIN",
                    DbType = "mysql",
                    InstanceType = "master",
                    Databases = ["devops_center", "monitor"]
                },
                new InstanceCatalogEntry
                {
                    InstanceName = "OL_SET_PMS_RO",
                    DbType = "mysql",
                    InstanceType = "slave",
                    Databases = ["pms_order", "devops_backup"]
                }
            ]
        };
}

public class SqlSafetyHelperTests
{
    [Fact]
    public void ValidateReadOnly_BlocksDelete()
    {
        // Arrange
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => SqlSafetyHelper.ValidateReadOnly("DELETE FROM users"));
    }

    [Fact]
    public void PrepareSql_AppendsLimitToSelect()
    {
        // Arrange
        // Act
        var sql = SqlSafetyHelper.PrepareSql("SELECT * FROM users", 50);

        // Assert
        Assert.Contains("LIMIT 50", sql);
    }
}
