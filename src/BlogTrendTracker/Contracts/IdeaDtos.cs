namespace BlogTrendTracker.Contracts;

/// <summary>글감 응답.</summary>
public record IdeaDto(
    int Id,
    string Title,
    string Category,
    string Status,
    string StatusLabel,
    string? SourceKeyword,
    string? Notes,
    string? PublishedUrl,
    IReadOnlyList<string> TitleCandidates,
    string? Outline,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? PublishedAt);

/// <summary>글감 목록 응답.</summary>
public record IdeaListDto(int Total, IReadOnlyList<IdeaDto> Items);

/// <summary>글감 통계.</summary>
public record IdeaStatsDto(
    int Total,
    int IdeaCount,
    int DraftingCount,
    int PublishedCount,
    IReadOnlyDictionary<string, int> ByCategory,
    double PublishedRate);

/// <summary>직접 글감 등록 요청.</summary>
public class CreateIdeaRequest
{
    /// <summary>글감 제목 (필수, 200자 이하).</summary>
    public string? Title { get; set; }

    /// <summary>카테고리. 생략 시 "이슈".</summary>
    public string? Category { get; set; }

    /// <summary>상태(Idea/Drafting/Published). 생략 시 Idea.</summary>
    public string? Status { get; set; }

    /// <summary>원본 키워드(트렌드에서 저장한 경우).</summary>
    public string? SourceKeyword { get; set; }

    public string? Notes { get; set; }

    public string? PublishedUrl { get; set; }

    /// <summary>제목 후보·아웃라인 템플릿 자동 생성 여부(기본 true).</summary>
    public bool? GenerateTemplate { get; set; }

    /// <summary>직접 지정할 제목 후보(선택). 제공하면 자동 생성 대신 사용.</summary>
    public List<string>? TitleCandidates { get; set; }

    /// <summary>직접 지정할 아웃라인(선택). 제공하면 자동 생성 대신 사용.</summary>
    public string? Outline { get; set; }
}

/// <summary>글감 전체 수정(PUT) 요청.</summary>
public class UpdateIdeaRequest
{
    public string? Title { get; set; }

    public string? Category { get; set; }

    public string? Status { get; set; }

    public string? SourceKeyword { get; set; }

    public string? Notes { get; set; }

    public string? PublishedUrl { get; set; }

    /// <summary>true면 현재 키워드/제목으로 제목 후보·아웃라인을 다시 생성.</summary>
    public bool RegenerateTemplate { get; set; }
}

/// <summary>글감 부분 수정(PATCH) 요청. null이 아닌 필드만 반영된다.</summary>
public class PatchIdeaRequest
{
    public string? Title { get; set; }

    public string? Category { get; set; }

    public string? Status { get; set; }

    public string? SourceKeyword { get; set; }

    public string? Notes { get; set; }

    public string? PublishedUrl { get; set; }

    public bool RegenerateTemplate { get; set; }
}

/// <summary>템플릿 미리보기 요청.</summary>
public class IdeaTemplateRequest
{
    public string? Keyword { get; set; }

    public string? Category { get; set; }
}

/// <summary>제목 후보·아웃라인 템플릿.</summary>
public record IdeaTemplateDto(IReadOnlyList<string> TitleCandidates, string Outline);

/// <summary>오류 응답.</summary>
public record ErrorResponse(string Message);
