namespace ArcheryCli.Models;

public enum SkillInstallAction
{
    Installed,
    Skipped,
    Overwritten,
    Error
}

public sealed class SkillInstallEntry
{
    public required string SkillName { get; init; }
    public required string TargetPlatform { get; init; }
    public required SkillInstallAction Action { get; init; }
    public string? Message { get; init; }
}

public sealed class SkillInstallReport
{
    public required string SourceDirectory { get; init; }
    public required IReadOnlyList<string> TargetDirectories { get; init; }
    public required IReadOnlyList<SkillInstallEntry> Entries { get; init; }

    public int InstalledCount => Entries.Count(e => e.Action == SkillInstallAction.Installed);
    public int SkippedCount => Entries.Count(e => e.Action == SkillInstallAction.Skipped);
    public int OverwrittenCount => Entries.Count(e => e.Action == SkillInstallAction.Overwritten);
    public int ErrorCount => Entries.Count(e => e.Action == SkillInstallAction.Error);
    public bool HasErrors => ErrorCount > 0;
}
