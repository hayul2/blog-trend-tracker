using System.Xml.Linq;

namespace BlogTrendTracker.Services;

/// <summary>Google Trends RSS에서 파싱한 원본 항목.</summary>
public record ParsedTrend(
    string Keyword,
    string? Traffic,
    string? NewsTitle,
    string? NewsUrl,
    string? NewsSource);

/// <summary>
/// Google Trends 일간 인기검색어 RSS(예: https://trends.google.com/trending/rss?geo=KR)를 파싱한다.
/// 네임스페이스(ht: 등)가 붙어도 동작하도록 로컬 이름 기준으로 요소를 찾는다.
/// </summary>
public class GoogleTrendsRssParser
{
    public IReadOnlyList<ParsedTrend> Parse(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return Array.Empty<ParsedTrend>();

        XDocument document;
        try
        {
            document = XDocument.Parse(xml);
        }
        catch (System.Xml.XmlException)
        {
            return Array.Empty<ParsedTrend>();
        }

        var results = new List<ParsedTrend>();
        var seenKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in document.Descendants().Where(e => e.Name.LocalName == "item"))
        {
            var keyword = ChildValue(item, "title");
            if (string.IsNullOrWhiteSpace(keyword)) continue;
            keyword = keyword.Trim();
            if (!seenKeywords.Add(keyword)) continue;

            var traffic = ChildValue(item, "approx_traffic");
            var newsItem = item.Elements().FirstOrDefault(e => e.Name.LocalName == "news_item");
            var newsTitle = newsItem != null ? ChildValue(newsItem, "news_item_title") : null;
            var newsUrl = newsItem != null ? ChildValue(newsItem, "news_item_url") : null;
            var newsSource = newsItem != null ? ChildValue(newsItem, "news_item_source") : null;

            results.Add(new ParsedTrend(
                keyword,
                string.IsNullOrWhiteSpace(traffic) ? null : traffic.Trim(),
                string.IsNullOrWhiteSpace(newsTitle) ? null : newsTitle.Trim(),
                IsHttpUrl(newsUrl) ? newsUrl!.Trim() : null,
                string.IsNullOrWhiteSpace(newsSource) ? null : newsSource.Trim()));
        }

        return results;
    }

    private static string? ChildValue(XElement parent, string localName)
    {
        return parent.Elements().FirstOrDefault(e => e.Name.LocalName == localName)?.Value;
    }

    private static bool IsHttpUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
