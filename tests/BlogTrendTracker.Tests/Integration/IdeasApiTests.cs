using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BlogTrendTracker.Contracts;
using BlogTrendTracker.Domain;
using BlogTrendTracker.Tests.Support;
using Xunit;

namespace BlogTrendTracker.Tests.Integration;

public class IdeasApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static async Task<IdeaDto> CreateIdeaAsync(HttpClient client, object request)
    {
        var response = await client.PostAsJsonAsync("/api/ideas", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.NotNull(dto);
        return dto!;
    }

    [Fact]
    public async Task GetIdeas_Empty_ReturnsEmptyListAndZeroStats()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas", JsonOptions);
        var stats = await client.GetFromJsonAsync<IdeaStatsDto>("/api/ideas/stats", JsonOptions);

        Assert.Equal(0, list!.Total);
        Assert.Empty(list.Items);
        Assert.Equal(0, stats!.Total);
        Assert.Equal(0, stats.PublishedRate);
        Assert.Equal(4, stats.ByCategory.Count);
        Assert.All(stats.ByCategory.Values, v => Assert.Equal(0, v));
    }

    [Fact]
    public async Task CreateIdea_WithKeyword_GeneratesTemplateAndPersists()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/ideas", new
        {
            title = "제주 겨울 여행 코스",
            category = "여행·맛집",
            sourceKeyword = "제주 겨울 여행",
            notes = "11월~2월 한정 코스 정리",
            generateTemplate = true
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.Equal("제주 겨울 여행 코스", created.Title);
        Assert.Equal("여행·맛집", created.Category);
        Assert.Equal("Idea", created.Status);
        Assert.Equal("아이디어", created.StatusLabel);
        Assert.Equal("제주 겨울 여행", created.SourceKeyword);
        Assert.Equal("11월~2월 한정 코스 정리", created.Notes);
        Assert.Null(created.PublishedAt);
        Assert.Equal(5, created.TitleCandidates.Count);
        Assert.Contains("제주 겨울 여행", created.TitleCandidates[0]);
        Assert.Contains("# 제주 겨울 여행", created.Outline);
        Assert.Contains("예약·교통·준비물 체크리스트", created.Outline);
        Assert.EndsWith($"/api/ideas/{created.Id}", response.Headers.Location?.ToString());

        var fetched = await client.GetFromJsonAsync<IdeaDto>($"/api/ideas/{created.Id}", JsonOptions);
        Assert.Equal(created.Title, fetched!.Title);
        Assert.Equal(5, fetched.TitleCandidates.Count);
    }

    [Fact]
    public async Task CreateIdea_WithoutTemplate_LeavesTemplateEmpty()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var created = await CreateIdeaAsync(client, new
        {
            title = "직접 적는 글감",
            category = "IT·개발",
            generateTemplate = false
        });

        Assert.Empty(created.TitleCandidates);
        Assert.Null(created.Outline);
    }

    [Fact]
    public async Task CreateIdea_CustomTemplateAndPublishedStatus_AreRespected()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var created = await CreateIdeaAsync(client, new
        {
            title = "이미 발행한 글",
            category = "생활·재테크",
            status = "Published",
            publishedUrl = "https://blog.example.com/already",
            titleCandidates = new[] { "후보 A", "후보 B", "후보 A", " " },
            outline = "## 직접 쓴 아웃라인"
        });

        Assert.Equal("Published", created.Status);
        Assert.NotNull(created.PublishedAt);
        Assert.Equal(new[] { "후보 A", "후보 B" }, created.TitleCandidates);
        Assert.Equal("## 직접 쓴 아웃라인", created.Outline);
        Assert.Equal("https://blog.example.com/already", created.PublishedUrl);
    }

    [Fact]
    public async Task CreateIdea_DefaultsCategoryAndStatus_WhenOmitted()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var created = await CreateIdeaAsync(client, new { title = "제목만 있는 글감" });

        Assert.Equal(IdeaCategories.Issue, created.Category);
        Assert.Equal(IdeaStatuses.Idea, created.Status);
        Assert.Equal(5, created.TitleCandidates.Count);
        Assert.Contains("# 제목만 있는 글감", created.Outline);
    }

    [Theory]
    [InlineData("", "이슈", "Idea", null, "제목")]
    [InlineData("   ", "이슈", "Idea", null, "제목")]
    [InlineData("제목", "없는카테고리", "Idea", null, "카테고리")]
    [InlineData("제목", "이슈", "Done", null, "상태")]
    [InlineData("제목", "이슈", "Idea", "not-a-url", "발행 URL")]
    [InlineData("제목", "이슈", "Idea", "ftp://example.com/file", "발행 URL")]
    public async Task CreateIdea_InvalidInput_Returns400(string title, string category, string status, string? url, string expectedMessagePart)
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/ideas", new
        {
            title,
            category,
            status,
            publishedUrl = url
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.Contains(expectedMessagePart, error!.Message);
    }

    [Fact]
    public async Task GetIdeaById_Missing_Returns404()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/ideas/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.Equal("글감을 찾을 수 없습니다.", error!.Message);
    }

    [Fact]
    public async Task UpdateIdea_Put_ChangesFieldsAndRegeneratesTemplate()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        var created = await CreateIdeaAsync(client, new { title = "처음 제목", category = "이슈", sourceKeyword = "임영웅 콘서트" });

        var response = await client.PutAsJsonAsync($"/api/ideas/{created.Id}", new
        {
            title = "C# 비동기 완전 정복",
            category = "IT·개발",
            status = "Drafting",
            sourceKeyword = "C# 비동기 프로그래밍",
            notes = "예제 코드 포함",
            publishedUrl = "https://blog.example.com/async",
            regenerateTemplate = true
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.Equal("C# 비동기 완전 정복", updated!.Title);
        Assert.Equal("IT·개발", updated.Category);
        Assert.Equal("Drafting", updated.Status);
        Assert.Equal("작성중", updated.StatusLabel);
        Assert.Equal("예제 코드 포함", updated.Notes);
        Assert.Equal("https://blog.example.com/async", updated.PublishedUrl);
        Assert.Contains("C# 비동기 프로그래밍", updated.TitleCandidates[0]);
        Assert.Contains("단계별 구현 / 코드 예제", updated.Outline);
        Assert.Null(updated.PublishedAt);
        Assert.True(updated.UpdatedAt >= updated.CreatedAt);
    }

    [Fact]
    public async Task UpdateIdea_Put_MissingId_Returns404_AndInvalidBody_Returns400()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var missing = await client.PutAsJsonAsync("/api/ideas/999", new { title = "x", category = "이슈", status = "Idea" }, JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var created = await CreateIdeaAsync(client, new { title = "제목" });
        var invalid = await client.PutAsJsonAsync($"/api/ideas/{created.Id}", new { title = "", category = "이슈", status = "Idea" }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task PatchIdea_StatusTransitions_ManagePublishedAt()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        var created = await CreateIdeaAsync(client, new { title = "상태 변경 테스트" });

        var drafting = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { status = "Drafting" }, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, drafting.StatusCode);
        var draftingDto = await drafting.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.Equal("Drafting", draftingDto!.Status);
        Assert.Null(draftingDto.PublishedAt);

        var published = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { status = "Published" }, JsonOptions);
        var publishedDto = await published.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.Equal("Published", publishedDto!.Status);
        Assert.NotNull(publishedDto.PublishedAt);

        // 발행 상태에서 다른 필드만 수정해도 발행 시각은 유지된다.
        var notesOnly = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { notes = "메모 추가" }, JsonOptions);
        var notesDto = await notesOnly.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.Equal(publishedDto.PublishedAt, notesDto!.PublishedAt);
        Assert.Equal("메모 추가", notesDto.Notes);

        // 발행 상태를 되돌리면 발행 시각이 지워진다.
        var back = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { status = "Idea" }, JsonOptions);
        var backDto = await back.Content.ReadFromJsonAsync<IdeaDto>(JsonOptions);
        Assert.Equal("Idea", backDto!.Status);
        Assert.Null(backDto.PublishedAt);
    }

    [Fact]
    public async Task PatchIdea_InvalidRequests_ReturnProperStatus()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        var created = await CreateIdeaAsync(client, new { title = "패치 테스트" });

        var badStatus = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { status = "Unknown" }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);

        var empty = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        var emptyError = await empty.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        Assert.Contains("변경할 내용이 없습니다", emptyError!.Message);

        var badUrl = await client.PatchAsJsonAsync($"/api/ideas/{created.Id}", new { publishedUrl = "javascript:alert(1)" }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, badUrl.StatusCode);

        var missing = await client.PatchAsJsonAsync("/api/ideas/9999", new { status = "Drafting" }, JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DeleteIdea_RemovesIdeaAndReturns404Afterward()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        var created = await CreateIdeaAsync(client, new { title = "삭제할 글감" });

        var deleted = await client.DeleteAsync($"/api/ideas/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var fetched = await client.GetAsync($"/api/ideas/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);

        var deletedAgain = await client.DeleteAsync($"/api/ideas/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, deletedAgain.StatusCode);
    }

    [Fact]
    public async Task GetIdeas_FiltersByStatusCategoryAndSearch_AndSorts()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var a = await CreateIdeaAsync(client, new { title = "가나다 제주 여행", category = "여행·맛집", status = "Idea", notes = "맛집 리스트" });
        var b = await CreateIdeaAsync(client, new { title = "라마바 C# 정리", category = "IT·개발", status = "Drafting", sourceKeyword = "C# 비동기" });
        var c = await CreateIdeaAsync(client, new { title = "사아자 연말정산", category = "생활·재테크", status = "Published", publishedUrl = "https://blog.example.com/1" });
        var d = await CreateIdeaAsync(client, new { title = "차카타 이슈 정리", category = "이슈", status = "Idea", notes = "제주 여행 관련 메모" });

        var drafting = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?status=Drafting", JsonOptions);
        Assert.Equal(new[] { b.Id }, drafting!.Items.Select(i => i.Id));

        var travel = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?category=" + Uri.EscapeDataString("여행·맛집"), JsonOptions);
        Assert.Equal(new[] { a.Id }, travel!.Items.Select(i => i.Id));

        var published = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?status=Published", JsonOptions);
        Assert.Equal(new[] { c.Id }, published!.Items.Select(i => i.Id));

        // 검색: 제목 + 메모 + 원본 키워드에서 찾는다.
        var search = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?q=" + Uri.EscapeDataString("제주 여행"), JsonOptions);
        Assert.Equal(2, search!.Total);
        Assert.Contains(search.Items, i => i.Id == a.Id);
        Assert.Contains(search.Items, i => i.Id == d.Id);

        var searchKeyword = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?q=" + Uri.EscapeDataString("C# 비동기"), JsonOptions);
        Assert.Equal(new[] { b.Id }, searchKeyword!.Items.Select(i => i.Id));

        // 복합 필터
        var ideaAndTravel = await client.GetFromJsonAsync<IdeaListDto>(
            "/api/ideas?status=Idea&category=" + Uri.EscapeDataString("여행·맛집"), JsonOptions);
        Assert.Equal(new[] { a.Id }, ideaAndTravel!.Items.Select(i => i.Id));

        // 정렬
        var newest = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas", JsonOptions);
        Assert.Equal(d.Id, newest!.Items[0].Id);
        var oldest = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?sort=oldest", JsonOptions);
        Assert.Equal(a.Id, oldest!.Items[0].Id);
        var byTitle = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas?sort=title", JsonOptions);
        Assert.Equal(4, byTitle!.Total);
    }

    [Fact]
    public async Task GetIdeas_InvalidFilterValues_Return400()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var badStatus = await client.GetAsync("/api/ideas?status=Done");
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);

        var badCategory = await client.GetAsync("/api/ideas?category=nope");
        Assert.Equal(HttpStatusCode.BadRequest, badCategory.StatusCode);

        var badSortIgnored = await client.GetAsync("/api/ideas?sort=whatever");
        Assert.Equal(HttpStatusCode.OK, badSortIgnored.StatusCode);
    }

    [Fact]
    public async Task GetStats_ReturnsCountsByStatusAndCategory()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        await CreateIdeaAsync(client, new { title = "1", category = "여행·맛집", status = "Idea" });
        await CreateIdeaAsync(client, new { title = "2", category = "여행·맛집", status = "Drafting" });
        await CreateIdeaAsync(client, new { title = "3", category = "IT·개발", status = "Published" });
        await CreateIdeaAsync(client, new { title = "4", category = "IT·개발", status = "Published" });

        var stats = await client.GetFromJsonAsync<IdeaStatsDto>("/api/ideas/stats", JsonOptions);

        Assert.Equal(4, stats!.Total);
        Assert.Equal(1, stats.IdeaCount);
        Assert.Equal(1, stats.DraftingCount);
        Assert.Equal(2, stats.PublishedCount);
        Assert.Equal(2, stats.ByCategory["여행·맛집"]);
        Assert.Equal(2, stats.ByCategory["IT·개발"]);
        Assert.Equal(0, stats.ByCategory["생활·재테크"]);
        Assert.Equal(0, stats.ByCategory["이슈"]);
        Assert.Equal(50.0, stats.PublishedRate);
    }

    [Fact]
    public async Task PreviewTemplate_ReturnsCandidatesAndOutline_AndValidatesInput()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/ideas/templates", new { keyword = "연말정산", category = "생활·재테크" }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var template = await response.Content.ReadFromJsonAsync<IdeaTemplateDto>(JsonOptions);
        Assert.Equal(5, template!.TitleCandidates.Count);
        Assert.All(template.TitleCandidates, t => Assert.Contains("연말정산", t));
        Assert.Contains("신청·실천 순서와 주의사항", template.Outline);

        var missingKeyword = await client.PostAsJsonAsync("/api/ideas/templates", new { keyword = " ", category = "이슈" }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, missingKeyword.StatusCode);

        var badCategory = await client.PostAsJsonAsync("/api/ideas/templates", new { keyword = "키워드", category = "nope" }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, badCategory.StatusCode);
    }

    [Fact]
    public async Task Markdown_SingleIdea_AndCollectionExport()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();
        var first = await CreateIdeaAsync(client, new
        {
            title = "제주 겨울 여행 코스",
            category = "여행·맛집",
            sourceKeyword = "제주 겨울 여행",
            notes = "2박 3일 추천",
            status = "Drafting"
        });
        var second = await CreateIdeaAsync(client, new
        {
            title = "C# 비동기 정리",
            category = "IT·개발",
            status = "Published",
            publishedUrl = "https://blog.example.com/async"
        });

        // 단건 마크다운 (복사용)
        var single = await client.GetAsync($"/api/ideas/{first.Id}/markdown");
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal("text/markdown", single.Content.Headers.ContentType?.MediaType);
        var singleText = await single.Content.ReadAsStringAsync();
        Assert.Contains("# 제주 겨울 여행 코스", singleText);
        Assert.Contains("- **카테고리**: 여행·맛집", singleText);
        Assert.Contains("- **상태**: 작성중 (Drafting)", singleText);
        Assert.Contains("- **원본 키워드**: 제주 겨울 여행", singleText);
        Assert.Contains("2박 3일 추천", singleText);
        Assert.Contains("## 예상 제목 후보", singleText);
        Assert.Contains("## 아웃라인", singleText);

        // 전체 내보내기
        var export = await client.GetAsync("/api/ideas/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("text/markdown", export.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", export.Content.Headers.ContentDisposition?.DispositionType);
        var exportText = await export.Content.ReadAsStringAsync();
        Assert.Contains("# 블로그 글감 내보내기", exportText);
        Assert.Contains("총 2건", exportText);
        Assert.Contains("# 제주 겨울 여행 코스", exportText);
        Assert.Contains("# C# 비동기 정리", exportText);
        Assert.Contains("- **발행 URL**: https://blog.example.com/async", exportText);

        // 필터 내보내기
        var filtered = await client.GetAsync("/api/ideas/export?status=Published");
        var filteredText = await filtered.Content.ReadAsStringAsync();
        Assert.Contains("총 1건", filteredText);
        Assert.Contains("# C# 비동기 정리", filteredText);
        Assert.DoesNotContain("제주 겨울 여행 코스", filteredText);

        // 없는 글감 마크다운 → 404
        var missing = await client.GetAsync("/api/ideas/9999/markdown");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_SaveTrendAsIdea_ThenFindItInBoard()
    {
        using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var trends = await client.GetFromJsonAsync<TrendsResponseDto>("/api/trends", JsonOptions);
        var trend = trends!.Items.First(i => i.Source == "live");

        // UI의 "글감으로 저장" 버튼과 동일한 요청
        var created = await CreateIdeaAsync(client, new
        {
            title = trend.Keyword,
            category = trend.Category,
            sourceKeyword = trend.Keyword,
            generateTemplate = true
        });

        Assert.Equal(trend.Keyword, created.SourceKeyword);
        Assert.Equal(5, created.TitleCandidates.Count);

        var list = await client.GetFromJsonAsync<IdeaListDto>("/api/ideas", JsonOptions);
        Assert.Equal(1, list!.Total);
        Assert.Equal(trend.Keyword, list.Items[0].SourceKeyword);

        var stats = await client.GetFromJsonAsync<IdeaStatsDto>("/api/ideas/stats", JsonOptions);
        Assert.Equal(1, stats!.Total);
        Assert.Equal(1, stats.ByCategory[trend.Category]);
    }
}
