using System.Net;
using System.Text.Json;
using Archery.Core.Config;

namespace Archery.Core.Auth;

public class ArcheryAuthService
{
    private readonly CookieCache _cookieCache;
    private readonly ConfigService _configService;
    private string? _baseUrl;

    public ArcheryAuthService(CookieCache cookieCache, ConfigService configService)
    {
        _cookieCache = cookieCache;
        _configService = configService;
    }

    public string BaseUrl
    {
        get
        {
            if (_baseUrl is null)
                _baseUrl = ArcheryHttpClient.ToBaseUrl(_configService.Load().Host);
            return _baseUrl;
        }
    }

    public async Task<string> EnsureLoggedInAsync(string username, string password)
    {
        var baseUrl = BaseUrl; // 通过属性访问，确保延迟初始化
        var cached = _cookieCache.Get(baseUrl);
        if (cached is not null) return cached;

        var cookie = await LoginAsync(username, password);
        _cookieCache.Set(baseUrl, cookie);
        return cookie;
    }

    public async Task<string> LoginAsync(string username, string password)
    {
        var baseUrl = BaseUrl; // 通过属性访问，确保延迟初始化
        // Step 1: GET /login/ 获取 csrftoken
        var loginPageUrl = $"{baseUrl}/login/";
        var loginReq = new HttpRequestMessage(HttpMethod.Get, loginPageUrl);
        loginReq.Headers.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        loginReq.Headers.Add("User-Agent", ArcheryHttpClient.BuildHeaders(baseUrl, "").GetValueOrDefault("User-Agent", ""));
        var loginRes = await ArcheryHttpClient.Client.SendAsync(loginReq);
        var initialCookie = ExtractCookieFromResponse(loginRes, "csrftoken");
        if (string.IsNullOrEmpty(initialCookie))
            throw new InvalidOperationException("Archery 登录：GET /login/ 未返回 csrftoken");

        // Step 2: POST /authenticate/ 提交凭据
        var authUrl = $"{baseUrl}/authenticate/";
        var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = username,
            ["password"] = password
        });
        var authReq = new HttpRequestMessage(HttpMethod.Post, authUrl) { Content = body };
        var headers = ArcheryHttpClient.BuildHeaders(baseUrl, initialCookie, "application/x-www-form-urlencoded");
        foreach (var (key, value) in headers)
            authReq.Headers.TryAddWithoutValidation(key, value);
        authReq.Headers.Referrer = new Uri(loginPageUrl);
        var authRes = await ArcheryHttpClient.Client.SendAsync(authReq);

        if (!authRes.IsSuccessStatusCode)
        {
            var text = await authRes.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Archery 登录失败: {(int)authRes.StatusCode} {text}");
        }

        var csrfToken = ExtractCookieFromResponse(authRes, "csrftoken");
        var sessionId = ExtractCookieFromResponse(authRes, "sessionid");
        if (string.IsNullOrEmpty(csrfToken) && string.IsNullOrEmpty(sessionId))
        {
            var text = await authRes.Content.ReadAsStringAsync();
            throw new InvalidOperationException(FormatAuthFailure(authRes, text));
        }

        var parts = new List<string>();
        if (!string.IsNullOrEmpty(csrfToken)) parts.Add(csrfToken);
        if (!string.IsNullOrEmpty(sessionId)) parts.Add(sessionId);
        return string.Join("; ", parts);
    }

    public async Task<T> ExecuteWithRetryAsync<T>(Func<string, Task<T>> action, string username, string password) where T : class
    {
        var baseUrl = BaseUrl; // 通过属性访问，确保延迟初始化
        var cookie = await EnsureLoggedInAsync(username, password);
        try
        {
            return await action(cookie);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            _cookieCache.Clear(baseUrl);
            cookie = await EnsureLoggedInAsync(username, password);
            return await action(cookie);
        }
    }

    private static string FormatAuthFailure(HttpResponseMessage authRes, string responseText)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseText);
            if (doc.RootElement.TryGetProperty("msg", out var msg) && msg.ValueKind == JsonValueKind.String)
            {
                var message = msg.GetString();
                if (!string.IsNullOrWhiteSpace(message))
                    return $"Archery 登录失败: {message}";
            }
        }
        catch (JsonException) { }

        return $"Archery 登录：未从响应中解析到 Cookie: {(int)authRes.StatusCode} {responseText}";
    }

    private static string ExtractCookieFromResponse(HttpResponseMessage response, string cookieName)
    {
        var lowerName = cookieName.ToLowerInvariant();
        // UseCookies=false 后 Set-Cookie 头保留在 response.Headers 中
        if (response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            foreach (var value in values)
            {
                var segments = value.Split(';');
                foreach (var seg in segments)
                {
                    var trimmed = seg.Trim();
                    var eq = trimmed.IndexOf('=');
                    if (eq <= 0) continue;
                    var namePart = trimmed[..eq].Trim().ToLowerInvariant();
                    if (namePart == lowerName)
                        // 返回完整 "csrftoken=xxx" 或 "sessionid=yyy" 格式
                        return trimmed;
                }
            }
        }
        // 某些情况下 Set-Cookie 可能出现在 Content.Headers
        if (response.Content.Headers.TryGetValues("Set-Cookie", out var contentValues))
        {
            foreach (var value in contentValues)
            {
                var segments = value.Split(';');
                foreach (var seg in segments)
                {
                    var trimmed = seg.Trim();
                    var eq = trimmed.IndexOf('=');
                    if (eq <= 0) continue;
                    var namePart = trimmed[..eq].Trim().ToLowerInvariant();
                    if (namePart == lowerName)
                        return trimmed;
                }
            }
        }
        return "";
    }
}
