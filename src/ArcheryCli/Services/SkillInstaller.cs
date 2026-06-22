using ArcheryCli.Models;
using ArcheryCli.Utils;
using Archery.Core.QuickQuery;

namespace ArcheryCli.Services;

public class SkillInstaller
{
    public SkillInstallReport Install(string target, string workingDirectory, bool force, string? sourceDirectory = null)
    {
        var sourceDir = sourceDirectory ?? SkillPathHelper.FindSkillsSourceDirectory()
            ?? throw new DirectoryNotFoundException("找不到 skill 源目录，请确认 archery 安装完整（需包含 skills/ 目录）");

        if (!SkillPathHelper.IsValidSkillsSource(sourceDir))
            throw new DirectoryNotFoundException($"skill 源目录不完整: {sourceDir}");

        var platforms = SkillPathHelper.ParseTargets(target);
        var targetDirs = platforms
            .Select(p => SkillPathHelper.GetSkillsTargetDirectory(p, workingDirectory))
            .ToList();

        var quickQueryService = new QuickQueryService();
        var skillGenerator = new QuickQuerySkillGenerator { QuickQueryService = quickQueryService };

        var entries = new List<SkillInstallEntry>();
        foreach (var platform in platforms)
        {
            var targetSkillsDir = SkillPathHelper.GetSkillsTargetDirectory(platform, workingDirectory);
            Directory.CreateDirectory(targetSkillsDir);

            foreach (var skillName in SkillPathHelper.BundledSkillNames)
            {
                if (skillName == "archery-quick-query")
                {
                    entries.Add(InstallGeneratedQuickQuerySkill(
                        sourceDir, targetSkillsDir, platform, force, skillGenerator, quickQueryService));
                }
                else
                {
                    entries.Add(InstallOne(sourceDir, targetSkillsDir, platform, skillName, force));
                }
            }
        }

        return new SkillInstallReport
        {
            SourceDirectory = sourceDir,
            TargetDirectories = targetDirs,
            Entries = entries
        };
    }

    private static SkillInstallEntry InstallGeneratedQuickQuerySkill(
        string sourceDir,
        string targetSkillsDir,
        string platform,
        bool force,
        QuickQuerySkillGenerator generator,
        QuickQueryService quickQueryService)
    {
        const string skillName = "archery-quick-query";
        var destSkillDir = Path.Combine(targetSkillsDir, skillName);
        var queryCount = quickQueryService.Load().Queries.Count;

        try
        {
            if (Directory.Exists(destSkillDir))
            {
                if (!force)
                {
                    return new SkillInstallEntry
                    {
                        SkillName = skillName,
                        TargetPlatform = platform,
                        Action = SkillInstallAction.Skipped,
                        Message = "already exists, use --force to overwrite"
                    };
                }

                Directory.Delete(destSkillDir, recursive: true);
                generator.GenerateToDirectory(Path.Combine(sourceDir, skillName), destSkillDir);
                return new SkillInstallEntry
                {
                    SkillName = skillName,
                    TargetPlatform = platform,
                    Action = SkillInstallAction.Overwritten,
                    Message = $"generated, {queryCount} queries"
                };
            }

            generator.GenerateToDirectory(Path.Combine(sourceDir, skillName), destSkillDir);
            return new SkillInstallEntry
            {
                SkillName = skillName,
                TargetPlatform = platform,
                Action = SkillInstallAction.Installed,
                Message = $"generated, {queryCount} queries"
            };
        }
        catch (Exception ex)
        {
            return new SkillInstallEntry
            {
                SkillName = skillName,
                TargetPlatform = platform,
                Action = SkillInstallAction.Error,
                Message = ex.Message
            };
        }
    }

    private static SkillInstallEntry InstallOne(
        string sourceDir, string targetSkillsDir, string platform, string skillName, bool force)
    {
        var sourceSkillDir = Path.Combine(sourceDir, skillName);
        var destSkillDir = Path.Combine(targetSkillsDir, skillName);

        try
        {
            if (Directory.Exists(destSkillDir))
            {
                if (!force)
                {
                    return new SkillInstallEntry
                    {
                        SkillName = skillName,
                        TargetPlatform = platform,
                        Action = SkillInstallAction.Skipped,
                        Message = "already exists, use --force to overwrite"
                    };
                }

                Directory.Delete(destSkillDir, recursive: true);
                CopyDirectory(sourceSkillDir, destSkillDir);
                return new SkillInstallEntry
                {
                    SkillName = skillName,
                    TargetPlatform = platform,
                    Action = SkillInstallAction.Overwritten
                };
            }

            CopyDirectory(sourceSkillDir, destSkillDir);
            return new SkillInstallEntry
            {
                SkillName = skillName,
                TargetPlatform = platform,
                Action = SkillInstallAction.Installed
            };
        }
        catch (Exception ex)
        {
            return new SkillInstallEntry
            {
                SkillName = skillName,
                TargetPlatform = platform,
                Action = SkillInstallAction.Error,
                Message = ex.Message
            };
        }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(sourceDir))
            File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), overwrite: true);

        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            var dirName = Path.GetFileName(subDir);
            CopyDirectory(subDir, Path.Combine(destDir, dirName));
        }
    }
}
