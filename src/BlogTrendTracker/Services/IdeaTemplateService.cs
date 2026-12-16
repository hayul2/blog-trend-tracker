using BlogTrendTracker.Contracts;
using BlogTrendTracker.Domain;

namespace BlogTrendTracker.Services;

/// <summary>예상 제목 후보와 마크다운 아웃라인 템플릿을 생성한다.</summary>
public interface IIdeaTemplateService
{
    IdeaTemplateDto Generate(string keyword, string category);
}

public class IdeaTemplateService : IIdeaTemplateService
{
    public IdeaTemplateDto Generate(string keyword, string category)
    {
        var normalizedCategory = IdeaCategories.IsValid(category) ? category : IdeaCategories.Issue;
        var kw = (keyword ?? string.Empty).Trim();
        if (kw.Length > 40) kw = kw[..40].Trim();
        if (kw.Length == 0) kw = "주제";

        var candidates = BuildTitleCandidates(kw, normalizedCategory);
        var outline = BuildOutline(kw, normalizedCategory);
        return new IdeaTemplateDto(candidates, outline);
    }

    private static IReadOnlyList<string> BuildTitleCandidates(string kw, string category)
    {
        return category switch
        {
            IdeaCategories.TravelFood => new[]
            {
                $"{kw} 총정리: 가기 전 꼭 챙길 것과 추천 코스",
                $"다녀와서 후회 없는 {kw} BEST 5",
                $"{kw}, 현지인도 인정한 숨은 포인트",
                $"주말에 다녀오기 좋은 {kw} 1박 2일 일정",
                $"{kw} 초보 가이드: 예약·주차·가격까지 한 번에"
            },
            IdeaCategories.TechDev => new[]
            {
                $"{kw} 완전 정리: 개념부터 실전 예제까지",
                $"개발자가 꼭 알아야 할 {kw} 핵심 포인트 5가지",
                $"{kw}, 이렇게 시작하세요 (입문 로드맵)",
                $"실무에서 써먹는 {kw} 활용법과 주의사항",
                $"{kw} 비교 분석: 어떤 선택이 좋을까?"
            },
            IdeaCategories.LifeFinance => new[]
            {
                $"{kw} 한 번에 정리: 최신 기준과 계산법",
                $"놓치면 손해 보는 {kw} 체크리스트",
                $"{kw}, 이렇게 하면 매달 아낄 수 있어요",
                $"초보자를 위한 {kw} 쉬운 설명",
                $"{kw} 총정리: 조건·신청 방법·주의사항"
            },
            _ => new[]
            {
                $"{kw} 지금 뜨는 이유, 3분 만에 정리",
                $"{kw} 완벽 정리: 주요 내용과 배경",
                $"다들 말하는 {kw}, 핵심만 읽어보기",
                $"{kw} 타임라인 총정리",
                $"{kw} 관련 궁금증 TOP 5"
            }
        };
    }

    private static string BuildOutline(string kw, string category)
    {
        var (audience, section3, section4) = category switch
        {
            IdeaCategories.TravelFood => (
                "여행·외식 계획 중인 독자",
                "추천 코스 / 메뉴·가격 정리",
                "예약·교통·준비물 체크리스트"),
            IdeaCategories.TechDev => (
                "입문~중급 개발자",
                "개념 정리와 작동 원리",
                "단계별 구현 / 코드 예제"),
            IdeaCategories.LifeFinance => (
                "생활비·재테크에 관심 있는 직장인",
                "조건·금액 비교 (표로 정리)",
                "신청·실천 순서와 주의사항"),
            _ => (
                "이슈가 궁금한 일반 독자",
                "무슨 일이 있었나: 타임라인",
                "배경과 영향: 왜 중요한가")
        };

        return string.Join("\n", new[]
        {
            $"# {kw}",
            "",
            $"> 카테고리: {category} · 예상 독자: {audience}",
            "",
            $"## 1. 도입: 왜 지금 '{kw}'인가요?",
            "- 독자의 고민을 한 줄 질문으로 던지기",
            "- 이 글로 얻어 갈 것 3가지를 미리 보여주기",
            "",
            "## 2. 핵심 요약 (3줄)",
            "- 핵심 1:",
            "- 핵심 2:",
            "- 핵심 3:",
            "",
            $"## 3. {section3}",
            "- 포인트 1:",
            "- 포인트 2:",
            "- 포인트 3:",
            "",
            $"## 4. {section4}",
            "- 단계 1:",
            "- 단계 2:",
            "- 단계 3:",
            "",
            "## 5. 자주 묻는 질문 (FAQ)",
            $"- Q1. {kw}는 어떻게 시작하나요? → A.",
            "- Q2. 비용과 기간은 어느 정도인가요? → A.",
            "",
            "## 6. 마무리",
            "- 핵심 정리 한 줄",
            "- 독자 행동 유도 (저장·공유·댓글)",
            "- 참고 자료 링크"
        });
    }
}
