namespace Archery.Core.Config;

public class ArcheryConfig
{
    public string Host { get; set; } = "archery.rezen.work";
    public string Username { get; set; } = "";
    public string EncryptedPassword { get; set; } = "";
    public string DefaultInstance { get; set; } = "";
    public string DefaultDb { get; set; } = "";
    public string DisplayServiceUrl { get; set; } = "http://localhost:5100";
    public OutputMode DefaultOutputMode { get; set; } = OutputMode.Full;
}

public enum OutputMode
{
    Full,
    File,
    Display
}
