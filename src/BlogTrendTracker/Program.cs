using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlogTrendTracker.Data;
using BlogTrendTracker.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DictionaryKeyPolicy = null;
        // 한글이 \uXXXX 로 이스케이프되지 않도록 해 API 응답을 그대로 읽고 복사할 수 있게 한다.
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BlogTrendTracker API",
        Version = "v1",
        Description = "인기검색어(Google Trends KR) 수집과 블로그 글감 저장소를 제공하는 ASP.NET Core 8 Web API"
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        connectionString = "Data Source=blogtrends.db";
    }
    options.UseSqlite(connectionString);
});

builder.Services.Configure<TrendOptions>(builder.Configuration.GetSection(TrendOptions.SectionName));

var trendOptions = builder.Configuration.GetSection(TrendOptions.SectionName).Get<TrendOptions>() ?? new TrendOptions();
builder.Services.AddHttpClient("GoogleTrends", client =>
{
    var baseUrl = string.IsNullOrWhiteSpace(trendOptions.BaseUrl) ? "https://trends.google.com/" : trendOptions.BaseUrl;
    client.BaseAddress = new Uri(baseUrl);
    var timeoutSeconds = Math.Clamp(trendOptions.TimeoutSeconds <= 0 ? 5 : trendOptions.TimeoutSeconds, 1, 30);
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; BlogTrendTracker/1.0)");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/xml;q=0.9, text/xml;q=0.8, */*;q=0.5");
});

builder.Services.AddSingleton<GoogleTrendsRssParser>();
builder.Services.AddSingleton<TrendCategorizer>();
builder.Services.AddSingleton<ISampleTrendProvider, SampleTrendProvider>();
builder.Services.AddSingleton<IIdeaTemplateService, IdeaTemplateService>();
builder.Services.AddScoped<ITrendService, TrendService>();

var app = builder.Build();

// SQLite 파일 DB(blogtrends.db)를 첫 실행 시 자동 생성한다.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "BlogTrendTracker API v1");
    options.DocumentTitle = "BlogTrendTracker API";
    options.RoutePrefix = "swagger";
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();

/// <summary>통합 테스트(WebApplicationFactory&lt;Program&gt;)에서 진입점으로 사용하기 위한 선언.</summary>
public partial class Program
{
}
