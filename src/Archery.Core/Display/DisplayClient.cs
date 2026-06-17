using System.Text.Json;
using System.Text;
using System.Text.Encodings.Web;
using Archery.Core.Models;
using Microsoft.Extensions.Logging;

namespace Archery.Core.Display;

public class DisplayClient
{
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly ILogger<DisplayClient>? _logger;

    // 紧凑 + 中文不编码（HTTP 通信减少 token）
    private readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public DisplayClient() { }

    public DisplayClient(ILogger<DisplayClient> logger)
        => _logger = logger;

    public virtual async Task<RenderResult?> RenderAsync(string displayServiceUrl, RenderRequest request)
    {
        try
        {
            var json = JsonSerializer.Serialize(request, JsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var res = await _client.PostAsync(displayServiceUrl + "/api/render", content);
            if (!res.IsSuccessStatusCode)
            {
                _logger?.LogWarning("Display RenderAsync 返回非成功状态码: {StatusCode}, URL: {Url}", (int)res.StatusCode, displayServiceUrl);
                return null;
            }
            var body = await res.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<RenderResult>(body, JsonOptions);
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogWarning(ex, "Display 服务连接失败: {Url}", displayServiceUrl);
            return null;
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger?.LogWarning(ex, "Display 服务请求超时: {Url}", displayServiceUrl);
            return null;
        }
        catch (TaskCanceledException)
        {
            _logger?.LogWarning("Display 服务请求被取消: {Url}", displayServiceUrl);
            return null;
        }
        catch (JsonException ex)
        {
            _logger?.LogWarning(ex, "Display 响应 JSON 反序列化失败: {Url}", displayServiceUrl);
            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Display 服务未知错误: {Url}", displayServiceUrl);
            return null;
        }
    }

    public virtual async Task<RenderResult?> UpdateAsync(string displayServiceUrl, string sessionId, RenderRequest request)
    {
        try
        {
            var json = JsonSerializer.Serialize(request, JsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var res = await _client.PutAsync(displayServiceUrl + "/api/render/" + sessionId, content);
            if (!res.IsSuccessStatusCode)
            {
                _logger?.LogWarning("Display UpdateAsync 返回非成功状态码: {StatusCode}, SessionId: {SessionId}", (int)res.StatusCode, sessionId);
                return null;
            }
            var body = await res.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<RenderResult>(body, JsonOptions);
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogWarning(ex, "Display 服务连接失败 (Update): SessionId={SessionId}", sessionId);
            return null;
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger?.LogWarning(ex, "Display 服务请求超时 (Update): SessionId={SessionId}", sessionId);
            return null;
        }
        catch (TaskCanceledException)
        {
            _logger?.LogWarning("Display 服务请求被取消 (Update): SessionId={SessionId}", sessionId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger?.LogWarning(ex, "Display 响应 JSON 反序列化失败 (Update): SessionId={SessionId}", sessionId);
            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Display 服务未知错误 (Update): SessionId={SessionId}", sessionId);
            return null;
        }
    }
}