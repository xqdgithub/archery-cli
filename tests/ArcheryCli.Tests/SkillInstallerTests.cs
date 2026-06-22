using ArcheryCli.Models;
using ArcheryCli.Services;
using ArcheryCli.Utils;

namespace ArcheryCli.Tests;

public class SkillInstallerTests : IDisposable
{
    private readonly string _root;
    private readonly string _sourceDir;
    private readonly string _workDir;
    private readonly string _storePath;
    private readonly SkillInstaller _installer = new();

    public SkillInstallerTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "archery-cli-test", Guid.NewGuid().ToString("N"));
        _sourceDir = Path.Combine(_root, "source", "skills");
        _workDir = Path.Combine(_root, "work");
        _storePath = Path.Combine(_root, ".config", "archery-cli", "quick-queries.json");
        CreateMinimalSkillsSource(_sourceDir);
        Directory.CreateDirectory(Path.GetDirectoryName(_storePath)!);
        File.WriteAllText(_storePath, """{"version":1,"queries":{}}""");
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("USERPROFILE", null);
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Install_NewDirectory_InstallsAllSkills()
    {
        // Arrange
        Directory.CreateDirectory(_workDir);
        Environment.SetEnvironmentVariable("USERPROFILE", _root);

        try
        {
            // Act
            var report = _installer.Install("cursor", _workDir, force: false, sourceDirectory: _sourceDir);

            // Assert
            Assert.Equal(10, report.InstalledCount);
            Assert.Equal(0, report.SkippedCount);
            Assert.True(File.Exists(Path.Combine(_workDir, ".cursor", "skills", "archery-query", "SKILL.md")));
            var generatedSkill = File.ReadAllText(Path.Combine(_workDir, ".cursor", "skills", "archery-quick-query", "SKILL.md"));
            Assert.Contains("pms-hotel-db", generatedSkill);
            Assert.True(File.Exists(Path.Combine(_workDir, ".cursor", "skills", "archery-quick-query", "reference", "catalog.md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("USERPROFILE", null);
        }
    }

    [Fact]
    public void Install_ExistingDirectoryWithoutForce_SkipsAll()
    {
        // Arrange
        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        try
        {
            _installer.Install("cursor", _workDir, force: false, sourceDirectory: _sourceDir);

            // Act
            var report = _installer.Install("cursor", _workDir, force: false, sourceDirectory: _sourceDir);

            // Assert
            Assert.Equal(0, report.InstalledCount);
            Assert.Equal(10, report.SkippedCount);
        }
        finally
        {
            Environment.SetEnvironmentVariable("USERPROFILE", null);
        }
    }

    [Fact]
    public void Install_ExistingDirectoryWithForce_OverwritesAll()
    {
        // Arrange
        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        try
        {
            _installer.Install("cursor", _workDir, force: false, sourceDirectory: _sourceDir);
            File.WriteAllText(Path.Combine(_workDir, ".cursor", "skills", "archery-query", "SKILL.md"), "old");

            // Act
            var report = _installer.Install("cursor", _workDir, force: true, sourceDirectory: _sourceDir);

            // Assert
            Assert.Equal(0, report.InstalledCount);
            Assert.Equal(10, report.OverwrittenCount);
            Assert.Contains("archery-query", File.ReadAllText(Path.Combine(_workDir, ".cursor", "skills", "archery-query", "SKILL.md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("USERPROFILE", null);
        }
    }

    [Fact]
    public void Install_TargetCursor_OnlyWritesCursorDirectory()
    {
        // Arrange
        Directory.CreateDirectory(_workDir);
        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        try
        {
            // Act
            var report = _installer.Install("cursor", _workDir, force: false, sourceDirectory: _sourceDir);

            // Assert
            Assert.True(Directory.Exists(Path.Combine(_workDir, ".cursor", "skills", "archery-config")));
            Assert.False(Directory.Exists(Path.Combine(_workDir, ".opencode")));
            Assert.Single(report.TargetDirectories);
        }
        finally
        {
            Environment.SetEnvironmentVariable("USERPROFILE", null);
        }
    }

    [Fact]
    public void Install_TargetAll_WritesThreePlatforms()
    {
        // Arrange
        Directory.CreateDirectory(_workDir);
        Environment.SetEnvironmentVariable("USERPROFILE", _root);
        try
        {
            // Act
            var report = _installer.Install("all", _workDir, force: false, sourceDirectory: _sourceDir);

            // Assert
            Assert.Equal(3, report.TargetDirectories.Count);
            Assert.True(Directory.Exists(Path.Combine(_workDir, ".cursor", "skills", "archery-alert")));
            Assert.True(Directory.Exists(Path.Combine(_workDir, ".opencode", "skills", "archery-alert")));
            Assert.True(Directory.Exists(Path.Combine(_workDir, ".agents", "skills", "archery-alert")));
            Assert.Equal(30, report.InstalledCount);
        }
        finally
        {
            Environment.SetEnvironmentVariable("USERPROFILE", null);
        }
    }

    [Fact]
    public void Install_IncompleteSource_Throws()
    {
        // Arrange
        var badSource = Path.Combine(_root, "bad-skills");
        Directory.CreateDirectory(Path.Combine(badSource, "archery-config"));

        // Act & Assert
        Assert.Throws<DirectoryNotFoundException>(() =>
            _installer.Install("cursor", _workDir, force: false, sourceDirectory: badSource));
    }

    [Fact]
    public void ParseTargets_UnknownTarget_Throws()
    {
        Assert.Throws<ArgumentException>(() => SkillPathHelper.ParseTargets("unknown"));
    }

    private static void CreateMinimalSkillsSource(string sourceDir)
    {
        foreach (var name in SkillPathHelper.BundledSkillNames)
        {
            var skillDir = Path.Combine(sourceDir, name);
            Directory.CreateDirectory(skillDir);

            if (name == "archery-quick-query")
            {
                File.WriteAllText(Path.Combine(skillDir, "SKILL.md.template"), "# {{QUERY_COUNT}} {{QUERY_NAMES}}");
                Directory.CreateDirectory(Path.Combine(skillDir, "reference"));
                File.WriteAllText(Path.Combine(skillDir, "reference", "catalog.md.template"), "{{CATALOG_BODY}}");
                continue;
            }

            File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), $"# {name}\n");
        }
    }
}
