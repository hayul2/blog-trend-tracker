namespace BlogTrendTracker.Tests.Support;

public static class TestData
{
    /// <summary>Google Trends KR RSS와 같은 구조(ht 네임스페이스 + news_item)의 테스트 피드.</summary>
    public const string LiveRss = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss xmlns:atom="http://www.w3.org/2005/Atom" xmlns:ht="https://trends.google.com/trending/rss" version="2.0">
          <channel>
            <title>Daily Search Trends</title>
            <item>
              <title>마비노기 모바일</title>
              <ht:approx_traffic>5000+</ht:approx_traffic>
              <link>https://trends.google.com/trending/rss?geo=KR</link>
              <pubDate>Tue, 15 Dec 2026 21:50:00 -0800</pubDate>
              <ht:news_item>
                <ht:news_item_title>마비노기 모바일 정식 출시</ht:news_item_title>
                <ht:news_item_url>https://news.example.com/1</ht:news_item_url>
                <ht:news_item_source>예시뉴스</ht:news_item_source>
              </ht:news_item>
            </item>
            <item>
              <title>코스피 급등</title>
              <ht:approx_traffic>2000+</ht:approx_traffic>
              <ht:news_item>
                <ht:news_item_title>코스피 장중 상승</ht:news_item_title>
                <ht:news_item_url>https://news.example.com/2</ht:news_item_url>
                <ht:news_item_source>경제일보</ht:news_item_source>
              </ht:news_item>
            </item>
            <item>
              <title>대설 특보</title>
              <ht:approx_traffic>1000+</ht:approx_traffic>
            </item>
            <item>
              <title>임영웅 콘서트</title>
              <ht:approx_traffic>500+</ht:approx_traffic>
              <ht:news_item>
                <ht:news_item_title>임영웅 콘서트 티켓 오픈</ht:news_item_title>
                <ht:news_item_url>javascript:alert(1)</ht:news_item_url>
                <ht:news_item_source>연예뉴스</ht:news_item_source>
              </ht:news_item>
            </item>
            <item>
              <title>마비노기 모바일</title>
              <ht:approx_traffic>100+</ht:approx_traffic>
            </item>
            <item>
              <title></title>
            </item>
          </channel>
        </rss>
        """;

    public const string LiveRssSecondFeed = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0">
          <channel>
            <item>
              <title>엔비디아 실적 발표</title>
              <approx_traffic>3000+</approx_traffic>
            </item>
          </channel>
        </rss>
        """;

    public const string EmptyRss = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"><channel><title>빈 피드</title></channel></rss>
        """;
}
