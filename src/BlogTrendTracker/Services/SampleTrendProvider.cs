using BlogTrendTracker.Domain;

namespace BlogTrendTracker.Services;

/// <summary>카테고리별 샘플 트렌드 항목.</summary>
public record SampleTrend(string Keyword, string Category);

/// <summary>실시간 피드를 사용할 수 없을 때 쓰는 내장 샘플 트렌드 제공자.</summary>
public interface ISampleTrendProvider
{
    IReadOnlyList<SampleTrend> GetByCategory(string category);

    IReadOnlyList<SampleTrend> GetAll();
}

/// <summary>카테고리별 5개씩, 계절·시기와 무관하게 쓸 수 있는 샘플 키워드 모음.</summary>
public class SampleTrendProvider : ISampleTrendProvider
{
    private static readonly Dictionary<string, string[]> Samples = new()
    {
        [IdeaCategories.TravelFood] = new[]
        {
            "제주 겨울 여행 코스",
            "연말 호캉스 호텔 추천",
            "부산 해운대 맛집",
            "홈카페 레시피",
            "일본 소도시 여행"
        },
        [IdeaCategories.TechDev] = new[]
        {
            "C# 비동기 프로그래밍",
            "ASP.NET Core 포트폴리오",
            "GitHub Actions 입문",
            "AI 코딩 어시스턴트 비교",
            "SQLite vs PostgreSQL"
        },
        [IdeaCategories.LifeFinance] = new[]
        {
            "연말정산 환급금",
            "2027년 최저임금",
            "청년도약계좌 적금",
            "전기요금 절약 팁",
            "신용카드 포인트 활용"
        },
        [IdeaCategories.Issue] = new[]
        {
            "크리스마스 연휴",
            "연말 시상식 2026",
            "대설 특보",
            "프로야구 FA 시장",
            "2027학년도 정시"
        }
    };

    public IReadOnlyList<SampleTrend> GetByCategory(string category)
    {
        if (!Samples.TryGetValue(category, out var keywords)) return Array.Empty<SampleTrend>();
        return keywords.Select(k => new SampleTrend(k, category)).ToList();
    }

    public IReadOnlyList<SampleTrend> GetAll()
    {
        return IdeaCategories.AllCategories
            .SelectMany(GetByCategory)
            .ToList();
    }
}
