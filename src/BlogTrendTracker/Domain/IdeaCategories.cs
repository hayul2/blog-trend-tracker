namespace BlogTrendTracker.Domain;

/// <summary>블로그 글감·트렌드에 사용하는 카테고리 정의.</summary>
public static class IdeaCategories
{
    public const string TravelFood = "여행·맛집";
    public const string TechDev = "IT·개발";
    public const string LifeFinance = "생활·재테크";
    public const string Issue = "이슈";

    /// <summary>전체 조회를 뜻하는 필터 값.</summary>
    public const string All = "전체";

    public static readonly string[] AllCategories = { TravelFood, TechDev, LifeFinance, Issue };

    public static bool IsValid(string? value)
    {
        return value != null && Array.IndexOf(AllCategories, value) >= 0;
    }

    /// <summary>앞뒤 공백을 제거하고 유효한 카테고리 문자열로 정규화한다. 유효하지 않으면 null.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return IsValid(trimmed) ? trimmed : null;
    }

    /// <summary>"전체", "all", 빈 값은 null(전체 조회)로, 유효한 카테고리는 그대로 돌려준다.</summary>
    public static bool TryNormalizeFilter(string? value, out string? category)
    {
        category = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        var trimmed = value.Trim();
        if (trimmed == All || trimmed.Equals("all", StringComparison.OrdinalIgnoreCase)) return true;
        if (IsValid(trimmed))
        {
            category = trimmed;
            return true;
        }
        return false;
    }
}
