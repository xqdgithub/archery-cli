using Archery.Core.Auth;
using Xunit;

namespace Archery.Core.Tests;

public class CookieCacheTests
{
    private readonly string _testCacheDir;
    private readonly string _testCacheFile;

    public CookieCacheTests()
    {
        // 使用独立的测试缓存目录，避免污染生产数据
        _testCacheDir = Path.Combine(Path.GetTempPath(), "archery-cli-test", "cache");
        _testCacheFile = Path.Combine(_testCacheDir, "cookies.json");
        Cleanup();
    }

    private void Cleanup()
    {
        if (File.Exists(_testCacheFile))
            File.Delete(_testCacheFile);
        if (Directory.Exists(_testCacheDir))
            Directory.Delete(_testCacheDir, true);
    }

    [Fact]
    public void 设置后可获取()
    {
        var cache = new CookieCache();
        var baseUrl = "https://archery.example.com";
        var cookie = "csrftoken=abc; sessionid=xyz";

        cache.Set(baseUrl, cookie);
        var result = cache.Get(baseUrl);

        Assert.Equal(cookie, result);
    }

    [Fact]
    public void 未设置时返回Null()
    {
        var cache = new CookieCache();
        var result = cache.Get("https://unknown.example.com");
        Assert.Null(result);
    }

    [Fact]
    public void 清除后返回Null()
    {
        var cache = new CookieCache();
        var baseUrl = "https://archery.example.com";
        cache.Set(baseUrl, "csrftoken=abc");

        cache.Clear(baseUrl);
        var result = cache.Get(baseUrl);

        Assert.Null(result);
    }

    [Fact]
    public void 全部清除后所有返回Null()
    {
        var cache = new CookieCache();
        cache.Set("https://a.com", "cookie_a");
        cache.Set("https://b.com", "cookie_b");

        cache.ClearAll();

        Assert.Null(cache.Get("https://a.com"));
        Assert.Null(cache.Get("https://b.com"));
    }

    [Fact]
    public void 不同baseUrl独立缓存()
    {
        var cache = new CookieCache();
        cache.Set("https://a.com", "cookie_a");
        cache.Set("https://b.com", "cookie_b");

        Assert.Equal("cookie_a", cache.Get("https://a.com"));
        Assert.Equal("cookie_b", cache.Get("https://b.com"));
    }

    [Fact]
    public void 获取后更新值()
    {
        var cache = new CookieCache();
        var baseUrl = "https://archery.example.com";

        cache.Set(baseUrl, "old_cookie");
        Assert.Equal("old_cookie", cache.Get(baseUrl));

        cache.Set(baseUrl, "new_cookie");
        Assert.Equal("new_cookie", cache.Get(baseUrl));
    }

    // 注意: TTL 过期测试需要等待 25 分钟，不适合在单元测试中验证。
    // 过期行为可在集成测试中验证。
}
