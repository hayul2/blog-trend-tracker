using BlogTrendTracker.Contracts;
using BlogTrendTracker.Data;
using BlogTrendTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BlogTrendTracker.Services;

/// <summary>
/// Google Trends KR RSS 실시간 피드를 수집해 SQLite에 저장하고 조회한다.
/// 네트워크 차단·피드 변경·파싱 실패 시에도 카테고리별 내장 샘플 트렌드로 100% 동작한다.
/// </summary>
public class TrendService : ITrendService
{
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);

    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ISampleTrendProvider _samples;
    private readonly GoogleTrendsRssParser _parser;
    private readonly TrendCategorizer _categorizer;
    private readonly IOptions<TrendOptions> _options;
    private readonly ILogger<TrendService> _logger;

    public TrendService(
        AppDbContext db,
        IHttpClientFactory httpClientFactory,
        ISampleTrendProvider samples,
        GoogleTrendsRssParser parser,
        TrendCategorizer categorizer,
        IOptions<TrendOptions> options,
        ILogger<TrendService> logger)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _samples = samples;
        _parser = parser;
        _categorizer = categorizer;
        _options = options;
        _logger = logger;
    }

    public async Task<TrendsResponseDto> GetTrendsAsync(string? category, CancellationToken ct = default)
    {
        if (!IdeaCategories.TryNormalizeFilter(category, out var normalized))
        {
            throw new ArgumentException(
                $"지원하지 않는 카테고리입니다. 사용 가능: 전체, {string.Join(", ", IdeaCategories.AllCategories)}",
                nameof(category));
        }

        var latest = await _db.Trends.AsNoTracking()
            .OrderByDescending(t => t.FetchedAt)
            .Select(t => (DateTime?)t.FetchedAt)
            .FirstOrDefaultAsync(ct);

        var cacheMinutes = Math.Max(_options.Value.CacheMinutes, 0);
        var isStale = latest == null
                      || DateTime.UtcNow - latest.Value >= TimeSpan.FromMinutes(cacheMinutes);

        if (isStale)
        {
            return await RefreshAsync(normalized, ct);
        }

        return await BuildResponseAsync(normalized, ct);
    }

    public async Task<TrendsResponseDto> RefreshAsync(string? category, CancellationToken ct = default)
    {
        if (!IdeaCategories.TryNormalizeFilter(category, out var normalized))
        {
            throw new ArgumentException(
                $"지원하지 않는 카테고리입니다. 사용 가능: 전체, {string.Join(", ", IdeaCategories.AllCategories)}",
                nameof(category));
        }

        await RefreshLock.WaitAsync(ct);
        try
        {
            var entries = await FetchAsync(ct);
            await SaveAsync(entries, ct);
        }
        finally
        {
            RefreshLock.Release();
        }

        return await BuildResponseAsync(normalized, ct);
    }

    private async Task<List<TrendEntry>> FetchAsync(CancellationToken ct)
    {
        var fetchedAt = DateTime.UtcNow;
        try
        {
            var client = _httpClientFactory.CreateClient("GoogleTrends");
            var feedPath = _options.Value.FeedPath;
            using var response = await client.GetAsync(feedPath, ct);
            response.EnsureSuccessStatusCode();
            var xml = await response.Content.ReadAsStringAsync(ct);
            var parsed = _parser.Parse(xml);
            if (parsed.Count == 0)
            {
                throw new InvalidOperationException("실시간 트렌드 피드에서 항목을 찾지 못했습니다.");
            }

            var entries = new List<TrendEntry>();
            var position = 1;
            foreach (var item in parsed)
            {
                entries.Add(new TrendEntry
                {
                    Keyword = Truncate(item.Keyword, 200)!,
                    Category = _categorizer.Categorize(item.Keyword),
                    TrafficLabel = Truncate(item.Traffic, 40),
                    NewsTitle = Truncate(item.NewsTitle, 500),
                    NewsUrl = Truncate(item.NewsUrl, 1000),
                    NewsSource = Truncate(item.NewsSource, 100),
                    Source = TrendSources.Live,
                    Position = position++,
                    FetchedAt = fetchedAt
                });
            }

            // 실시간 피드에 항목이 없는 카테고리는 내장 샘플로 채워 카테고리 탭이 항상 비지 않도록 한다.
            var liveCategories = entries.Select(e => e.Category).ToHashSet();
            var sampleBase = 1000;
            foreach (var cat in IdeaCategories.AllCategories)
            {
                if (!liveCategories.Contains(cat))
                {
                    var index = 0;
                    foreach (var sample in _samples.GetByCategory(cat))
                    {
                        entries.Add(new TrendEntry
                        {
                            Keyword = sample.Keyword,
                            Category = cat,
                            Source = TrendSources.Sample,
                            Position = sampleBase + index++,
                            FetchedAt = fetchedAt
                        });
                    }
                }
                sampleBase += 100;
            }

            return entries;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "실시간 트렌드 피드 수집 실패 - 내장 샘플 트렌드로 대체합니다.");

            var entries = new List<TrendEntry>();
            var position = 1;
            foreach (var sample in _samples.GetAll())
            {
                entries.Add(new TrendEntry
                {
                    Keyword = sample.Keyword,
                    Category = sample.Category,
                    Source = TrendSources.Sample,
                    Position = position++,
                    FetchedAt = fetchedAt
                });
            }
            return entries;
        }
    }

    private async Task SaveAsync(List<TrendEntry> entries, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        await _db.Trends.ExecuteDeleteAsync(ct);
        _db.Trends.AddRange(entries);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<TrendsResponseDto> BuildResponseAsync(string? normalizedCategory, CancellationToken ct)
    {
        var allQuery = _db.Trends.AsNoTracking();

        var refreshedAt = await allQuery
            .OrderByDescending(t => t.FetchedAt)
            .Select(t => (DateTime?)t.FetchedAt)
            .FirstOrDefaultAsync(ct) ?? DateTime.UtcNow;

        var anyLive = await allQuery.AnyAsync(t => t.Source == TrendSources.Live, ct);

        var query = allQuery;
        if (normalizedCategory != null)
        {
            query = query.Where(t => t.Category == normalizedCategory);
        }

        var rows = await query
            .OrderBy(t => t.Position)
            .ThenBy(t => t.Id)
            .ToListAsync(ct);

        var items = rows.Select((row, index) => new TrendItemDto(
            row.Keyword,
            row.Category,
            row.TrafficLabel,
            row.Source,
            row.NewsTitle,
            row.NewsUrl,
            row.NewsSource,
            index + 1)).ToList();

        var liveCount = items.Count(i => i.Source == TrendSources.Live);
        var sampleCount = items.Count(i => i.Source == TrendSources.Sample);
        var source = liveCount > 0 ? TrendSources.Live : TrendSources.Sample;

        var message = BuildMessage(items.Count, liveCount, sampleCount, anyLive);

        return new TrendsResponseDto
        {
            Category = normalizedCategory ?? IdeaCategories.All,
            Source = source,
            RefreshedAt = refreshedAt,
            Total = items.Count,
            LiveCount = liveCount,
            SampleCount = sampleCount,
            Message = message,
            Items = items
        };
    }

    private static string BuildMessage(int total, int liveCount, int sampleCount, bool anyLive)
    {
        if (total == 0) return "표시할 트렌드가 없습니다.";
        if (liveCount > 0 && sampleCount == 0) return "Google Trends 실시간 인기검색어를 불러왔습니다.";
        if (liveCount > 0) return "Google Trends 실시간 인기검색어를 불러왔습니다. 실시간 항목이 없는 카테고리는 내장 샘플로 채웠습니다.";
        if (anyLive) return "이 카테고리에는 실시간 인기검색어가 없어 내장 샘플 트렌드를 표시합니다.";
        return "실시간 트렌드 피드에 연결할 수 없어 내장 샘플 트렌드로 표시합니다.";
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
