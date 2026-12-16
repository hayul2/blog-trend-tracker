using System.Net;
using System.Text.Json;
using BlogTrendTracker.Tests.Support;
using Xunit;

namespace BlogTrendTracker.Tests.Integration;

public class WebUiAndSwaggerTests
{
    [Fact]
    public async Task GetRoot_ReturnsDashboardHtml_WithNoExternalCdnDependencies()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("BlogTrendTracker", html);
        Assert.Contains("실시간 인기검색어", html);
        Assert.Contains("내 글감 보드", html);
        Assert.Contains("/styles.css", html);
        Assert.Contains("/app.js", html);
        Assert.Contains("lang=\"ko\"", html);
        Assert.Contains("name=\"viewport\"", html);

        // 외부 CDN·원격 폰트에 의존하지 않는다. (파비콘의 data:image/svg+xml 안 SVG 네임스페이스와 입력창 placeholder 예시 URL은 제외)
        var withoutFaviconDataUri = System.Text.RegularExpressions.Regex.Replace(html, "href=\"data:[^\"]*\"", "href=\"\"");
        Assert.DoesNotContain("src=\"http", withoutFaviconDataUri);
        Assert.DoesNotContain("href=\"http", withoutFaviconDataUri);
        foreach (var host in new[] { "fonts.googleapis", "fonts.gstatic", "cdnjs", "unpkg", "jsdelivr", "cdn." })
        {
            Assert.DoesNotContain(host, withoutFaviconDataUri, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task StaticAssets_AreServed()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var css = await client.GetAsync("/styles.css");
        var js = await client.GetAsync("/app.js");

        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
        Assert.Equal("text/css", css.Content.Headers.ContentType?.MediaType);
        var cssText = await css.Content.ReadAsStringAsync();
        Assert.Contains("--accent", cssText);
        Assert.Contains("@media", cssText);

        Assert.Equal(HttpStatusCode.OK, js.StatusCode);
        var jsType = js.Content.Headers.ContentType?.MediaType;
        Assert.True(jsType == "text/javascript" || jsType == "application/javascript", $"예상치 못한 JS Content-Type: {jsType}");
        var jsText = await js.Content.ReadAsStringAsync();
        Assert.Contains("/api/trends", jsText);
        Assert.Contains("/api/ideas", jsText);
        Assert.Contains("/api/ideas/stats", jsText);
        Assert.Contains("/api/ideas/templates", jsText);
        Assert.Contains("/api/ideas/export", jsText);
    }

    [Fact]
    public async Task SwaggerJson_IsServed_WithDocumentedEndpoints()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("BlogTrendTracker API", root.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());

        var paths = root.GetProperty("paths");
        foreach (var path in new[]
                 {
                     "/api/trends",
                     "/api/trends/refresh",
                     "/api/ideas",
                     "/api/ideas/stats",
                     "/api/ideas/templates",
                     "/api/ideas/export",
                     "/api/ideas/{id}",
                     "/api/ideas/{id}/markdown"
                 })
        {
            Assert.True(paths.TryGetProperty(path, out _), $"Swagger 문서에 {path} 경로가 없습니다.");
        }

        // 주요 HTTP 메서드가 문서화되어 있다.
        Assert.True(paths.GetProperty("/api/trends").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/trends/refresh").TryGetProperty("post", out _));
        var ideasPath = paths.GetProperty("/api/ideas");
        Assert.True(ideasPath.TryGetProperty("get", out _));
        Assert.True(ideasPath.TryGetProperty("post", out _));
        var ideaById = paths.GetProperty("/api/ideas/{id}");
        Assert.True(ideaById.TryGetProperty("get", out _));
        Assert.True(ideaById.TryGetProperty("put", out _));
        Assert.True(ideaById.TryGetProperty("patch", out _));
        Assert.True(ideaById.TryGetProperty("delete", out _));
    }

    [Fact]
    public async Task SwaggerUi_IndexPage_IsServed()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("swagger", html, StringComparison.OrdinalIgnoreCase);
    }
}
