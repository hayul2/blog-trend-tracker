namespace BlogTrendTracker.Contracts;

/// <summary>트렌드 항목 하나.</summary>
public record TrendItemDto(
    string Keyword,
    string Category,
    string? Traffic,
    string Source,
    string? NewsTitle,
    string? NewsUrl,
    string? NewsSource,
    int Rank);

/// <summary>인기검색어 조회/새로고침 응답.</summary>
public class TrendsResponseDto
{
    /// <summary>조회한 카테고리. 전체 조회면 "전체".</summary>
    public string Category { get; set; } = "전체";

    /// <summary>응답 전체 기준 출처: live(실시간 항목 1개 이상) 또는 sample.</summary>
    public string Source { get; set; } = "sample";

    public DateTime RefreshedAt { get; set; }

    public int Total { get; set; }

    public int LiveCount { get; set; }

    public int SampleCount { get; set; }

    /// <summary>수집 결과 안내 문구(실시간 성공/샘플 대체 사유).</summary>
    public string Message { get; set; } = string.Empty;

    public IReadOnlyList<TrendItemDto> Items { get; set; } = Array.Empty<TrendItemDto>();
}
