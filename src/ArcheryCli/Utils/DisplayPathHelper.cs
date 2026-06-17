namespace ArcheryCli.Utils;

/// <summary>
/// 查找 ArcheryDisplay 可执行文件路径的共享工具方法
/// </summary>
public static class DisplayPathHelper
{
    /// <summary>
    /// 查找已发布的 ArcheryDisplay 可执行文件
    /// 搜索顺序: CLI 同目录 → 同目录下 publish 子目录 → 向上遍历开发目录
    /// </summary>
    public static string? FindDisplayExecutable()
    {
        var exeName = OperatingSystem.IsWindows() ? "archery-display.exe" : "archery-display";

        // 1. CLI 可执行文件同目录（最常见的部署方式）
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var sameDirExe = Path.Combine(baseDir, exeName);
        if (File.Exists(sameDirExe)) return sameDirExe;

        // 2. 同目录下的 publish 子目录
        var publishExe = Path.Combine(baseDir, "publish", exeName);
        if (File.Exists(publishExe)) return publishExe;

        // 3. 向上遍历查找发布输出目录（开发环境）
        var dir = baseDir;
        while (dir is not null)
        {
            var releasePublishDir = Path.Combine(dir, "src", "ArcheryDisplay", "bin", "Release", "net10.0", "publish");
            var releasedExe = Path.Combine(releasePublishDir, exeName);
            if (File.Exists(releasedExe)) return releasedExe;

            var debugPublishDir = Path.Combine(dir, "src", "ArcheryDisplay", "bin", "Debug", "net10.0", "publish");
            var debugExe = Path.Combine(debugPublishDir, exeName);
            if (File.Exists(debugExe)) return debugExe;

            var parent = Path.GetDirectoryName(dir);
            if (parent == dir) break;
            dir = parent;
        }

        return null;
    }
}