using Archery.Core.QuickQuery;
using ArcheryCli.Services;

namespace ArcheryCli.Tests;

public class QuickQuerySkillGeneratorTests : IDisposable
{
    private readonly string _root;
    private readonly string _templateDir;
    private readonly string _destDir;
    private readonly string _storePath;

    public QuickQuerySkillGeneratorTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "archery-cli-test", Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        _templateDir = Path.Combine(_root, "templates", "archery-quick-query");
        _destDir = Path.Combine(_root, "dest");
        _storePath = Path.Combine(_root, ".config", "archery-cli", "quick-queries.json");

        Directory.CreateDirectory(Path.Combine(_templateDir, "reference"));
        File.WriteAllText(Path.Combine(_templateDir, "SKILL.md.template"), "count={{QUERY_COUNT}} names={{QUERY_NAMES}} at={{GENERATED_AT}}");
        File.WriteAllText(Path.Combine(_templateDir, "reference", "catalog.md.template"), "count={{QUERY_COUNT}} body={{CATALOG_BODY}}");
        File.WriteAllText(Path.Combine(_templateDir, "reference", "commands.md"), "# commands");
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("USERPROFILE", null);
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void GenerateToDirectory_空库生成空catalog说明()
    {
        // Arrange
        var generator = CreateGenerator(new QuickQueryStore());

        // Act
        generator.GenerateToDirectory(_templateDir, _destDir);

        // Assert
        var skill = File.ReadAllText(Path.Combine(_destDir, "SKILL.md"));
        Assert.Contains("count=0", skill);
        var catalog = File.ReadAllText(Path.Combine(_destDir, "reference", "catalog.md"));
        Assert.Contains("当前无快捷查询", catalog);
        Assert.True(File.Exists(Path.Combine(_destDir, "reference", "commands.md")));
    }

    [Fact]
    public void GenerateToDirectory_多条目写入名称和SQL预览()
    {
        // Arrange
        var store = new QuickQueryStore();
        store.Queries["hk023"] = new QuickQueryEntry
        {
            Name = "hk023",
            Description = "HK023",
            InstanceName = "INST",
            DbName = "db1",
            SqlContent = "SELECT * FROM t WHERE code='{{code}}'"
        };
        var generator = CreateGenerator(store);

        // Act
        generator.GenerateToDirectory(_templateDir, _destDir);

        // Assert
        var catalog = File.ReadAllText(Path.Combine(_destDir, "reference", "catalog.md"));
        Assert.Contains("hk023", catalog);
        Assert.Contains("{{code}}", catalog);
        Assert.Contains("archery quick-query hk023", catalog);
    }

    private QuickQuerySkillGenerator CreateGenerator(QuickQueryStore store)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_storePath)!);
        File.WriteAllText(_storePath, System.Text.Json.JsonSerializer.Serialize(store));
        var service = new TestQuickQueryService(_storePath);
        return new QuickQuerySkillGenerator { QuickQueryService = service };
    }

    private sealed class TestQuickQueryService(string storePath) : QuickQueryService
    {
        public override string GetStoreFilePath() => storePath;

        public override QuickQueryStore Load()
        {
            if (!File.Exists(storePath))
                return new QuickQueryStore();
            var json = File.ReadAllText(storePath);
            return System.Text.Json.JsonSerializer.Deserialize<QuickQueryStore>(json,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new QuickQueryStore();
        }
    }
}
