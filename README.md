# BlogTrendTracker 📝

> **인기검색어(Google Trends KR)로 블로그 글감을 찾고, 제목 후보·아웃라인 템플릿과 함께 보드에 쌓아 관리하는 웹 앱**
>
> ASP.NET Core 8 Web API + EF Core(SQLite) + 바닐라 JS 대시보드 · `dotnet run` 한 번으로 바로 실행

---

## 1. 프로젝트 소개

블로그를 꾸준히 쓰려면 "무엇을 쓸지" 고르는 일이 가장 어렵습니다. **BlogTrendTracker**는

1. 지금 사람들이 많이 검색하는 키워드(실시간 인기검색어)를 한 화면에서 보고,
2. 마음에 드는 키워드를 **원클릭으로 글감 보드에 저장**하며,
3. 카테고리·상태(`Idea → Drafting → Published`)·메모·발행 URL을 관리하고,
4. 저장한 글감마다 **예상 제목 후보 5개와 마크다운 아웃라인 템플릿**을 자동으로 만들어 주고,
5. 마크다운으로 **복사·내보내기(다운로드)**까지 할 수 있게 해 주는 작은 웹 앱입니다.

백엔드는 ASP.NET Core 8 Web API(Swagger 문서 포함), 프론트엔드는 외부 CDN·빌드 도구 없이 자체 CSS/JS로 만든 미니앱 감성의 반응형 대시보드입니다. 별도 DB 서버나 Node.js 설치 없이 **.NET 8 SDK만 있으면 `dotnet run` 한 번**으로 실행됩니다.

### 이런 점이 포트폴리오에 어필됩니다

| 포인트 | 내용 |
|---|---|
| 실전형 백엔드 설계 | Controller → Service → EF Core(DbContext) 계층 분리, DTO와 엔티티 분리, 인터페이스(`ITrendService`, `IIdeaTemplateService`, `ISampleTrendProvider`) 기반 DI |
| 외부 의존에 강한 설계 | Google Trends RSS를 `HttpClient`로 파싱하되, 네트워크 차단·피드 변경·파싱 실패 시에도 **카테고리별 내장 샘플 트렌드로 100% 동작**하고 응답에 `source: "live" \| "sample"`을 정직하게 표시 |
| 검증 가능한 품질 | xUnit **단위 46개 + 통합 33개 = 79개 테스트** 통과, `HttpMessageHandler` 가짜 주입과 임시 SQLite DB로 외부 네트워크 없이 재현 가능 |
| 실사용까지 고려한 API·UI | 검색·필터·정렬·통계, 상태 변경, 부분 수정(PATCH), 마크다운 복사/내보내기, Swagger 문서, 모바일 대응 UI |

---

## 2. 주요 기능

### ① 실시간 인기검색어 탭
- **Google Trends KR 일간 인기검색어 RSS**(`https://trends.google.com/trending/rss?geo=KR`)를 `HttpClient`로 수집·파싱
- 키워드를 4개 카테고리(**여행·맛집 / IT·개발 / 생활·재테크 / 이슈**)로 자동 분류
- 카테고리 칩 필터, **트렌드 새로고침** 버튼, 수집 시각·실시간/샘플 개수 표시
- 각 카드에 순위, 검색량 라벨(`1000+`), 관련 뉴스(제목·출처 링크) 표시
- 카드의 **＋ 글감으로 저장** 버튼 한 번으로 글감 등록(제목 후보·아웃라인 자동 생성), 이미 저장한 키워드는 `✓ 글감에 저장됨`으로 표시
- 실시간 항목이 없는 카테고리는 **내장 샘플 트렌드**로 채워 탭이 비지 않으며, 카드마다 `실시간` / `샘플` 배지를 표시
- 응답이 오래됐으면(기본 30분) 자동 재수집

### ② 내 글감 보드 탭
- **통계 카드**: 전체 글감 · 아이디어 · 작성중 · 발행완료(+ 발행률, 인기 카테고리)
- **상태 필터**(전체 / 아이디어 / 작성중 / 발행완료), **카테고리 필터**, **정렬**(최신순·최근 수정순·오래된순·제목순), **검색**(제목·원본 키워드·메모·아웃라인)
- 글감 카드: 상태 배지, 카테고리, 원본 키워드, 메모, 발행 URL 링크, 접이식 제목 후보·아웃라인 미리보기
- **상태 원클릭 변경**, 수정(모달), 삭제(확인 후), **마크다운 복사**
- **새 글감 모달**: 제목·카테고리·상태·원본 키워드·발행 URL·메모 입력, 템플릿 자동 생성 체크박스, **템플릿 미리보기**
- **마크다운 내보내기**: 현재 필터 조건에 맞는 글감을 하나의 `.md` 파일로 다운로드

### ③ API 문서
- Swagger UI: `/swagger`
- OpenAPI JSON: `/swagger/v1/swagger.json` (XML 주석 기반 한국어 설명 포함)

---

## 3. 기술 스택

| 구분 | 사용 기술 | 버전 | 비고 |
|---|---|---|---|
| 런타임 / 프레임워크 | ASP.NET Core Web API | .NET 8 (`net8.0`) | 최소 호스팅 모델 |
| 데이터베이스 | SQLite + EF Core | 8.0.11 (`Microsoft.EntityFrameworkCore.Sqlite`) | `blogtrends.db` 파일 자동 생성, 별도 DB 설치 불필요 |
| API 문서 | Swashbuckle.AspNetCore | 6.9.0 | Swagger UI + OpenAPI JSON |
| 프론트엔드 | HTML5 / CSS3 / Vanilla JS | — | 외부 CDN·폰트·프레임워크·Node 빌드 없음 (`wwwroot/index.html`, `styles.css`, `app.js`) |
| 테스트 | xUnit | 2.9.2 | `Microsoft.AspNetCore.Mvc.Testing` 8.0.11 (통합 테스트), `xunit.runner.visualstudio` 2.8.2 |

### 기술 선택 이유

- **ASP.NET Core 8 Web API**: 최신 LTS, 컨트롤러·DI·옵션 패턴·Swagger를 표준 방식으로 사용. C# 백엔드 포트폴리오로 적합한 구조.
- **EF Core + SQLite**: 채용 담당자·리뷰어가 별도 DB 설치 없이 바로 실행하도록. 실제 파일 DB로 트랜잭션·정렬·검색을 그대로 검증.
- **정적 대시보드(바닐라 JS)**: React/Vite 없이 `dotnet run` 하나로 풀스택 데모가 열리게 하여 실행 장벽 제거. 미니앱처럼 가볍고 즉시 반응하는 UI.
- **내장 샘플 트렌드 Fallback**: 외부 피드는 언제든 차단·변경될 수 있으므로, 시연과 테스트가 항상 성공하도록 "실시간 우선, 실패 시 샘플" 이중화 정책을 명시적으로 구현.

---

## 4. 아키텍처

```mermaid
flowchart LR
    subgraph Client["브라우저 (wwwroot)"]
        UI["index.html + styles.css + app.js<br/>① 인기검색어 탭 ② 내 글감 보드 탭"]
    end

    subgraph Server["BlogTrendTracker (ASP.NET Core 8)"]
        TC["TrendsController<br/>/api/trends"]
        IC["IdeasController<br/>/api/ideas"]
        TS["TrendService<br/>(ITrendService)"]
        TP["GoogleTrendsRssParser"]
        CAT["TrendCategorizer"]
        SP["SampleTrendProvider<br/>(내장 샘플)"]
        IT["IdeaTemplateService"]
        MD["MarkdownExporter"]
        DB[("AppDbContext → SQLite<br/>blogtrends.db")]
    end

    GT["Google Trends KR RSS<br/>trends.google.com/trending/rss?geo=KR"]

    UI -->|GET / POST refresh| TC
    UI -->|CRUD · 통계 · 템플릿 · 마크다운| IC
    TC --> TS
    TS -->|HttpClient (5초 타임아웃)| GT
    TS --> TP --> CAT
    TS -. 실패/빈 피드 시 .-> SP
    TS --> DB
    IC --> DB
    IC --> IT
    IC --> MD
    UI -->|GET /swagger| SW["Swagger UI / OpenAPI"]
```

### 요청 흐름

- **트렌드 조회** `GET /api/trends` → DB에 저장된 최신 스냅샷 확인 → 없거나 30분 경과 시 `RefreshAsync` → (`HttpClient`로 RSS GET → XML 파싱 → 카테고리 분류 → 빈 카테고리는 샘플로 채움 → 기존 스냅샷 삭제 후 새 스냅샷 저장) → 카테고리 필터·순위 매겨 JSON 응답
- **트렌드 새로고침** `POST /api/trends/refresh` → 캐시와 무관하게 즉시 재수집
- **글감 저장** `POST /api/ideas` → 입력 검증 → 템플릿 생성(`generateTemplate` 기본 true) → SQLite 저장 → `201 Created` + `Location: /api/ideas/{id}`
- **부분 수정** `PATCH /api/ideas/{id}` → 전달된(null 아닌) 필드만 반영. 상태가 `Published`가 되면 `PublishedAt` 기록, 빠지면 해제

### 폴더 구조

```
blog-trend-tracker/
├─ BlogTrendTracker.sln
├─ README.md
├─ .gitignore
├─ src/BlogTrendTracker/
│  ├─ BlogTrendTracker.csproj        # net8.0, EF Core Sqlite, Swashbuckle, XML 주석 생성
│  ├─ Program.cs                     # DI·Swagger·정적 파일·DB 자동 생성(EnsureCreated)
│  ├─ appsettings.json               # ConnectionStrings, Trends 옵션(BaseUrl·FeedPath·CacheMinutes·TimeoutSeconds)
│  ├─ Properties/launchSettings.json # http://localhost:5180
│  ├─ Domain/                        # BlogIdea, TrendEntry, IdeaCategories, IdeaStatuses, TrendSources
│  ├─ Data/AppDbContext.cs           # DbSet<Ideas>, DbSet<Trends>, 인덱스, UTC DateTime 변환
│  ├─ Contracts/                     # TrendDtos.cs, IdeaDtos.cs (요청/응답 DTO)
│  ├─ Services/
│  │  ├─ ITrendService.cs / TrendService.cs   # 실시간 수집 → 저장 → 조회, 샘플 Fallback
│  │  ├─ GoogleTrendsRssParser.cs             # 네임스페이스 무관 RSS 파서
│  │  ├─ TrendCategorizer.cs                  # 키워드 → 4개 카테고리 휴리스틱 분류
│  │  ├─ SampleTrendProvider.cs               # 카테고리별 5개, 총 20개 내장 샘플
│  │  ├─ TrendOptions.cs                      # 설정 바인딩
│  │  ├─ IdeaTemplateService.cs               # 제목 후보 5개 + 카테고리별 아웃라인 생성
│  │  └─ MarkdownExporter.cs                  # 단건/모음 마크다운 변환, DTO 매핑
│  ├─ Controllers/                   # TrendsController.cs, IdeasController.cs
│  └─ wwwroot/                       # index.html, styles.css, app.js (외부 CDN 없음)
└─ tests/BlogTrendTracker.Tests/
   ├─ BlogTrendTracker.Tests.csproj
   ├─ Support/                       # TestWebAppFactory, FakeHttpMessageHandler, SqliteTestDb, TestData
   ├─ Unit/                          # Parser 9, Categorizer 15, Template 7, Sample 3, TrendService 12
   └─ Integration/                   # TrendsApi 6, IdeasApi 23, WebUiAndSwagger 4
```

---

## 5. 데이터 모델

### `BlogIdea` (테이블 `Ideas`)

| 컬럼 | 형식 | 설명 |
|---|---|---|
| `Id` | INTEGER PK | 자동 증가 |
| `Title` | TEXT(200) | 글감 제목 (필수) |
| `Category` | TEXT(30) | `여행·맛집`, `IT·개발`, `생활·재테크`, `이슈` |
| `Status` | TEXT(20) | `Idea` → `Drafting` → `Published` |
| `SourceKeyword` | TEXT(200) NULL | 인기검색어에서 저장한 경우 원본 키워드 |
| `Notes` | TEXT(4000) NULL | 자유 메모 |
| `PublishedUrl` | TEXT(500) NULL | 발행 글 URL (`http/https`만 허용) |
| `TitleCandidatesJson` | TEXT(4000) NULL | 예상 제목 후보 JSON 배열 |
| `Outline` | TEXT(8000) NULL | 마크다운 아웃라인 템플릿 |
| `CreatedAt` / `UpdatedAt` / `PublishedAt` | TEXT(UTC ISO) | 생성·수정·발행 시각 (ValueConverter로 항상 UTC 유지) |

인덱스: `Status`, `Category`, `CreatedAt`

### `TrendEntry` (테이블 `Trends`)

| 컬럼 | 형식 | 설명 |
|---|---|---|
| `Id` | INTEGER PK | 자동 증가 |
| `Keyword` | TEXT(200) | 인기검색어 |
| `Category` | TEXT(30) | 분류된 카테고리 |
| `TrafficLabel` | TEXT(40) NULL | 예상 검색량 라벨(예: `1000+`, 샘플은 NULL) |
| `NewsTitle` / `NewsUrl` / `NewsSource` | TEXT NULL | 대표 관련 뉴스 1건 |
| `Source` | TEXT(10) | `live` 또는 `sample` |
| `Position` | INTEGER | 정렬 순서(실시간 피드 순서, 샘플은 뒤쪽 순번) |
| `FetchedAt` | TEXT(UTC) | 수집 시각 스냅샷 |

새로고침할 때마다 **기존 스냅샷을 지우고 최신 스냅샷으로 교체**합니다(트랜잭션).

---

## 6. 트렌드 수집 & Fallback 정책

1. **실시간 수집**: `HttpClient`(이름 `"GoogleTrends"`, 타임아웃 5초)로 `https://trends.google.com/trending/rss?geo=KR` 요청
2. **파싱**: `XDocument`로 RSS를 읽어 `title`, `ht:approx_traffic`, 첫 번째 `ht:news_item`(제목·URL·출처)을 추출. `http/https`가 아닌 뉴스 URL은 버리고, 중복 키워드·빈 제목은 제외
3. **카테고리 분류**: 키워드에 재테크 → 여행·맛집 → IT·개발 단어가 포함되는지 순서대로 판정, 없으면 `이슈`
4. **빈 카테고리 채움**: 실시간 항목이 하나도 없는 카테고리는 `SampleTrendProvider`의 샘플 5개로 채움(각 항목 `source: "sample"`)
5. **완전 Fallback**: 요청 실패(예외·타임아웃·비 2xx)·빈 피드·XML 오류 → 4개 카테고리 × 5개 = **20개 샘플**로 응답(`source: "sample"`)
6. **캐시**: 저장된 스냅샷이 `CacheMinutes`(기본 30분) 이내면 HTTP 요청 없이 DB에서 응답. 새로고침 API는 강제 재수집

### `GET /api/trends` 응답 예시

```json
{
  "category": "전체",
  "source": "live",
  "refreshedAt": "2026-12-16T07:48:10.3011473Z",
  "total": 20,
  "liveCount": 10,
  "sampleCount": 10,
  "message": "Google Trends 실시간 인기검색어를 불러왔습니다. 실시간 항목이 없는 카테고리는 내장 샘플로 채웠습니다.",
  "items": [
    {
      "keyword": "마비노기 모바일",
      "category": "IT·개발",
      "traffic": "100+",
      "source": "live",
      "newsTitle": "'마비노기 모바일' 시즌3, 17일 '용의 피'로 개막",
      "newsUrl": "https://...",
      "newsSource": "...",
      "rank": 2
    }
  ]
}
```

- `category` 쿼리로 `여행·맛집` / `IT·개발` / `생활·재테크` / `이슈`만 조회할 수 있고, 생략하거나 `전체`면 전체를 돌려줍니다.
- 응답 전체의 `source`는 실시간 항목이 1개 이상이면 `live`, 필터된 카테고리에 실시간 항목이 없거나 전체가 샘플이면 `sample`입니다. **항목별 `source`**도 함께 내려주므로 화면에서 혼합 상태를 정확히 표시합니다.

---

## 7. 글감 템플릿 & 상태 흐름

### 템플릿 생성 (`IdeaTemplateService`)
- **제목 후보 5개**: 카테고리별 문형(여행·맛집 / IT·개발 / 생활·재테크 / 이슈)에 키워드를 넣어 서로 다른 5개 제목 생성
- **아웃라인**: 도입 → 핵심 요약 → 카테고리별 본문 섹션 2개 → FAQ → 마무리 구조의 마크다운
  - 여행·맛집: 추천 코스 / 메뉴·가격 정리, 예약·교통·준비물 체크리스트
  - IT·개발: 개념 정리와 작동 원리, 단계별 구현 / 코드 예제
  - 생활·재테크: 조건·금액 비교(표), 신청·실천 순서와 주의사항
  - 이슈: 타임라인, 배경과 영향
- 생성 시점: 글감 등록(`generateTemplate` 기본 true), 수정 시 `regenerateTemplate: true`, 미리보기 API(`POST /api/ideas/templates`)
- 직접 지정한 `titleCandidates` / `outline`이 있으면 자동 생성보다 우선

### 상태 흐름

```
Idea(아이디어) ──▶ Drafting(작성중) ──▶ Published(발행완료)
   ▲                    │                    │
   └────────────────────┴────────────────────┘ (언제든 되돌리기 가능)
```

- `Published`가 되는 순간 `PublishedAt` 기록, 다른 상태로 돌아가면 `PublishedAt` 해제
- 이력 관리용이 아니라 작업 보드용이므로 상태 전환은 자유롭게 허용(값 검증만 수행)

---

## 8. API 명세

모든 JSON 응답은 UTF-8 한글을 이스케이프하지 않고 내려줍니다. 오류 응답 형식은 `{ "message": "..." }`입니다.

### 인기검색어

| Method | Path | 설명 | 주요 응답 |
|---|---|---|---|
| GET | `/api/trends?category={카테고리}` | 최신 인기검색어 조회(없으면 자동 수집, 30분 캐시) | `200` TrendsResponseDto / `400` 잘못된 카테고리 |
| POST | `/api/trends/refresh?category={카테고리}` | 실시간 피드 강제 재수집(실패 시 샘플 대체) | `200` TrendsResponseDto |

### 글감

| Method | Path | 설명 | 주요 응답 |
|---|---|---|---|
| GET | `/api/ideas?status=&category=&q=&sort=` | 글감 목록. `sort`: `newest`(기본)·`oldest`·`updated`·`title` | `200` `{ total, items[] }` / `400` |
| GET | `/api/ideas/stats` | 상태별·카테고리별 통계, 발행률 | `200` IdeaStatsDto |
| GET | `/api/ideas/{id}` | 글감 단건 조회 | `200` IdeaDto / `404` |
| POST | `/api/ideas` | 새 글감 등록(템플릿 자동 생성) | `201` IdeaDto + `Location` / `400` |
| PUT | `/api/ideas/{id}` | 전체 수정 | `200` IdeaDto / `400` / `404` |
| PATCH | `/api/ideas/{id}` | 부분 수정(상태 변경 등). null 아닌 필드만 반영 | `200` IdeaDto / `400` / `404` |
| DELETE | `/api/ideas/{id}` | 삭제 | `204` / `404` |
| POST | `/api/ideas/templates` | 제목 후보·아웃라인 미리보기(저장 안 함) | `200` `{ titleCandidates[], outline }` / `400` |
| GET | `/api/ideas/{id}/markdown` | 글감 1건 마크다운(복사용) | `200` `text/markdown; charset=utf-8` / `404` |
| GET | `/api/ideas/export?status=&category=&q=&sort=` | 필터된 글감 전체를 하나의 마크다운 문서로 내보내기 | `200` `text/markdown` (attachment) |

### 문서

| Path | 설명 |
|---|---|
| `/` | 웹 대시보드 |
| `/swagger` | Swagger UI |
| `/swagger/v1/swagger.json` | OpenAPI 문서 |

### 요청/응답 예시

**POST `/api/ideas`** — 인기검색어 카드를 원클릭 저장할 때와 같은 요청

```json
{
  "title": "제주 겨울 여행 코스",
  "category": "여행·맛집",
  "sourceKeyword": "제주 겨울 여행",
  "notes": "예약·주차·가격까지 한 번에 정리",
  "generateTemplate": true
}
```

응답 `201 Created`

```json
{
  "id": 1,
  "title": "제주 겨울 여행 코스",
  "category": "여행·맛집",
  "status": "Idea",
  "statusLabel": "아이디어",
  "sourceKeyword": "제주 겨울 여행",
  "notes": "예약·주차·가격까지 한 번에 정리",
  "publishedUrl": null,
  "titleCandidates": [
    "제주 겨울 여행 총정리: 가기 전 꼭 챙길 것과 추천 코스",
    "다녀와서 후회 없는 제주 겨울 여행 BEST 5",
    "제주 겨울 여행, 현지인도 인정한 숨은 포인트",
    "주말에 다녀오기 좋은 제주 겨울 여행 1박 2일 일정",
    "제주 겨울 여행 초보 가이드: 예약·주차·가격까지 한 번에"
  ],
  "outline": "# 제주 겨울 여행\n\n> 카테고리: 여행·맛집 · 예상 독자: 여행·외식 계획 중인 독자\n...",
  "createdAt": "2026-12-16T07:48:10.5Z",
  "updatedAt": "2026-12-16T07:48:10.5Z",
  "publishedAt": null
}
```

**PATCH `/api/ideas/1`** — 상태만 변경

```json
{ "status": "Drafting" }
```

**검증 규칙**
- 제목 필수·200자 이하, 메모 4000자 이하, 발행 URL은 `http://` 또는 `https://`로 시작하는 절대 URL
- 카테고리는 `여행·맛집`, `IT·개발`, `생활·재테크`, `이슈` 중 하나(생성 시 생략하면 `이슈`)
- 상태는 `Idea`, `Drafting`, `Published` 중 하나(대소문자 무관 정규화, 생성 시 생략하면 `Idea`)
- PUT에서 메모·URL·원본 키워드를 빈 문자열로 보내면 `null`로 비워집니다.

---

## 9. 웹 UI

- **탭 ① 실시간 인기검색어**: 카테고리 칩 + 새로고침 → 상태 스트립(LIVE/SAMPLE 배지, 안내 메시지, 실시간·샘플 개수, 기준 시각) → 반응형 카드 그리드(순위·카테고리 태그·키워드·검색량·관련 뉴스·저장 버튼)
- **탭 ② 내 글감 보드**: 통계 카드 4개 → 상태 칩 + 카테고리/정렬/검색 툴바 + 새 글감/내보내기 버튼 → 글감 카드 목록(상태 스위치, 템플릿 접이식, 복사/수정/삭제)
- **모달**: 등록/수정 폼, 템플릿 미리보기, ESC·배경 클릭 닫기, 토스트 알림
- **접근성/반응형**: `aria-selected`, `aria-pressed`, `aria-live` 토스트, 모바일 1열 그리드·스와이프 칩, `prefers-reduced-motion` 대응
- **외부 의존성 없음**: CDN·원격 폰트·아이콘 라이브러리 없이 시스템 폰트와 인라인 이모지/문자 아이콘만 사용 → 오프라인 시연에서도 디자인 유지
- **보안**: 서버·사용자 입력을 `textContent`/이스케이프 함수로 렌더링해 XSS 방지, 뉴스·발행 링크는 `noopener noreferrer`로 열기

---

## 10. 로컬 실행 방법

### 요구 사항
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (그 외 별도 설치 없음 · Node.js·DB 서버 불필요)

### 실행

```bash
cd blog-trend-tracker
dotnet run --project src/BlogTrendTracker
```

- 브라우저: **http://localhost:5180**
- Swagger: **http://localhost:5180/swagger**
- 첫 실행 시 `src/BlogTrendTracker/blogtrends.db` SQLite 파일이 자동 생성됩니다(`EnsureCreated`).
- 빌드만: `dotnet build` / 릴리스: `dotnet run -c Release --project src/BlogTrendTracker`

### 포트·설정 변경

`src/BlogTrendTracker/appsettings.json`의 `Trends` 섹션 또는 환경 변수로 조정할 수 있습니다.

```json
{
  "ConnectionStrings": { "DefaultConnection": "Data Source=blogtrends.db" },
  "Trends": {
    "BaseUrl": "https://trends.google.com/",
    "FeedPath": "trending/rss?geo=KR",
    "CacheMinutes": 30,
    "TimeoutSeconds": 5
  }
}
```

```bash
# 다른 포트로 실행
dotnet run --project src/BlogTrendTracker --urls http://localhost:6000

# 오프라인 시연 강제(피드 주소를 응답 없는 주소로 지정) → 5초 뒤 자동으로 샘플 트렌드 표시
Trends__BaseUrl=http://127.0.0.1:9/ Trends__TimeoutSeconds=1 dotnet run --project src/BlogTrendTracker
```

### curl로 맛보기

```bash
curl http://localhost:5180/api/trends
curl -X POST http://localhost:5180/api/trends/refresh
curl -X POST http://localhost:5180/api/ideas \
  -H "Content-Type: application/json" \
  -d '{"title":"제주 겨울 여행 코스","category":"여행·맛집","sourceKeyword":"제주 겨울 여행"}'
curl http://localhost:5180/api/ideas/1/markdown
curl -OJ http://localhost:5180/api/ideas/export
```

---

## 11. 테스트

```bash
dotnet test
```

외부 네트워크 없이 재현됩니다. Google Trends 호출은 `FakeHttpMessageHandler`로 대체하고, 통합 테스트는 `WebApplicationFactory<Program>`과 테스트마다 고유한 임시 SQLite 파일을 사용합니다.

| 구분 | 테스트 클래스 | 개수 | 검증 내용 |
|---|---|---|---|
| 단위 | `GoogleTrendsRssParserTests` | 9 | 실제와 같은 `ht:` 네임스페이스 RSS 파싱, 중복·빈 제목 제외, `javascript:` 뉴스 URL 제외, 네임스페이스 없는 피드, 잘못된 XML/빈 입력 |
| 단위 | `TrendCategorizerTests` | 15 | 4개 카테고리 분류 규칙, 재테크 우선순위, null/빈 값 |
| 단위 | `IdeaTemplateServiceTests` | 7 | 카테고리별 제목 후보 5개(중복 없음·키워드 포함)와 아웃라인 섹션, 알 수 없는 카테고리 대체, 긴 키워드 절단 |
| 단위 | `SampleTrendProviderTests` | 3 | 카테고리별 5개 이상 샘플, 카테고리 필터, 미지의 카테고리 |
| 단위 | `TrendServiceTests` | 12 | 실시간 수집·저장, 빈 카테고리 샘플 채움, 카테고리 필터, 예외/HTTP 오류/빈 피드/깨진 XML 시 20개 샘플 Fallback, 캐시 재사용과 강제 새로고침, 스냅샷 교체, 잘못된 카테고리 예외 |
| 통합 | `TrendsApiTests` | 6 | `GET /api/trends` JSON·한글 비이스케이프, 카테고리 필터, 400 오류, `POST /api/trends/refresh`, 오프라인 Fallback 200 |
| 통합 | `IdeasApiTests` | 23 | 등록(템플릿 자동 생성·직접 지정·끄기), 입력 검증 400, 단건 404, PUT 전체 수정·템플릿 재생성, PATCH 상태 전환과 `PublishedAt` 관리, 삭제 204, 상태/카테고리/검색/복합 필터·정렬, 통계, 템플릿 미리보기, 단건 마크다운·필터 내보내기, 트렌드→글감 저장 E2E |
| 통합 | `WebUiAndSwaggerTests` | 4 | `GET /` 대시보드 HTML, 정적 CSS/JS 제공, 외부 CDN 미사용, `/swagger/v1/swagger.json` 경로·메서드 문서화, Swagger UI 페이지 |
| **합계** | | **79** | **전체 통과** |

### 검증 결과 요약

- `dotnet build` — **오류 0 / 코드 경고 0** (XML 문서 주석 경고까지 제거, Nullable 활성화)
- `dotnet test` — **79개 전체 통과** (연속 실행 동일 결과)
- 실제 서버 기동(`dotnet run --project src/BlogTrendTracker`, `http://localhost:5180`) 후 확인
  - `GET /` → `200 text/html` (대시보드)
  - `GET /api/trends` → `200 application/json` — 실시간 피드 10개 + 샘플 10개, `source: "live"`
  - `POST /api/ideas` → `201 Created` — 제목 후보 5개·아웃라인 생성 확인
  - `GET /api/ideas/1/markdown` → `200 text/markdown; charset=utf-8`
  - `GET /swagger/v1/swagger.json` → `200` — 8개 경로 문서화 확인, `/swagger/index.html` → `200`
- 프론트엔드 `app.js` — 구문 파싱 검증 + DOM·fetch 모의 하네스로 초기 렌더링, 탭 전환, 트렌드 저장, 템플릿 미리보기, 등록/수정/상태 변경/복사/삭제/내보내기/검색·필터·새로고침 흐름 확인

---

## 12. 다음 단계 아이디어

- **인증·다중 사용자**: ASP.NET Core Identity 또는 JWT로 사용자별 보드 분리
- **실제 발행 연동**: Velog·티스토리·WordPress API로 `Published` 전환 시 URL 자동 기록
- **트렌드 이력**: 스냅샷을 날짜별로 보관해 키워드 급상승 추이 차트 제공
- **배포**: Docker 이미지 + Azure App Service / Fly.io 등에 SQLite 볼륨 마운트 배포, GitHub Actions CI(`dotnet test`)
- **추가 피드**: 네이버 데이터랩 검색어 트렌드, 다음 실시간 이슈 등 소스 확장(카테고리별 우선순위)

---

## 13. GitHub 업로드 안내

저장소에 올릴 때는 `bin/`, `obj/`, `*.db`가 들어가지 않도록 `.gitignore`를 그대로 사용하면 됩니다.

```bash
cd blog-trend-tracker
git init
git add .
git commit -m "feat: BlogTrendTracker - 인기검색어 기반 블로그 글감 보드 (ASP.NET Core 8 + EF Core SQLite)"
gh repo create blog-trend-tracker --public --source=. --remote=origin --push
```

(이 프로젝트 제작 시점에는 GitHub 업로드를 수행하지 않았습니다. 위 명령은 사용자가 승인한 뒤 실행할 단계입니다.)
