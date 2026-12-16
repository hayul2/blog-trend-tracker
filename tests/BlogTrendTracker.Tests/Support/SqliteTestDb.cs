using BlogTrendTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogTrendTracker.Tests.Support;

/// <summary>단위 테스트용 파일 기반 SQLite 테스트 DB. 테스트마다 고유 파일을 만들고 끝나면 삭제한다.</summary>
public sealed class SqliteTestDb : IDisposable
{
    public SqliteTestDb()
    {
        DbPath = Path.Combine(Path.GetTempPath(), $"blogtrends-unit-{Guid.NewGuid():N}.db");
        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={DbPath}")
            .Options;
        using var db = new AppDbContext(Options);
        db.Database.EnsureCreated();
    }

    public string DbPath { get; }

    public DbContextOptions<AppDbContext> Options { get; }

    public AppDbContext CreateContext() => new(Options);

    public void Dispose()
    {
        try
        {
            if (File.Exists(DbPath)) File.Delete(DbPath);
        }
        catch
        {
            // 정리 실패는 테스트 결과에 영향을 주지 않는다.
        }
    }
}
