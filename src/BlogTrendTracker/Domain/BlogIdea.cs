namespace BlogTrendTracker.Domain;

/// <summary>블로그 글감 엔티티.</summary>
public class BlogIdea
{
    public int Id { get; set; }

    /// <summary>글감 제목(제목 후보 또는 작업 제목).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>카테고리(여행·맛집, IT·개발, 생활·재테크, 이슈).</summary>
    public string Category { get; set; } = IdeaCategories.Issue;

    /// <summary>진행 상태(Idea, Drafting, Published).</summary>
    public string Status { get; set; } = IdeaStatuses.Idea;

    /// <summary>인기검색어에서 저장한 경우 원본 키워드.</summary>
    public string? SourceKeyword { get; set; }

    /// <summary>자유 메모.</summary>
    public string? Notes { get; set; }

    /// <summary>발행된 글 URL.</summary>
    public string? PublishedUrl { get; set; }

    /// <summary>예상 제목 후보 목록을 JSON 배열 문자열로 저장.</summary>
    public string? TitleCandidatesJson { get; set; }

    /// <summary>마크다운 아웃라인 템플릿.</summary>
    public string? Outline { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? PublishedAt { get; set; }
}
