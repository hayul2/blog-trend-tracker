using BlogTrendTracker.Contracts;
using BlogTrendTracker.Domain;
using BlogTrendTracker.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogTrendTracker.Controllers;

/// <summary>인기검색어(트렌드) 조회·새로고침 API.</summary>
[ApiController]
[Route("api/trends")]
[Produces("application/json")]
public class TrendsController : ControllerBase
{
    private readonly ITrendService _trendService;

    public TrendsController(ITrendService trendService)
    {
        _trendService = trendService;
    }

    /// <summary>최신 인기검색어를 조회합니다. 저장된 데이터가 없으면 자동으로 수집합니다.</summary>
    /// <param name="category">카테고리(여행·맛집, IT·개발, 생활·재테크, 이슈) 또는 전체(생략).</param>
    /// <param name="ct">취소 토큰.</param>
    [HttpGet]
    [ProducesResponseType(typeof(TrendsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TrendsResponseDto>> GetTrends([FromQuery] string? category, CancellationToken ct)
    {
        if (!IdeaCategories.TryNormalizeFilter(category, out _))
        {
            return BadRequest(new ErrorResponse(InvalidCategoryMessage()));
        }

        var result = await _trendService.GetTrendsAsync(category, ct);
        return Ok(result);
    }

    /// <summary>실시간 인기검색어를 다시 수집합니다. 실패하면 내장 샘플 트렌드로 대체합니다.</summary>
    /// <param name="category">결과를 돌려받을 카테고리(생략 시 전체).</param>
    /// <param name="ct">취소 토큰.</param>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TrendsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TrendsResponseDto>> Refresh([FromQuery] string? category, CancellationToken ct)
    {
        if (!IdeaCategories.TryNormalizeFilter(category, out _))
        {
            return BadRequest(new ErrorResponse(InvalidCategoryMessage()));
        }

        var result = await _trendService.RefreshAsync(category, ct);
        return Ok(result);
    }

    private static string InvalidCategoryMessage()
    {
        return $"카테고리는 전체, {string.Join(", ", IdeaCategories.AllCategories)} 중 하나여야 합니다.";
    }
}
