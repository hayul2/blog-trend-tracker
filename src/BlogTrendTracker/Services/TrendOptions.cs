namespace BlogTrendTracker.Services;

/// <summary>appsettings.json의 "Trends" 섹션 설정.</summary>
public class TrendOptions
{
    public const string SectionName = "Trends";

    /// <summary>Google Trends 기본 주소.</summary>
    public string BaseUrl { get; set; } = "https://trends.google.com/";

    /// <summary>실시간 인기검색어 RSS 경로(geo=KR).</summary>
    public string FeedPath { get; set; } = "trending/rss?geo=KR";

    /// <summary>저장된 트렌드를 재사용하는 시간(분). 이 시간이 지나면 자동으로 다시 수집한다.</summary>
    public int CacheMinutes { get; set; } = 30;

    /// <summary>실시간 피드 요청 제한 시간(초).</summary>
    public int TimeoutSeconds { get; set; } = 5;
}
