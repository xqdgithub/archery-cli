namespace ArcheryCli.Utils;

public static class SkillPathHelper
{
    public static readonly string[] BundledSkillNames =
    [
        "archery-config",
        "archery-query",
        "archery-quick-query",
        "archery-alert",
        "archery-display",
        "archery-instance",
        "archery-table-schema",
        "archery-database-search",
        "archery-workflow",
        "archery-sql-audit"
    ];

    /// <summary>
    /// 查找 bundled skills 源目录。
    /// 搜索顺序: CLI 同目录/skills → 向上遍历开发目录/skills
    /// </summary>
    public static string? FindSkillsSourceDirectory()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var sameDirSkills = Path.Combine(baseDir, "skills");
        if (IsValidSkillsSource(sameDirSkills)) return sameDirSkills;

        var dir = baseDir;
        while (dir is not null)
        {
            var repoSkills = Path.Combine(dir, "skills");
            if (IsValidSkillsSource(repoSkills)) return repoSkills;

            var parent = Path.GetDirectoryName(dir);
            if (parent == dir) break;
            dir = parent;
        }

        return null;
    }

    public static bool IsValidSkillsSource(string path)
    {
        if (!Directory.Exists(path)) return false;
        foreach (var name in BundledSkillNames)
        {
            var skillDir = Path.Combine(path, name);
            if (!Directory.Exists(skillDir))
                return false;

            if (name == "archery-quick-query"
                && !File.Exists(Path.Combine(skillDir, "SKILL.md.template")))
                return false;
        }

        return true;
    }

    public static IReadOnlyList<string> ParseTargets(string target)
    {
        var parts = target.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) parts = ["all"];

        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in parts)
        {
            switch (part.ToLowerInvariant())
            {
                case "all":
                    result.Add("cursor");
                    result.Add("opencode");
                    result.Add("agents");
                    break;
                case "cursor":
                case "opencode":
                case "agents":
                    result.Add(part.ToLowerInvariant());
                    break;
                default:
                    throw new ArgumentException($"未知 target: {part}，可选: cursor, opencode, agents, all");
            }
        }

        return result.OrderBy(x => x).ToList();
    }

    public static string GetSkillsTargetDirectory(string platform, string workingDirectory)
        => platform switch
        {
            "cursor" => Path.Combine(workingDirectory, ".cursor", "skills"),
            "opencode" => Path.Combine(workingDirectory, ".opencode", "skills"),
            "agents" => Path.Combine(workingDirectory, ".agents", "skills"),
            _ => throw new ArgumentException($"未知 platform: {platform}")
        };
}
