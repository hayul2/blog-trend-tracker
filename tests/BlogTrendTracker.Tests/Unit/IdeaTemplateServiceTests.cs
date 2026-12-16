using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using Xunit;

namespace BlogTrendTracker.Tests.Unit;

public class IdeaTemplateServiceTests
{
    private readonly IdeaTemplateService _service = new();

    [Theory]
    [InlineData(IdeaCategories.TravelFood, "예약·교통·준비물 체크리스트")]
    [InlineData(IdeaCategories.TechDev, "단계별 구현 / 코드 예제")]
    [InlineData(IdeaCategories.LifeFinance, "신청·실천 순서와 주의사항")]
    [InlineData(IdeaCategories.Issue, "배경과 영향: 왜 중요한가")]
    public void Generate_EachCategory_ReturnsFiveDistinctTitlesAndCategoryOutline(string category, string expectedSection)
    {
        var keyword = "테스트 키워드";

        var template = _service.Generate(keyword, category);

        Assert.Equal(5, template.TitleCandidates.Count);
        Assert.Equal(5, template.TitleCandidates.Distinct().Count());
        Assert.All(template.TitleCandidates, title => Assert.Contains(keyword, title));
        Assert.Contains($"# {keyword}", template.Outline);
        Assert.Contains(category, template.Outline);
        Assert.Contains(expectedSection, template.Outline);
        Assert.Contains("## 6. 마무리", template.Outline);
    }

    [Fact]
    public void Generate_UnknownCategory_FallsBackToIssueTemplate()
    {
        var template = _service.Generate("연말 시상식", "알 수 없는 카테고리");

        Assert.Contains("타임라인", template.Outline);
        Assert.Contains(IdeaCategories.Issue, template.Outline);
    }

    [Fact]
    public void Generate_BlankKeyword_UsesFallbackTopic()
    {
        var template = _service.Generate("   ", IdeaCategories.TechDev);

        Assert.Equal(5, template.TitleCandidates.Count);
        Assert.Contains("주제", template.Outline);
    }

    [Fact]
    public void Generate_VeryLongKeyword_TruncatesKeywordInsideTemplates()
    {
        var keyword = new string('가', 120);

        var template = _service.Generate(keyword, IdeaCategories.LifeFinance);

        Assert.All(template.TitleCandidates, title => Assert.True(title.Length <= 70));
        Assert.All(template.TitleCandidates, title => Assert.Contains(new string('가', 40), title));
    }
}
