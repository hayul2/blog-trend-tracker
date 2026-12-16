using System.Net;
using System.Text;
using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using BlogTrendTracker.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace BlogTrendTracker.Tests.Unit;

public class TrendServiceTests
{
    private static TrendService CreateService(SqliteTestDb testDb, HttpMessageHandler handler, int cacheMinutes = 30)
    {
        var options = Options.Create(new TrendOptions
        {
            BaseUrl = "https://trends.google.com/",
            FeedPath = "trending/rss?geo=KR",
            CacheMinutes = cacheMinutes,
            TimeoutSeconds = 5
        });

        return new TrendService(
            testDb.CreateContext(),
            new SimpleHttpClientFactory(handler),
            new SampleTrendProvider(),
            new GoogleTrendsRssParser(),
            new TrendCategorizer(),
            options,
            NullLogger<TrendService>.Instance);
    }

    [Fact]
    public async Task GetTrendsAsync_NoStoredData_FetchesLiveFeedAndFillsMissingCategoriesWithSamples()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromXml(TestData.LiveRss);
        var service = CreateService(testDb, handler);

        var result = await service.GetTrendsAsync(null);

        Assert.Equal("live", result.Source);
        Assert.Equal("전체", result.Category);
        Assert.Equal(4, result.LiveCount);
        Assert.Equal(5, result.SampleCount); // 실시간 항목이 없는 여행·맛집 카테고리만 샘플 5개로 채운다.
        Assert.Equal(9, result.Total);
        Assert.Equal(9, result.Items.Count);
        Assert.Contains("실시간 인기검색어를 불러왔습니다", result.Message);
        Assert.Contains("샘플", result.Message);

        // 실시간 항목이 먼저, 피드 순서대로 온다.
        Assert.Equal("마비노기 모바일", result.Items[0].Keyword);
        Assert.Equal(IdeaCategories.TechDev, result.Items[0].Category);
        Assert.Equal("5000+", result.Items[0].Traffic);
        Assert.Equal("live", result.Items[0].Source);
        Assert.Equal("마비노기 모바일 정식 출시", result.Items[0].NewsTitle);
        Assert.Equal("https://news.example.com/1", result.Items[0].NewsUrl);
        Assert.Equal("예시뉴스", result.Items[0].NewsSource);
        Assert.Equal(1, result.Items[0].Rank);

        Assert.Equal("코스피 급등", result.Items[1].Keyword);
        Assert.Equal(IdeaCategories.LifeFinance, result.Items[1].Category);
        Assert.Equal("대설 특보", result.Items[2].Keyword);
        Assert.Equal(IdeaCategories.Issue, result.Items[2].Category);
        Assert.Equal("임영웅 콘서트", result.Items[3].Keyword);
        Assert.Equal(IdeaCategories.Issue, result.Items[3].Category);

        // 샘플 항목은 sample 출처로 표시된다.
        Assert.All(result.Items.Skip(4), item =>
        {
            Assert.Equal("sample", item.Source);
            Assert.Equal(IdeaCategories.TravelFood, item.Category);
            Assert.Null(item.Traffic);
        });
        Assert.Equal(Enumerable.Range(1, 9), result.Items.Select(i => i.Rank));

        // SQLite에 저장된다.
        using var verifyDb = testDb.CreateContext();
        var stored = await verifyDb.Trends.AsNoTracking().ToListAsync();
        Assert.Equal(9, stored.Count);
        Assert.Equal(4, stored.Count(t => t.Source == TrendSources.Live));
        Assert.Equal(1, handler.RequestCount);
        Assert.Equal("https://trends.google.com/trending/rss?geo=KR", handler.RequestedUris[0].ToString());
    }

    [Fact]
    public async Task GetTrendsAsync_CategoryFilter_ReturnsOnlyThatCategory()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromXml(TestData.LiveRss);
        var service = CreateService(testDb, handler);

        var travel = await service.GetTrendsAsync(IdeaCategories.TravelFood);
        Assert.Equal(IdeaCategories.TravelFood, travel.Category);
        Assert.Equal("sample", travel.Source);
        Assert.Equal(0, travel.LiveCount);
        Assert.Equal(5, travel.Total);
        Assert.All(travel.Items, item => Assert.Equal(IdeaCategories.TravelFood, item.Category));
        Assert.All(travel.Items, item => Assert.Equal("sample", item.Source));
        Assert.Contains("이 카테고리에는 실시간 인기검색어가 없어", travel.Message);
        Assert.Equal(Enumerable.Range(1, 5), travel.Items.Select(i => i.Rank));

        // 필터 조회는 캐시된 스냅샷을 사용하므로 HTTP를 다시 호출하지 않는다.
        var tech = await service.GetTrendsAsync(IdeaCategories.TechDev);
        Assert.Equal("live", tech.Source);
        Assert.Single(tech.Items);
        Assert.Equal("마비노기 모바일", tech.Items[0].Keyword);
        Assert.Equal(1, tech.Items[0].Rank);
        Assert.Equal(1, handler.RequestCount);

        var finance = await service.GetTrendsAsync("생활·재테크");
        Assert.Equal("live", finance.Source);
        Assert.Single(finance.Items);
        Assert.Equal("코스피 급등", finance.Items[0].Keyword);

        var issue = await service.GetTrendsAsync(IdeaCategories.Issue);
        Assert.Equal("live", issue.Source);
        Assert.Equal(2, issue.Total);
        Assert.All(issue.Items, item => Assert.Equal("live", item.Source));

        var all = await service.GetTrendsAsync("전체");
        Assert.Equal(9, all.Total);
    }

    [Fact]
    public async Task GetTrendsAsync_LiveFeedThrows_FallsBackToSamplesForAllCategories()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.Throwing(new HttpRequestException("network blocked"));
        var service = CreateService(testDb, handler);

        var result = await service.GetTrendsAsync(null);

        Assert.Equal("sample", result.Source);
        Assert.Equal(0, result.LiveCount);
        Assert.Equal(20, result.Total);
        Assert.Equal(20, result.SampleCount);
        Assert.All(result.Items, item => Assert.Equal("sample", item.Source));
        Assert.Contains("실시간 트렌드 피드에 연결할 수 없어", result.Message);
        foreach (var category in IdeaCategories.AllCategories)
        {
            Assert.Equal(5, result.Items.Count(i => i.Category == category));
        }
        Assert.Equal("제주 겨울 여행 코스", result.Items[0].Keyword); // 샘플 첫 항목(여행·맛집)

        var filtered = await service.GetTrendsAsync(IdeaCategories.TechDev);
        Assert.Equal("sample", filtered.Source);
        Assert.Equal(5, filtered.Total);
        Assert.All(filtered.Items, item => Assert.Equal(IdeaCategories.TechDev, item.Category));
    }

    [Fact]
    public async Task GetTrendsAsync_HttpErrorStatus_FallsBackToSamples()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromStatus(HttpStatusCode.ServiceUnavailable);
        var service = CreateService(testDb, handler);

        var result = await service.GetTrendsAsync(null);

        Assert.Equal("sample", result.Source);
        Assert.Equal(20, result.Total);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not xml")]
    public async Task GetTrendsAsync_EmptyOrBrokenFeed_FallsBackToSamples(string xml)
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromXml(xml);
        var service = CreateService(testDb, handler);

        var result = await service.GetTrendsAsync(null);

        Assert.Equal("sample", result.Source);
        Assert.Equal(20, result.Total);
    }

    [Fact]
    public async Task GetTrendsAsync_UsesStoredSnapshotWithinCacheWindow_AndRefreshesWhenForced()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromXml(TestData.LiveRss);
        var service = CreateService(testDb, handler, cacheMinutes: 30);

        var first = await service.GetTrendsAsync(null);
        var second = await service.GetTrendsAsync(null);
        var third = await service.GetTrendsAsync(IdeaCategories.Issue);

        Assert.Equal(1, handler.RequestCount);
        Assert.Equal(first.RefreshedAt, second.RefreshedAt);
        Assert.Equal(first.Total, second.Total);
        // 실시간 이슈 항목이 있으므로 이슈 카테고리에는 샘플을 채우지 않는다 → 2개
        Assert.Equal(2, third.Total);
        Assert.All(third.Items, item => Assert.Equal("live", item.Source));

        var refreshed = await service.RefreshAsync(null);
        Assert.Equal(2, handler.RequestCount);
        Assert.Equal(9, refreshed.Total);
    }

    [Fact]
    public async Task GetTrendsAsync_CacheMinutesZero_RefetchesEveryTime()
    {
        using var testDb = new SqliteTestDb();
        var handler = FakeHttpMessageHandler.FromXml(TestData.LiveRss);
        var service = CreateService(testDb, handler, cacheMinutes: 0);

        await service.GetTrendsAsync(null);
        await service.GetTrendsAsync(null);

        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task RefreshAsync_ReplacesPreviousSnapshot()
    {
        using var testDb = new SqliteTestDb();
        var call = 0;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            call++;
            var xml = call == 1 ? TestData.LiveRss : TestData.LiveRssSecondFeed;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(xml, Encoding.UTF8, "application/xml")
            };
        });
        var service = CreateService(testDb, handler);

        var first = await service.RefreshAsync(null);
        Assert.Contains(first.Items, i => i.Keyword == "마비노기 모바일");

        var second = await service.RefreshAsync(null);
        Assert.Equal("live", second.Source);
        Assert.Equal(1, second.LiveCount);
        Assert.Equal(15, second.SampleCount); // 실시간이 없는 3개 카테고리 × 5
        Assert.Equal(16, second.Total);
        Assert.Equal("엔비디아 실적 발표", second.Items[0].Keyword);
        Assert.Equal(IdeaCategories.TechDev, second.Items[0].Category);
        Assert.DoesNotContain(second.Items, i => i.Keyword == "마비노기 모바일");

        using var verifyDb = testDb.CreateContext();
        var stored = await verifyDb.Trends.AsNoTracking().ToListAsync();
        Assert.Equal(16, stored.Count);
        Assert.DoesNotContain(stored, t => t.Keyword == "마비노기 모바일");
        Assert.Contains(stored, t => t.Keyword == "엔비디아 실적 발표");
    }

    [Theory]
    [InlineData("없는카테고리")]
    [InlineData("travel")]
    public async Task GetTrendsAsync_InvalidCategory_ThrowsArgumentException(string category)
    {
        using var testDb = new SqliteTestDb();
        var service = CreateService(testDb, FakeHttpMessageHandler.FromXml(TestData.LiveRss));

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetTrendsAsync(category));
        await Assert.ThrowsAsync<ArgumentException>(() => service.RefreshAsync(category));
    }
}
