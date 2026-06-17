namespace Archery.Core.Auth;

public static class ArcheryHttpClient
{
    // 使用自定义 Handler 禁用自动 Cookie 管理，使 Set-Cookie 响应头可以透传
    private static readonly HttpClientHandler Handler = new()
    {
        UseCookies = false,      // 关闭自动 Cookie 管理，Set-Cookie 不再被过滤
        AllowAutoRedirect = false // 防止重定向时丢失中间 Set-Cookie 头
    };

    private static readonly HttpClient SharedClient = new(Handler) { Timeout = TimeSpan.FromSeconds(30) };

    public static HttpClient Client => SharedClient;

    public static Dictionary<string, string> BuildHeaders(string baseUrl, string cookie, string? contentType = null)
    {
        var headers = new Dictionary<string, string>
        {
            ["Host"] = new Uri(baseUrl).Host,
            ["Origin"] = baseUrl,
            ["Referer"] = $"{baseUrl}/sqlquery/",
            ["Accept-Encoding"] = "gzip, deflate, br",
            ["Accept"] = "application/json, text/javascript, */*; q=0.01",
            ["Connection"] = "keep-alive",
            ["X-Csrftoken"] = GetCookieItem(cookie, "csrftoken"),
            ["X-Requested-With"] = "XMLHttpRequest",
            ["Cookie"] = cookie,
            ["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 Edg/120.0.0.0",
        };
        if (contentType is not null) headers["Content-Type"] = contentType;
        return headers;
    }

    public static string GetCookieItem(string cookie, string key)
    {
        if (string.IsNullOrEmpty(cookie)) return "";
        var parts = cookie.Split(';');
        var lowerKey = key.ToLowerInvariant();
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            var eq = trimmed.IndexOf('=');
            if (eq == -1) continue;
            if (trimmed[..eq].Trim().ToLowerInvariant() == lowerKey)
                return trimmed[(eq + 1)..].Trim();
        }
        return "";
    }

    public static string ToBaseUrl(string host)
    {
        var trimmed = host.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return trimmed.TrimEnd('/');
        return $"https://{trimmed}".TrimEnd('/');
    }
}
