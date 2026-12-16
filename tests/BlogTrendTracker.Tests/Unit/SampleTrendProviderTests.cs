using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using Xunit;

namespace BlogTrendTracker.Tests.Unit;

public class SampleTrendProviderTests
{
    private readonly SampleTrendProvider _provider = new();

    [Fact]
    public void GetAll_ContainsAtLeastFiveSamplesForEveryCategory()
    {
        var all = _provider.GetAll();

        foreach (var category in IdeaCategories.AllCategories)
        {
            Assert.True(all.Count(s => s.Category == category) >= 5, $"{category} 샘플이 5개 미만");
        }
        Assert.Equal(all.Count, all.Select(s => s.Keyword).Distinct().Count());
        Assert.All(all, s => Assert.False(string.IsNullOrWhiteSpace(s.Keyword)));
        Assert.All(all, s => Assert.Contains(s.Category, IdeaCategories.AllCategories));
    }

    [Fact]
    public void GetByCategory_ReturnsOnlyThatCategory()
    {
        var samples = _provider.GetByCategory(IdeaCategories.TravelFood);

        Assert.Equal(5, samples.Count);
        Assert.All(samples, s => Assert.Equal(IdeaCategories.TravelFood, s.Category));
    }

    [Fact]
    public void GetByCategory_UnknownCategory_ReturnsEmpty()
    {
        Assert.Empty(_provider.GetByCategory("없는 카테고리"));
    }
}
