using BlogTrendTracker.Domain;

namespace BlogTrendTracker.Services;

/// <summary>
/// 실시간 인기검색어 키워드를 4개 카테고리(생활·재테크 / 여행·맛집 / IT·개발 / 이슈)로 분류한다.
/// 키워드에 포함된 단어 휴리스틱으로 판별하며, 해당하는 단어가 없으면 "이슈"로 분류한다.
/// </summary>
public class TrendCategorizer
{
    private static readonly string[] FinanceKeywords =
    {
        "주가", "주식", "코스피", "코스닥", "증시", "환율", "금리", "기준금리", "비트코인", "이더리움", "코인",
        "부동산", "아파트", "청약", "적금", "예금", "연금", "연말정산", "세금", "대출", "물가",
        "최저임금", "지원금", "보험", "신용카드", "채권", "달러", "원화", "전기요금", "가스요금",
        "통신요금", "건강보험", "소득세", "재테크", "배당", "ETF", "금값", "금 시세"
    };

    private static readonly string[] TravelFoodKeywords =
    {
        "여행", "항공", "비행기", "공항", "호텔", "리조트", "제주", "해운대", "맛집", "레스토랑", "카페",
        "음식", "요리", "레시피", "먹방", "축제", "치킨", "커피", "호캉스", "온천", "캠핑", "해수욕장",
        "먹거리", "베이커리", "디저트", "관광", "휴가지", "불꽃축제", "빵집"
    };

    private static readonly string[] TechKeywords =
    {
        "AI", "인공지능", "챗GPT", "챗지피티", "GPT", "오픈AI", "클로드", "제미나이", "앱", "모바일",
        "게임", "마비노기", "로블록스", "스팀", "닌텐도", "플레이스테이션", "아이폰", "갤럭시", "애플",
        "구글", "마이크로소프트", "윈도우", "삼성전자", "반도체", "HBM", "코딩", "개발", "프로그래밍",
        "깃허브", "클라우드", "보안", "해킹", "로봇", "테슬라", "챗봇", "데이터", "노트북", "스마트폰",
        "업데이트", "넷플릭스", "유튜브", "티빙", "쿠팡", "토스", "엔비디아", "오픈AI", "앤트로픽"
    };

    public string Categorize(string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return IdeaCategories.Issue;
        var text = keyword.Trim();

        if (ContainsAny(text, FinanceKeywords)) return IdeaCategories.LifeFinance;
        if (ContainsAny(text, TravelFoodKeywords)) return IdeaCategories.TravelFood;
        if (ContainsAny(text, TechKeywords)) return IdeaCategories.TechDev;
        return IdeaCategories.Issue;
    }

    private static bool ContainsAny(string text, string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
}
