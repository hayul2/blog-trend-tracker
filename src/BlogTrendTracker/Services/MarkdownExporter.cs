using System.Text;
using System.Text.Json;
using BlogTrendTracker.Contracts;
using BlogTrendTracker.Domain;

namespace BlogTrendTracker.Services;

/// <summary>글감을 마크다운으로 변환한다(복사·내보내기용).</summary>
public static class MarkdownExporter
{
    public static List<string> ReadTitleCandidates(BlogIdea idea)
    {
        if (string.IsNullOrWhiteSpace(idea.TitleCandidatesJson)) return new List<string>();
        try
        {
            return JsonSerializer.Deserialize<List<string>>(idea.TitleCandidatesJson) ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }

    public static string WriteTitleCandidates(IEnumerable<string>? candidates)
    {
        var cleaned = (candidates ?? Enumerable.Empty<string>())
            .Select(c => (c ?? string.Empty).Trim())
            .Where(c => c.Length > 0)
            .Distinct()
            .ToList();
        return JsonSerializer.Serialize(cleaned, new JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    public static IdeaDto ToDto(BlogIdea idea)
    {
        return new IdeaDto(
            idea.Id,
            idea.Title,
            idea.Category,
            idea.Status,
            IdeaStatuses.ToKoreanLabel(idea.Status),
            idea.SourceKeyword,
            idea.Notes,
            idea.PublishedUrl,
            ReadTitleCandidates(idea),
            idea.Outline,
            idea.CreatedAt,
            idea.UpdatedAt,
            idea.PublishedAt);
    }

    public static string ToMarkdown(BlogIdea idea)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {idea.Title}");
        sb.AppendLine();
        sb.AppendLine($"- **카테고리**: {idea.Category}");
        sb.AppendLine($"- **상태**: {IdeaStatuses.ToKoreanLabel(idea.Status)} ({idea.Status})");
        if (!string.IsNullOrWhiteSpace(idea.SourceKeyword))
        {
            sb.AppendLine($"- **원본 키워드**: {idea.SourceKeyword}");
        }
        sb.AppendLine($"- **작성일**: {Format(idea.CreatedAt)}");
        sb.AppendLine($"- **수정일**: {Format(idea.UpdatedAt)}");
        if (idea.PublishedAt.HasValue)
        {
            sb.AppendLine($"- **발행일**: {Format(idea.PublishedAt.Value)}");
        }
        if (!string.IsNullOrWhiteSpace(idea.PublishedUrl))
        {
            sb.AppendLine($"- **발행 URL**: {idea.PublishedUrl}");
        }
        sb.AppendLine();

        sb.AppendLine("## 메모");
        sb.AppendLine();
        sb.AppendLine(string.IsNullOrWhiteSpace(idea.Notes) ? "_(메모 없음)_" : idea.Notes.Trim());
        sb.AppendLine();

        sb.AppendLine("## 예상 제목 후보");
        sb.AppendLine();
        var candidates = ReadTitleCandidates(idea);
        if (candidates.Count == 0)
        {
            sb.AppendLine("_(제목 후보 없음)_");
        }
        else
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                sb.AppendLine($"{i + 1}. {candidates[i]}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("## 아웃라인");
        sb.AppendLine();
        sb.AppendLine(string.IsNullOrWhiteSpace(idea.Outline) ? "_(아웃라인 없음)_" : idea.Outline.Trim());
        return sb.ToString().TrimEnd() + "\n";
    }

    public static string ToCollectionMarkdown(IEnumerable<BlogIdea> ideas, DateTime exportedAtUtc)
    {
        var list = ideas.ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# 블로그 글감 내보내기");
        sb.AppendLine();
        sb.AppendLine($"> 총 {list.Count}건 · 내보낸 시각 {Format(exportedAtUtc)}");
        sb.AppendLine();

        if (list.Count == 0)
        {
            sb.AppendLine("_(내보낼 글감이 없습니다)_");
            return sb.ToString();
        }

        foreach (var idea in list)
        {
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine(ToMarkdown(idea));
        }

        return sb.ToString().TrimEnd() + "\n";
    }

    private static string Format(DateTime utc)
    {
        var value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return value.ToString("yyyy-MM-dd HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture);
    }
}
