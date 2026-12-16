using BlogTrendTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BlogTrendTracker.Data;

/// <summary>SQLite 기반 애플리케이션 DbContext.</summary>
public class AppDbContext : DbContext
{
    private static readonly ValueConverter<DateTime, DateTime> UtcDateTimeConverter =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtcDateTimeConverter =
        new(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<BlogIdea> Ideas => Set<BlogIdea>();

    public DbSet<TrendEntry> Trends => Set<TrendEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BlogIdea>(entity =>
        {
            entity.ToTable("Ideas");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(30);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
            entity.Property(e => e.SourceKeyword).HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(4000);
            entity.Property(e => e.PublishedUrl).HasMaxLength(500);
            entity.Property(e => e.TitleCandidatesJson).HasMaxLength(4000);
            entity.Property(e => e.Outline).HasMaxLength(8000);
            entity.Property(e => e.CreatedAt).HasConversion(UtcDateTimeConverter);
            entity.Property(e => e.UpdatedAt).HasConversion(UtcDateTimeConverter);
            entity.Property(e => e.PublishedAt).HasConversion(NullableUtcDateTimeConverter);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.CreatedAt);
        });

        modelBuilder.Entity<TrendEntry>(entity =>
        {
            entity.ToTable("Trends");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Keyword).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(30);
            entity.Property(e => e.TrafficLabel).HasMaxLength(40);
            entity.Property(e => e.NewsTitle).HasMaxLength(500);
            entity.Property(e => e.NewsUrl).HasMaxLength(1000);
            entity.Property(e => e.NewsSource).HasMaxLength(100);
            entity.Property(e => e.Source).IsRequired().HasMaxLength(10);
            entity.Property(e => e.FetchedAt).HasConversion(UtcDateTimeConverter);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.FetchedAt);
        });
    }
}
