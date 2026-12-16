using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using Xunit;

namespace BlogTrendTracker.Tests.Unit;

public class TrendCategorizerTests
{
    private readonly TrendCategorizer _categorizer = new();

    [Theory]
    [InlineData("코스피 급등", IdeaCategories.LifeFinance)]
    [InlineData("연말정산 환급금", IdeaCategories.LifeFinance)]
    [InlineData("2027년 최저임금", IdeaCategories.LifeFinance)]
    [InlineData("비트코인 시세", IdeaCategories.LifeFinance)]
    [InlineData("제주 여행", IdeaCategories.TravelFood)]
    [InlineData("부산 해운대 맛집", IdeaCategories.TravelFood)]
    [InlineData("연말 호캉스 호텔", IdeaCategories.TravelFood)]
    [InlineData("마비노기 모바일", IdeaCategories.TechDev)]
    [InlineData("챗GPT 업데이트", IdeaCategories.TechDev)]
    [InlineData("갤럭시 신제품", IdeaCategories.TechDev)]
    [InlineData("임영웅 콘서트", IdeaCategories.Issue)]
    [InlineData("대설 특보", IdeaCategories.Issue)]
    [InlineData("", IdeaCategories.Issue)]
    public void Categorize_ClassifiesKeywordByHeuristic(string keyword, string expected)
    {
        Assert.Equal(expected, _categorizer.Categorize(keyword));
    }

    [Fact]
    public void Categorize_Null_ReturnsIssue()
    {
        Assert.Equal(IdeaCategories.Issue, _categorizer.Categorize(null));
    }

    [Fact]
    public void Categorize_FinanceTakesPriorityOverOtherCategories()
    {
        // "삼성전자 주가"는 IT 단어(삼성전자)와 재테크 단어(주가)를 모두 포함하지만 재테크로 분류한다.
        Assert.Equal(IdeaCategories.LifeFinance, _categorizer.Categorize("삼성전자 주가"));
    }
}
