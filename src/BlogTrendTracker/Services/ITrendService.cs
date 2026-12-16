using BlogTrendTracker.Contracts;

namespace BlogTrendTracker.Services;

/// <summary>인기검색어(트렌드) 수집·조회 서비스.</summary>
public interface ITrendService
{
    /// <summary>
    /// 저장된 최신 트렌드를 카테고리별로 조회한다.
    /// 저장된 데이터가 없거나 캐시 시간이 지났으면 자동으로 새로고침한다.
    /// </summary>
    /// <param name="category">카테고리 또는 "전체"/null(전체 조회).</param>
    /// <param name="ct">취소 토큰.</param>
    Task<TrendsResponseDto> GetTrendsAsync(string? category, CancellationToken ct = default);

    /// <summary>실시간 피드를 다시 수집해 저장하고 결과를 돌려준다. 실패 시 내장 샘플로 대체한다.</summary>
    Task<TrendsResponseDto> RefreshAsync(string? category, CancellationToken ct = default);
}
