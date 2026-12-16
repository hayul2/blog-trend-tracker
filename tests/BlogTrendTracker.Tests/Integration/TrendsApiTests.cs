using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BlogTrendTracker.Contracts;
using BlogTrendTracker.Tests.Support;
using Xunit;

namespace BlogTrendTracker.Tests.Integration;

public class TrendsApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetTrends_FirstCall_FetchesLiveFeedAndReturnsJson()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/trends");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<TrendsResponseDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal("live", body!.Source);
        Assert.Equal("전체", body.Category);
        Assert.Equal(4, body.LiveCount);
        Assert.Equal(5, body.SampleCount);
        Assert.Equal(9, body.Total);
        Assert.Equal("마비노기 모바일", body.Items[0].Keyword);
        Assert.Equal(1, factory.Handler!.RequestCount);

        // 한글 JSON이 이스케이프되지 않고 그대로 내려온다.
        var raw = await response.Content.ReadAsStringAsync();
        Assert.Contains("마비노기 모바일", raw);
        Assert.DoesNotContain("\\u", raw);
    }

    [Fact]
    public async Task GetTrends_WithCategoryFilter_ReturnsFilteredItems()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var travel = await client.GetFromJsonAsync<TrendsResponseDto>(
            "/api/trends?category=" + Uri.EscapeDataString("여행·맛집"), JsonOptions);
        Assert.NotNull(travel);
        Assert.Equal("여행·맛집", travel!.Category);
        Assert.Equal("sample", travel.Source);
        Assert.Equal(5, travel.Total);
        Assert.All(travel.Items, i => Assert.Equal("여행·맛집", i.Category));

        var tech = await client.GetFromJsonAsync<TrendsResponseDto>(
            "/api/trends?category=" + Uri.EscapeDataString("IT·개발"), JsonOptions);
        Assert.Equal("live", tech!.Source);
        Assert.Single(tech.Items);
        Assert.Equal("마비노기 모바일", tech.Items[0].Keyword);
    }

    [Fact]
    public async Task GetTrends_InvalidCategory_Returns400WithKoreanMessage()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/trends?category=unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.Contains("카테고리", error!.Message);
    }

    [Fact]
    public async Task PostTrendsRefresh_ForcesNewFetch()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        await client.GetAsync("/api/trends");
        Assert.Equal(1, factory.Handler!.RequestCount);

        var response = await client.PostAsync("/api/trends/refresh", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TrendsResponseDto>(JsonOptions);
        Assert.Equal("live", body!.Source);
        Assert.Equal(2, factory.Handler.RequestCount);
        Assert.Equal(9, body.Total);
    }

    [Fact]
    public async Task GetTrends_LiveFeedUnavailable_ReturnsSampleFallbackWith200()
    {
        using var factory = new TestWebAppFactory(FakeHttpMessageHandler.Throwing(new HttpRequestException("offline")));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/trends");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TrendsResponseDto>(JsonOptions);
        Assert.Equal("sample", body!.Source);
        Assert.Equal(20, body.Total);
        Assert.Equal(0, body.LiveCount);
        Assert.Contains("실시간 트렌드 피드에 연결할 수 없어", body.Message);
        Assert.All(new[] { "여행·맛집", "IT·개발", "생활·재테크", "이슈" },
            cat => Assert.Equal(5, body.Items.Count(i => i.Category == cat)));
    }

    [Fact]
    public async Task PostTrendsRefresh_InvalidCategory_Returns400()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/api/trends/refresh?category=invalid", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
