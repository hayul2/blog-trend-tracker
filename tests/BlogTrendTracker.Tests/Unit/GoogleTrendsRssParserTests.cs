using BlogTrendTracker.Services;
using BlogTrendTracker.Tests.Support;
using Xunit;

namespace BlogTrendTracker.Tests.Unit;

public class GoogleTrendsRssParserTests
{
    private readonly GoogleTrendsRssParser _parser = new();

    [Fact]
    public void Parse_ValidGoogleTrendsFeed_ReturnsKeywordsWithTrafficAndNews()
    {
        var items = _parser.Parse(TestData.LiveRss);

        // 중복 키워드(마비노기 모바일)와 빈 제목은 제외한다.
        Assert.Equal(4, items.Count);
        Assert.Equal(new[] { "마비노기 모바일", "코스피 급등", "대설 특보", "임영웅 콘서트" }, items.Select(i => i.Keyword));

        var first = items[0];
        Assert.Equal("5000+", first.Traffic);
        Assert.Equal("마비노기 모바일 정식 출시", first.NewsTitle);
        Assert.Equal("https://news.example.com/1", first.NewsUrl);
        Assert.Equal("예시뉴스", first.NewsSource);
    }

    [Fact]
    public void Parse_SkipsNewsItemsWithNonHttpUrl()
    {
        var items = _parser.Parse(TestData.LiveRss);

        var third = items[3];
        Assert.Equal("임영웅 콘서트", third.Keyword);
        Assert.Equal("임영웅 콘서트 티켓 오픈", third.NewsTitle);
        Assert.Null(third.NewsUrl); // javascript: URL은 버린다.
    }

    [Fact]
    public void Parse_WorksWithoutNamespacePrefix()
    {
        var items = _parser.Parse(TestData.LiveRssSecondFeed);

        var item = Assert.Single(items);
        Assert.Equal("엔비디아 실적 발표", item.Keyword);
        Assert.Equal("3000+", item.Traffic);
        Assert.Null(item.NewsTitle);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not xml at all")]
    [InlineData("<rss><broken>")]
    public void Parse_InvalidOrEmptyInput_ReturnsEmptyList(string? xml)
    {
        var items = _parser.Parse(xml);

        Assert.Empty(items);
    }

    [Fact]
    public void Parse_FeedWithoutItems_ReturnsEmptyList()
    {
        var items = _parser.Parse(TestData.EmptyRss);

        Assert.Empty(items);
    }
}
