namespace Archery.Core.Paths;

public static class ArcheryPaths
{
    private const string AppName = "archery-cli";

    private static string GetUserHomeDirectory()
    {
        var profile = Environment.GetEnvironmentVariable("USERPROFILE");
        if (!string.IsNullOrWhiteSpace(profile))
            return profile;

        profile = Environment.GetEnvironmentVariable("HOME");
        if (!string.IsNullOrWhiteSpace(profile))
            return profile;

        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    public static string GetConfigDirectory()
    {
        var configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrWhiteSpace(configHome))
            configHome = Path.Combine(GetUserHomeDirectory(), ".config");

        return Path.Combine(configHome, AppName);
    }

    public static string GetDataDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var appData = Environment.GetEnvironmentVariable("APPDATA");
            if (!string.IsNullOrWhiteSpace(appData))
                return Path.Combine(appData, AppName);

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
        }

        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrWhiteSpace(dataHome))
            dataHome = Path.Combine(GetUserHomeDirectory(), ".local", "share");

        return Path.Combine(dataHome, AppName);
    }

    public static string EnsureDirectory(string path)
    {
        if (!Directory.Exists(path))
            Directory.CreateDirectory(path);

        return path;
    }

    public static string GetConfigFilePath(string fileName)
        => Path.Combine(EnsureDirectory(GetConfigDirectory()), fileName);

    public static string GetDataFilePath(params string[] segments)
    {
        var path = GetDataDirectory();
        foreach (var segment in segments)
            path = Path.Combine(path, segment);

        EnsureDirectory(Path.GetDirectoryName(path)!);
        return path;
    }
}
