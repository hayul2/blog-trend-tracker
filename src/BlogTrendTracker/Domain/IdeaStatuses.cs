namespace BlogTrendTracker.Domain;

/// <summary>글감 진행 상태: Idea(아이디어) → Drafting(작성중) → Published(발행완료).</summary>
public static class IdeaStatuses
{
    public const string Idea = "Idea";
    public const string Drafting = "Drafting";
    public const string Published = "Published";

    public static readonly string[] All = { Idea, Drafting, Published };

    public static bool IsValid(string? value)
    {
        return value != null && Array.IndexOf(All, value) >= 0;
    }

    /// <summary>대소문자를 구분하지 않고 정규화한다. 유효하지 않으면 null.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        foreach (var status in All)
        {
            if (status.Equals(trimmed, StringComparison.OrdinalIgnoreCase)) return status;
        }
        return null;
    }

    public static string ToKoreanLabel(string status)
    {
        return status switch
        {
            Idea => "아이디어",
            Drafting => "작성중",
            Published => "발행완료",
            _ => status
        };
    }
}
