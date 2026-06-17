using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using ArcheryCli.Models;
using ArcheryCli.Services;

namespace ArcheryCli.Commands;

[Command("init", Description = "初始化 Agent Skills 到项目目录")]
public partial class InitCommand : ICommand
{
    [CommandOption("target", Description = "目标平台: cursor, opencode, agents, all（可逗号分隔）")]
    public string Target { get; set; } = "all";

    [CommandOption("force", Description = "强制覆盖已存在的 skill 目录")]
    public bool Force { get; set; }

    public async ValueTask ExecuteAsync(IConsole console)
    {
        var workingDirectory = Directory.GetCurrentDirectory();
        SkillInstallReport report;

        try
        {
            var installer = new SkillInstaller();
            report = installer.Install(Target, workingDirectory, Force);
        }
        catch (ArgumentException ex)
        {
            await console.Error.WriteLineAsync("错误: " + ex.Message);
            return;
        }
        catch (DirectoryNotFoundException ex)
        {
            await console.Error.WriteLineAsync("错误: " + ex.Message);
            return;
        }

        await console.Output.WriteLineAsync("Archery Skills Init");
        await console.Output.WriteLineAsync(new string('─', 41));
        await console.Output.WriteLineAsync("Source:  " + report.SourceDirectory);
        foreach (var targetDir in report.TargetDirectories)
            await console.Output.WriteLineAsync("Target:  " + targetDir);
        await console.Output.WriteLineAsync("");

        foreach (var entry in report.Entries)
        {
            var symbol = entry.Action switch
            {
                SkillInstallAction.Installed => "✓ installed",
                SkillInstallAction.Skipped => "⊘ skipped",
                SkillInstallAction.Overwritten => "↻ overwritten",
                SkillInstallAction.Error => "✗ error",
                _ => "?"
            };

            var line = $"  {symbol,-14} {entry.SkillName}";
            if (report.TargetDirectories.Count > 1)
                line += $" ({entry.TargetPlatform})";
            if (!string.IsNullOrEmpty(entry.Message))
                line += $"  ({entry.Message})";
            await console.Output.WriteLineAsync(line);
        }

        await console.Output.WriteLineAsync("");
        await console.Output.WriteLineAsync(
            $"Summary: {report.InstalledCount} installed, {report.SkippedCount} skipped, " +
            $"{report.OverwrittenCount} overwritten, {report.ErrorCount} errors");

        if (report.HasErrors)
            throw new CommandException("部分 skill 安装失败");
    }
}
