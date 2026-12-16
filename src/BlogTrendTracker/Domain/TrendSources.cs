namespace BlogTrendTracker.Domain;

/// <summary>트렌드 항목의 출처 구분.</summary>
public static class TrendSources
{
    /// <summary>Google Trends 실시간 RSS에서 수집한 항목.</summary>
    public const string Live = "live";

    /// <summary>네트워크 차단·피드 변경 시 사용하는 내장 샘플 항목.</summary>
    public const string Sample = "sample";
}
