using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BlogTrendTracker.Tests.Support;

/// <summary>
/// 통합 테스트용 WebApplicationFactory.
/// 테스트마다 별도의 임시 SQLite DB를 사용하고, Google Trends HttpClient는 가짜 핸들러로 교체한다.
/// </summary>
public class TestWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;
    private readonly HttpMessageHandler _trendHandler;

    public TestWebAppFactory(HttpMessageHandler? trendHandler = null)
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"blogtrends-integration-{Guid.NewGuid():N}.db");
        _trendHandler = trendHandler ?? FakeHttpMessageHandler.FromXml(TestData.LiveRss);
        Handler = _trendHandler as FakeHttpMessageHandler;
    }

    public FakeHttpMessageHandler? Handler { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}",
                ["Trends:TimeoutSeconds"] = "2",
                ["Trends:CacheMinutes"] = "30"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.AddHttpClient("GoogleTrends")
                .ConfigurePrimaryHttpMessageHandler(() => _trendHandler);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            try
            {
                if (File.Exists(_dbPath)) File.Delete(_dbPath);
                foreach (var suffix in new[] { "-wal", "-shm" })
                {
                    if (File.Exists(_dbPath + suffix)) File.Delete(_dbPath + suffix);
                }
            }
            catch
            {
                // 정리 실패는 무시한다.
            }
        }
    }
}
