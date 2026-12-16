namespace BlogTrendTracker.Domain;

/// <summary>수집된 인기검색어(트렌드) 항목. 새로고침할 때마다 최신 스냅샷으로 교체된다.</summary>
public class TrendEntry
{
    public int Id { get; set; }

    public string Keyword { get; set; } = string.Empty;

    public string Category { get; set; } = IdeaCategories.Issue;

    /// <summary>예상 검색량 라벨(예: "1000+"). 샘플 항목은 null.</summary>
    public string? TrafficLabel { get; set; }

    public string? NewsTitle { get; set; }

    public string? NewsUrl { get; set; }

    public string? NewsSource { get; set; }

    /// <summary>출처: "live" 또는 "sample".</summary>
    public string Source { get; set; } = TrendSources.Sample;

    /// <summary>정렬 순서(실시간 피드 순서, 샘플은 카테고리별 뒤쪽 순번).</summary>
    public int Position { get; set; }

    public DateTime FetchedAt { get; set; }
}
