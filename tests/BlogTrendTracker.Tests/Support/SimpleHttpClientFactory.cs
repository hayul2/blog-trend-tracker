namespace BlogTrendTracker.Tests.Support;

/// <summary>단위 테스트에서 TrendService에 가짜 HttpClient를 주입하기 위한 최소 구현.</summary>
public sealed class SimpleHttpClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;

    public SimpleHttpClientFactory(HttpMessageHandler handler)
    {
        _client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://trends.google.com/")
        };
    }

    public HttpClient CreateClient(string name) => _client;
}
