# BlogTrendTracker

인기검색어를 모아 블로그 글감으로 저장·관리하는 개인용 웹 도구입니다.

## 만든 이유

블로그 글감을 찾을 때마다 여기저기 검색해 보고 메모장에 옮겨 적는 게 번거로웠습니다. Google Trends 한국 인기검색어를 그대로 가져와서, 끌리는 키워드를 바로 글감으로 저장하고 어디까지 썼는지 관리하고 싶어서 만들었습니다. 혼자 쓰려고 만든 거라 로그인이나 배포는 없고 로컬에서 돌립니다.

## 주요 기능

- Google Trends KR 일간 인기검색어 RSS를 읽어 카테고리(여행·맛집 / IT·개발 / 생활·재테크 / 이슈)별로 보여줍니다. 한 번 받아 온 결과는 30분 동안 재사용합니다.
- 인기검색어 카드에서 버튼 한 번으로 글감을 저장합니다. 저장할 때 제목 후보 5개와 마크다운 아웃라인이 자동으로 생성됩니다.
- 글감은 상태(아이디어 → 작성중 → 발행완료), 카테고리, 메모, 발행 URL로 관리합니다. 상태·카테고리 필터와 정렬, 검색도 됩니다.
- 글감 하나를 마크다운으로 복사하거나, 필터에 걸린 목록 전체를 `.md` 파일로 내려받습니다.
- 피드를 못 가져오면(네트워크 오류, 피드 형식 변경 등) 카테고리별 내장 샘플로 채워서 화면이 비지 않습니다. 각 항목의 `source`가 `live`인지 `sample`인지로 구분됩니다.

## 사용 기술

- ASP.NET Core 8 Web API, EF Core 8 + SQLite
- HTML / CSS / 바닐라 JS (`wwwroot` 정적 파일, 빌드 도구 없음)
- xUnit (단위 + 통합 테스트 79개)

## 프로젝트 구조

```
src/BlogTrendTracker/
├─ Controllers/   TrendsController, IdeasController
├─ Services/      트렌드 수집·파싱·분류, 제목/아웃라인 생성, 마크다운 변환
├─ Data/          AppDbContext (EF Core)
├─ Domain/        BlogIdea, TrendEntry, 카테고리·상태 상수
├─ Contracts/     요청/응답 DTO
└─ wwwroot/       index.html, styles.css, app.js

tests/BlogTrendTracker.Tests/
├─ Unit/          파서, 분류기, 템플릿, 샘플, 트렌드 서비스
└─ Integration/   API, 화면, Swagger
```

## 실행 방법

.NET 8 SDK만 있으면 됩니다. DB 서버나 Node.js는 필요 없습니다.

```bash
git clone https://github.com/hayul2/blog-trend-tracker.git
cd blog-trend-tracker
dotnet run --project src/BlogTrendTracker
```

- http://localhost:5180 — 웹 화면
- http://localhost:5180/swagger — API 문서
- 첫 실행 때 `src/BlogTrendTracker/blogtrends.db`가 자동으로 만들어집니다.

테스트는 외부 네트워크 없이 돌아갑니다. Google Trends 호출은 가짜 `HttpMessageHandler`로 바꿔치기합니다.

```bash
dotnet test
```

피드 주소, 캐시 시간(분), 타임아웃(초)은 `src/BlogTrendTracker/appsettings.json`의 `Trends` 섹션에서 바꿉니다. 포트를 바꾸려면 `--urls http://localhost:6000`처럼 넘기면 됩니다.

## API

| Method | Path | 설명 |
|---|---|---|
| GET | `/api/trends?category=` | 인기검색어 조회 (30분 캐시, 없으면 자동 수집) |
| POST | `/api/trends/refresh` | 피드를 무시하고 다시 수집 |
| GET | `/api/ideas?status=&category=&q=&sort=` | 글감 목록. `sort`는 `newest`(기본)·`oldest`·`updated`·`title` |
| GET | `/api/ideas/stats` | 상태·카테고리별 통계와 발행률 |
| GET | `/api/ideas/{id}` | 글감 단건 조회 |
| POST | `/api/ideas` | 글감 등록. `generateTemplate`이 true면 템플릿도 같이 만듭니다 |
| PUT | `/api/ideas/{id}` | 글감 전체 수정 |
| PATCH | `/api/ideas/{id}` | 부분 수정. 넘긴 필드만 반영합니다 (상태 변경용) |
| DELETE | `/api/ideas/{id}` | 삭제 |
| POST | `/api/ideas/templates` | 제목 후보·아웃라인 미리보기 (저장 안 함) |
| GET | `/api/ideas/{id}/markdown` | 글감 1건을 마크다운으로 |
| GET | `/api/ideas/export?status=&category=&q=&sort=` | 필터된 글감 전체를 마크다운 파일로 내보내기 |

카테고리는 `여행·맛집`, `IT·개발`, `생활·재테크`, `이슈` 네 가지이고, 상태는 `Idea`, `Drafting`, `Published`입니다. 발행완료로 바뀌면 `PublishedAt`이 기록되고, 다른 상태로 돌리면 지워집니다. 오류 응답은 `{ "message": "..." }` 한 가지 형태로 내려갑니다.

```bash
curl http://localhost:5180/api/trends
curl -X POST http://localhost:5180/api/ideas \
  -H "Content-Type: application/json" \
  -d '{"title":"제주 겨울 여행 코스","category":"여행·맛집","sourceKeyword":"제주 겨울 여행"}'
```
