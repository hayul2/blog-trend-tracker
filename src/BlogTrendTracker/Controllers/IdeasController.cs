using BlogTrendTracker.Contracts;
using BlogTrendTracker.Data;
using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogTrendTracker.Controllers;

/// <summary>블로그 글감 저장소 CRUD·상태 관리·템플릿·마크다운 내보내기 API.</summary>
[ApiController]
[Route("api/ideas")]
[Produces("application/json")]
public class IdeasController : ControllerBase
{
    private const int MaxTitleLength = 200;
    private const int MaxNotesLength = 4000;
    private const int MaxUrlLength = 500;

    private readonly AppDbContext _db;
    private readonly IIdeaTemplateService _templates;

    public IdeasController(AppDbContext db, IIdeaTemplateService templates)
    {
        _db = db;
        _templates = templates;
    }

    /// <summary>글감 목록을 조회합니다. 상태·카테고리·검색어·정렬 필터를 지원합니다.</summary>
    /// <param name="status">Idea, Drafting, Published 또는 전체.</param>
    /// <param name="category">여행·맛집, IT·개발, 생활·재테크, 이슈 또는 전체.</param>
    /// <param name="q">제목·원본 키워드·메모·아웃라인에서 검색할 단어.</param>
    /// <param name="sort">newest(기본), oldest, updated, title.</param>
    /// <param name="ct">취소 토큰.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IdeaListDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IdeaListDto>> GetIdeas(
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] string? q,
        [FromQuery] string? sort,
        CancellationToken ct)
    {
        var (query, error) = BuildFilteredQuery(status, category, q, sort);
        if (error != null) return error;

        var items = await query!.ToListAsync(ct);
        return Ok(new IdeaListDto(items.Count, items.Select(MarkdownExporter.ToDto).ToList()));
    }

    /// <summary>상태별·카테고리별 글감 통계를 조회합니다.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(IdeaStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<IdeaStatsDto>> GetStats(CancellationToken ct)
    {
        var rows = await _db.Ideas.AsNoTracking()
            .Select(i => new { i.Status, i.Category })
            .ToListAsync(ct);

        var byCategory = IdeaCategories.AllCategories.ToDictionary(
            c => c,
            c => rows.Count(r => r.Category == c));

        var published = rows.Count(r => r.Status == IdeaStatuses.Published);
        var rate = rows.Count == 0 ? 0 : Math.Round(published * 100.0 / rows.Count, 1);

        return Ok(new IdeaStatsDto(
            rows.Count,
            rows.Count(r => r.Status == IdeaStatuses.Idea),
            rows.Count(r => r.Status == IdeaStatuses.Drafting),
            published,
            byCategory,
            rate));
    }

    /// <summary>글감 한 건을 조회합니다.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(IdeaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdeaDto>> GetIdeaById(int id, CancellationToken ct)
    {
        var idea = await _db.Ideas.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        if (idea == null) return NotFound(new ErrorResponse("글감을 찾을 수 없습니다."));
        return Ok(MarkdownExporter.ToDto(idea));
    }

    /// <summary>새 글감을 등록합니다. 기본적으로 제목 후보와 아웃라인 템플릿을 자동 생성합니다.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(IdeaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IdeaDto>> CreateIdea([FromBody] CreateIdeaRequest request, CancellationToken ct)
    {
        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title)) return BadRequest(new ErrorResponse("제목을 입력해 주세요."));
        if (title.Length > MaxTitleLength) return BadRequest(new ErrorResponse($"제목은 {MaxTitleLength}자 이하로 입력해 주세요."));

        var category = IdeaCategories.Issue;
        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var normalizedCategory = IdeaCategories.Normalize(request.Category);
            if (normalizedCategory == null) return BadRequest(new ErrorResponse(InvalidCategoryMessage()));
            category = normalizedCategory;
        }

        var status = IdeaStatuses.Idea;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var normalizedStatus = IdeaStatuses.Normalize(request.Status);
            if (normalizedStatus == null) return BadRequest(new ErrorResponse(InvalidStatusMessage()));
            status = normalizedStatus;
        }

        var notes = Normalize(request.Notes);
        if (notes is { Length: > MaxNotesLength }) return BadRequest(new ErrorResponse($"메모는 {MaxNotesLength}자 이하로 입력해 주세요."));

        var publishedUrl = Normalize(request.PublishedUrl);
        if (publishedUrl != null && !IsValidHttpUrl(publishedUrl)) return BadRequest(new ErrorResponse("발행 URL은 http:// 또는 https://로 시작하는 올바른 주소여야 합니다."));
        if (publishedUrl is { Length: > MaxUrlLength }) return BadRequest(new ErrorResponse($"발행 URL은 {MaxUrlLength}자 이하로 입력해 주세요."));

        var sourceKeyword = Normalize(request.SourceKeyword);
        if (sourceKeyword is { Length: > MaxTitleLength }) return BadRequest(new ErrorResponse($"원본 키워드는 {MaxTitleLength}자 이하로 입력해 주세요."));

        if (request.Outline is { Length: > 8000 }) return BadRequest(new ErrorResponse("아웃라인은 8000자 이하로 입력해 주세요."));

        var now = DateTime.UtcNow;
        var idea = new BlogIdea
        {
            Title = title,
            Category = category,
            Status = status,
            SourceKeyword = sourceKeyword,
            Notes = notes,
            PublishedUrl = publishedUrl,
            CreatedAt = now,
            UpdatedAt = now,
            PublishedAt = status == IdeaStatuses.Published ? now : null
        };

        var generateTemplate = request.GenerateTemplate ?? true;
        if (generateTemplate)
        {
            ApplyTemplate(idea, sourceKeyword ?? title);
        }
        if (request.TitleCandidates is { Count: > 0 })
        {
            idea.TitleCandidatesJson = MarkdownExporter.WriteTitleCandidates(request.TitleCandidates);
        }
        if (!string.IsNullOrWhiteSpace(request.Outline))
        {
            idea.Outline = request.Outline.Trim();
        }

        _db.Ideas.Add(idea);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetIdeaById), new { id = idea.Id }, MarkdownExporter.ToDto(idea));
    }

    /// <summary>글감 한 건을 전체 수정(PUT)합니다.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(IdeaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdeaDto>> UpdateIdea(int id, [FromBody] UpdateIdeaRequest request, CancellationToken ct)
    {
        var idea = await _db.Ideas.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (idea == null) return NotFound(new ErrorResponse("글감을 찾을 수 없습니다."));

        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title)) return BadRequest(new ErrorResponse("제목을 입력해 주세요."));
        if (title.Length > MaxTitleLength) return BadRequest(new ErrorResponse($"제목은 {MaxTitleLength}자 이하로 입력해 주세요."));

        var category = IdeaCategories.Normalize(request.Category);
        if (category == null) return BadRequest(new ErrorResponse(InvalidCategoryMessage()));

        var status = IdeaStatuses.Normalize(request.Status);
        if (status == null) return BadRequest(new ErrorResponse(InvalidStatusMessage()));

        var notes = Normalize(request.Notes);
        if (notes is { Length: > MaxNotesLength }) return BadRequest(new ErrorResponse($"메모는 {MaxNotesLength}자 이하로 입력해 주세요."));

        var publishedUrl = Normalize(request.PublishedUrl);
        if (publishedUrl != null && !IsValidHttpUrl(publishedUrl)) return BadRequest(new ErrorResponse("발행 URL은 http:// 또는 https://로 시작하는 올바른 주소여야 합니다."));
        if (publishedUrl is { Length: > MaxUrlLength }) return BadRequest(new ErrorResponse($"발행 URL은 {MaxUrlLength}자 이하로 입력해 주세요."));

        var sourceKeyword = Normalize(request.SourceKeyword);
        if (sourceKeyword is { Length: > MaxTitleLength }) return BadRequest(new ErrorResponse($"원본 키워드는 {MaxTitleLength}자 이하로 입력해 주세요."));

        var wasPublished = idea.Status == IdeaStatuses.Published;
        idea.Title = title;
        idea.Category = category;
        idea.Status = status;
        idea.SourceKeyword = sourceKeyword;
        idea.Notes = notes;
        idea.PublishedUrl = publishedUrl;
        ApplyPublishedAt(idea, wasPublished, DateTime.UtcNow);
        if (request.RegenerateTemplate)
        {
            ApplyTemplate(idea, sourceKeyword ?? title);
        }
        idea.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(MarkdownExporter.ToDto(idea));
    }

    /// <summary>글감 일부를 수정(PATCH)합니다. 상태 변경 등에 사용하며, null이 아닌 필드만 반영됩니다.</summary>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(typeof(IdeaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdeaDto>> PatchIdea(int id, [FromBody] PatchIdeaRequest request, CancellationToken ct)
    {
        var idea = await _db.Ideas.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (idea == null) return NotFound(new ErrorResponse("글감을 찾을 수 없습니다."));

        var changed = false;

        if (request.Title != null)
        {
            var title = request.Title.Trim();
            if (title.Length == 0) return BadRequest(new ErrorResponse("제목을 입력해 주세요."));
            if (title.Length > MaxTitleLength) return BadRequest(new ErrorResponse($"제목은 {MaxTitleLength}자 이하로 입력해 주세요."));
            idea.Title = title;
            changed = true;
        }

        if (request.Category != null)
        {
            var category = IdeaCategories.Normalize(request.Category);
            if (category == null) return BadRequest(new ErrorResponse(InvalidCategoryMessage()));
            idea.Category = category;
            changed = true;
        }

        if (request.Status != null)
        {
            var status = IdeaStatuses.Normalize(request.Status);
            if (status == null) return BadRequest(new ErrorResponse(InvalidStatusMessage()));
            var wasPublished = idea.Status == IdeaStatuses.Published;
            idea.Status = status;
            ApplyPublishedAt(idea, wasPublished, DateTime.UtcNow);
            changed = true;
        }

        if (request.SourceKeyword != null)
        {
            var sourceKeyword = Normalize(request.SourceKeyword);
            if (sourceKeyword is { Length: > MaxTitleLength }) return BadRequest(new ErrorResponse($"원본 키워드는 {MaxTitleLength}자 이하로 입력해 주세요."));
            idea.SourceKeyword = sourceKeyword;
            changed = true;
        }

        if (request.Notes != null)
        {
            var notes = Normalize(request.Notes);
            if (notes is { Length: > MaxNotesLength }) return BadRequest(new ErrorResponse($"메모는 {MaxNotesLength}자 이하로 입력해 주세요."));
            idea.Notes = notes;
            changed = true;
        }

        if (request.PublishedUrl != null)
        {
            var publishedUrl = Normalize(request.PublishedUrl);
            if (publishedUrl != null && !IsValidHttpUrl(publishedUrl)) return BadRequest(new ErrorResponse("발행 URL은 http:// 또는 https://로 시작하는 올바른 주소여야 합니다."));
            if (publishedUrl is { Length: > MaxUrlLength }) return BadRequest(new ErrorResponse($"발행 URL은 {MaxUrlLength}자 이하로 입력해 주세요."));
            idea.PublishedUrl = publishedUrl;
            changed = true;
        }

        if (request.RegenerateTemplate)
        {
            ApplyTemplate(idea, idea.SourceKeyword ?? idea.Title);
            changed = true;
        }

        if (!changed) return BadRequest(new ErrorResponse("변경할 내용이 없습니다."));

        idea.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(MarkdownExporter.ToDto(idea));
    }

    /// <summary>글감 한 건을 삭제합니다.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteIdea(int id, CancellationToken ct)
    {
        var idea = await _db.Ideas.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (idea == null) return NotFound(new ErrorResponse("글감을 찾을 수 없습니다."));

        _db.Ideas.Remove(idea);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>저장 전에 제목 후보와 아웃라인 템플릿을 미리 생성합니다.</summary>
    [HttpPost("templates")]
    [ProducesResponseType(typeof(IdeaTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public ActionResult<IdeaTemplateDto> PreviewTemplate([FromBody] IdeaTemplateRequest request)
    {
        var keyword = request.Keyword?.Trim();
        if (string.IsNullOrEmpty(keyword)) return BadRequest(new ErrorResponse("키워드(주제)를 입력해 주세요."));
        if (keyword.Length > MaxTitleLength) return BadRequest(new ErrorResponse($"키워드는 {MaxTitleLength}자 이하로 입력해 주세요."));

        var category = IdeaCategories.Issue;
        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var normalizedCategory = IdeaCategories.Normalize(request.Category);
            if (normalizedCategory == null) return BadRequest(new ErrorResponse(InvalidCategoryMessage()));
            category = normalizedCategory;
        }

        return Ok(_templates.Generate(keyword, category));
    }

    /// <summary>글감 한 건을 마크다운 텍스트로 돌려줍니다(복사용).</summary>
    [HttpGet("{id:int}/markdown")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIdeaMarkdown(int id, CancellationToken ct)
    {
        var idea = await _db.Ideas.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        if (idea == null) return NotFound(new ErrorResponse("글감을 찾을 수 없습니다."));

        return Content(MarkdownExporter.ToMarkdown(idea), "text/markdown; charset=utf-8");
    }

    /// <summary>필터 조건에 맞는 글감을 하나의 마크다운 문서로 내보냅니다.</summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportMarkdown(
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] string? q,
        [FromQuery] string? sort,
        CancellationToken ct)
    {
        var (query, error) = BuildFilteredQuery(status, category, q, sort);
        if (error != null) return error;

        var ideas = await query!.ToListAsync(ct);
        var markdown = MarkdownExporter.ToCollectionMarkdown(ideas, DateTime.UtcNow);
        Response.Headers.ContentDisposition = "attachment; filename=\"blog-ideas.md\"";
        return Content(markdown, "text/markdown; charset=utf-8");
    }

    private (IQueryable<BlogIdea>? Query, ActionResult? Error) BuildFilteredQuery(
        string? status,
        string? category,
        string? q,
        string? sort)
    {
        string? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status) && status.Trim() != IdeaCategories.All)
        {
            statusFilter = IdeaStatuses.Normalize(status);
            if (statusFilter == null) return (null, BadRequest(new ErrorResponse(InvalidStatusMessage())));
        }

        string? categoryFilter = null;
        if (!string.IsNullOrWhiteSpace(category) && category.Trim() != IdeaCategories.All)
        {
            categoryFilter = IdeaCategories.Normalize(category);
            if (categoryFilter == null) return (null, BadRequest(new ErrorResponse(InvalidCategoryMessage())));
        }

        var query = _db.Ideas.AsNoTracking().AsQueryable();
        if (statusFilter != null) query = query.Where(i => i.Status == statusFilter);
        if (categoryFilter != null) query = query.Where(i => i.Category == categoryFilter);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(i =>
                i.Title.Contains(term)
                || (i.SourceKeyword != null && i.SourceKeyword.Contains(term))
                || (i.Notes != null && i.Notes.Contains(term))
                || (i.Outline != null && i.Outline.Contains(term)));
        }

        query = (sort?.Trim().ToLowerInvariant()) switch
        {
            "oldest" => query.OrderBy(i => i.CreatedAt).ThenBy(i => i.Id),
            "updated" => query.OrderByDescending(i => i.UpdatedAt).ThenByDescending(i => i.Id),
            "title" => query.OrderBy(i => i.Title).ThenBy(i => i.Id),
            _ => query.OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id)
        };

        return (query, null);
    }

    private void ApplyTemplate(BlogIdea idea, string keyword)
    {
        var template = _templates.Generate(keyword, idea.Category);
        idea.TitleCandidatesJson = MarkdownExporter.WriteTitleCandidates(template.TitleCandidates);
        idea.Outline = template.Outline;
    }

    private static void ApplyPublishedAt(BlogIdea idea, bool wasPublished, DateTime now)
    {
        if (idea.Status == IdeaStatuses.Published)
        {
            if (!wasPublished || idea.PublishedAt == null) idea.PublishedAt = now;
        }
        else
        {
            idea.PublishedAt = null;
        }
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool IsValidHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static string InvalidCategoryMessage()
    {
        return $"카테고리는 전체, {string.Join(", ", IdeaCategories.AllCategories)} 중 하나여야 합니다.";
    }

    private static string InvalidStatusMessage()
    {
        return $"상태는 {string.Join(", ", IdeaStatuses.All)} 중 하나여야 합니다.";
    }
}
