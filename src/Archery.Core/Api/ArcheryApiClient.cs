using System.Net;
using System.Text;
using System.Text.Json;
using Archery.Core.Auth;

namespace Archery.Core.Api;

public class ArcheryApiClient
{
    private static readonly int[] RetryableStatusCodes = [429, 500, 502, 503, 504];
    private static readonly int[] RetryDelaysMs = [1000, 2000, 4000];

    private readonly ArcheryAuthService _authService;

    public ArcheryApiClient(ArcheryAuthService authService)
    {
        _authService = authService;
    }

    public async Task<JsonElement> GetJsonAsync(
        string endpoint,
        string username,
        string password,
        Dictionary<string, string>? queryParams = null,
        string? referer = null)
    {
        var url = BuildUrl(endpoint, queryParams);
        var wrapper = await _authService.ExecuteWithRetryAsync(async cookie =>
        {
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            ApplyHeaders(req, cookie, referer);
            var res = await SendWithTransientRetryAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            EnsureSuccess(res, body);
            return new JsonPayload(ParseJson(body));
        }, username, password);
        return wrapper.Element;
    }

    public async Task<JsonElement> PostJsonAsync(
        string endpoint,
        object data,
        string username,
        string password,
        string? referer = null)
    {
        var jsonBody = JsonSerializer.Serialize(data);
        var wrapper = await _authService.ExecuteWithRetryAsync(async cookie =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_authService.BaseUrl}{endpoint}")
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };
            ApplyHeaders(req, cookie, referer, "application/json");
            var res = await SendWithTransientRetryAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            EnsureSuccess(res, body);
            return new JsonPayload(ParseJson(body));
        }, username, password);
        return wrapper.Element;
    }

    public async Task<JsonElement> PostFormAsync(
        string endpoint,
        Dictionary<string, string> formData,
        string username,
        string password,
        string? referer = null)
    {
        var wrapper = await _authService.ExecuteWithRetryAsync(async cookie =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_authService.BaseUrl}{endpoint}")
            {
                Content = new FormUrlEncodedContent(formData)
            };
            ApplyHeaders(req, cookie, referer, "application/x-www-form-urlencoded");
            var res = await SendWithTransientRetryAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            EnsureSuccess(res, body);
            return new JsonPayload(ParseJson(body));
        }, username, password);
        return wrapper.Element;
    }

    public async Task<string> GetHtmlAsync(
        string endpoint,
        string username,
        string password,
        string? referer = null)
    {
        return await ExecuteWithRetryAsync(username, password, async cookie =>
        {
            var req = new HttpRequestMessage(HttpMethod.Get, $"{_authService.BaseUrl}{endpoint}");
            ApplyHeaders(req, cookie, referer, acceptHtml: true);
            var res = await SendWithTransientRetryAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            EnsureSuccess(res, body);
            return body;
        });
    }

    public static List<JsonElement> ExtractList(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
            return element.EnumerateArray().ToList();

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in new[] { "data", "results", "rows" })
            {
                if (element.TryGetProperty(key, out var arr) && arr.ValueKind == JsonValueKind.Array)
                    return arr.EnumerateArray().ToList();
            }
        }

        return [];
    }

    public static List<string> ExtractStringList(JsonElement element)
    {
        var items = ExtractList(element);
        if (items.Count > 0)
            return items.Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : e.ToString()).Where(s => !string.IsNullOrEmpty(s)).ToList();

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in new[] { "databases", "data" })
            {
                if (element.TryGetProperty(key, out var arr) && arr.ValueKind == JsonValueKind.Array)
                    return arr.EnumerateArray().Select(e => e.GetString() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToList();
            }
        }

        return [];
    }

    private async Task<T> ExecuteWithRetryAsync<T>(string username, string password, Func<string, Task<T>> action) where T : class
        => await _authService.ExecuteWithRetryAsync(action, username, password);

    private sealed class JsonPayload
    {
        public JsonPayload(JsonElement element) => Element = element;
        public JsonElement Element { get; }
    }

    private string BuildUrl(string endpoint, Dictionary<string, string>? queryParams)
    {
        if (queryParams is null || queryParams.Count == 0)
            return $"{_authService.BaseUrl}{endpoint}";

        var qs = string.Join("&", queryParams.Select(kv =>
            $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        return $"{_authService.BaseUrl}{endpoint}?{qs}";
    }

    private static void ApplyHeaders(HttpRequestMessage req, string cookie, string? referer, string? contentType = null, bool acceptHtml = false)
    {
        var baseUrl = req.RequestUri!.GetLeftPart(UriPartial.Authority);
        var headers = ArcheryHttpClient.BuildHeaders(baseUrl, cookie, contentType);
        if (acceptHtml)
            headers["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";

        foreach (var (key, value) in headers)
            req.Headers.TryAddWithoutValidation(key, value);

        if (!string.IsNullOrEmpty(referer))
            req.Headers.Referrer = new Uri(referer.StartsWith("http") ? referer : $"{baseUrl}{referer}");
    }

    private static async Task<HttpResponseMessage> SendWithTransientRetryAsync(HttpRequestMessage req)
    {
        Exception? lastEx = null;
        for (var attempt = 0; attempt <= RetryDelaysMs.Length; attempt++)
        {
            try
            {
                var res = await ArcheryHttpClient.Client.SendAsync(CloneRequest(req));
                if (attempt < RetryDelaysMs.Length && RetryableStatusCodes.Contains((int)res.StatusCode))
                {
                    await Task.Delay(RetryDelaysMs[attempt]);
                    continue;
                }
                return res;
            }
            catch (HttpRequestException ex)
            {
                lastEx = ex;
                if (attempt < RetryDelaysMs.Length)
                {
                    await Task.Delay(RetryDelaysMs[attempt]);
                    continue;
                }
                throw;
            }
        }

        throw lastEx ?? new HttpRequestException("请求失败");
    }

    private static HttpRequestMessage CloneRequest(HttpRequestMessage original)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri);
        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (original.Content is not null)
            clone.Content = original.Content;
        return clone;
    }

    private static void EnsureSuccess(HttpResponseMessage res, string body)
    {
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"Archery API 请求失败: {(int)res.StatusCode} {body}", null, res.StatusCode);
    }

    private static JsonElement ParseJson(string body)
    {
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.Clone();
    }
}
