/* BlogTrendTracker 대시보드 - 바닐라 JS (외부 의존성 없음) */
(function () {
  'use strict';

  const CATEGORIES = ['여행·맛집', 'IT·개발', '생활·재테크', '이슈'];
  const STATUSES = [
    { value: 'Idea', label: '아이디어' },
    { value: 'Drafting', label: '작성중' },
    { value: 'Published', label: '발행완료' }
  ];
  const CATEGORY_CLASS = {
    '여행·맛집': 'travel',
    'IT·개발': 'tech',
    '생활·재테크': 'life',
    '이슈': 'issue'
  };
  const STATUS_LABEL = { Idea: '아이디어', Drafting: '작성중', Published: '발행완료' };

  const state = {
    tab: 'trends',
    trends: { category: '전체', data: null, loading: false, error: null },
    ideas: { status: '전체', category: '전체', sort: 'newest', q: '', items: [], loading: false, error: null },
    allIdeas: [],
    savedKeywords: new Set(),
    stats: null,
    busy: false
  };

  const $ = (id) => document.getElementById(id);

  /* ── 유틸 ─────────────────────────────────── */
  function escapeHtml(value) {
    return String(value == null ? '' : value).replace(/[&<>"']/g, (ch) => (
      { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]
    ));
  }

  function formatDateTime(iso) {
    if (!iso) return '';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '';
    return d.toLocaleString('ko-KR', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  let toastTimer = null;
  function showToast(message, kind) {
    const el = $('toast');
    el.textContent = message;
    el.classList.toggle('is-error', kind === 'error');
    el.classList.add('is-visible');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove('is-visible'), 2800);
  }

  async function api(path, options) {
    const opts = Object.assign({ headers: {} }, options || {});
    if (opts.body && typeof opts.body !== 'string') {
      opts.headers['Content-Type'] = 'application/json';
      opts.body = JSON.stringify(opts.body);
    }
    const res = await fetch(path, opts);
    const contentType = res.headers.get('content-type') || '';
    const raw = await res.text();
    let data = null;
    if (raw) {
      if (contentType.indexOf('json') >= 0) {
        try { data = JSON.parse(raw); } catch (e) { data = null; }
      } else {
        data = raw;
      }
    }
    if (!res.ok) {
      let message = '요청에 실패했어요 (' + res.status + ')';
      if (data && typeof data === 'object') {
        if (data.message) message = data.message;
        else if (data.title) message = data.title;
        else if (data.errors) {
          const first = Object.values(data.errors)[0];
          if (first && first.length) message = first[0];
        }
      }
      throw new Error(message);
    }
    return data;
  }

  async function copyText(text) {
    try {
      if (navigator.clipboard && window.isSecureContext) {
        await navigator.clipboard.writeText(text);
        return true;
      }
    } catch (e) { /* 아래 fallback 시도 */ }
    try {
      const ta = document.createElement('textarea');
      ta.value = text;
      ta.style.position = 'fixed';
      ta.style.opacity = '0';
      document.body.appendChild(ta);
      ta.focus();
      ta.select();
      const ok = document.execCommand('copy');
      document.body.removeChild(ta);
      return ok;
    } catch (e) {
      return false;
    }
  }

  function loadingHtml(text) {
    return '<div class="loading-box"><span class="spinner" aria-hidden="true"></span>' + escapeHtml(text) + '</div>';
  }

  function emptyHtml(emoji, title, desc, buttonHtml) {
    return '<div class="empty-state"><span class="empty-emoji" aria-hidden="true">' + emoji + '</span>' +
      '<strong>' + escapeHtml(title) + '</strong><p>' + escapeHtml(desc) + '</p>' + (buttonHtml || '') + '</div>';
  }

  /* ── 탭 전환 ──────────────────────────────── */
  function switchTab(tab) {
    if (tab !== 'ideas') tab = 'trends';
    state.tab = tab;
    const isTrends = tab === 'trends';

    $('tab-trends').classList.toggle('is-active', isTrends);
    $('tab-trends').setAttribute('aria-selected', String(isTrends));
    $('tab-ideas').classList.toggle('is-active', !isTrends);
    $('tab-ideas').setAttribute('aria-selected', String(!isTrends));
    $('panel-trends').classList.toggle('is-hidden', !isTrends);
    $('panel-ideas').classList.toggle('is-hidden', isTrends);

    try { history.replaceState(null, '', isTrends ? '#trends' : '#ideas'); } catch (e) { /* 무시 */ }
  }

  /* ── ① 실시간 인기검색어 ──────────────────── */
  function renderTrendCategoryChips() {
    const wrap = $('trend-category-chips');
    const options = ['전체'].concat(CATEGORIES);
    wrap.innerHTML = options.map((cat) =>
      '<button type="button" class="chip' + (state.trends.category === cat ? ' is-active' : '') +
      '" data-trend-cat="' + escapeHtml(cat) + '" aria-pressed="' + (state.trends.category === cat) + '">' +
      escapeHtml(cat) + '</button>'
    ).join('');
  }

  async function loadTrends(force) {
    if (state.trends.loading) return;
    const category = state.trends.category;
    state.trends.loading = true;
    state.trends.error = null;

    const refreshBtn = $('refresh-trends-btn');
    refreshBtn.disabled = true;
    if (force) refreshBtn.classList.add('is-spinning');
    if (!state.trends.data) {
      $('trend-list').innerHTML = loadingHtml('인기검색어를 불러오는 중…');
      $('trend-status').innerHTML = '';
    }

    try {
      const query = category && category !== '전체' ? '?category=' + encodeURIComponent(category) : '';
      const data = force
        ? await api('/api/trends/refresh' + query, { method: 'POST' })
        : await api('/api/trends' + query);
      state.trends.data = data;
      state.trends.error = null;
    } catch (err) {
      state.trends.error = err.message || '인기검색어를 불러오지 못했어요.';
      if (!state.trends.data) state.trends.data = null;
    } finally {
      state.trends.loading = false;
      refreshBtn.disabled = false;
      refreshBtn.classList.remove('is-spinning');
    }

    renderTrends();
  }

  function renderTrends() {
    const list = $('trend-list');
    const strip = $('trend-status');
    const data = state.trends.data;

    if (state.trends.error && (!data || state.trends.category !== (data.category || ''))) {
      strip.innerHTML = '';
      list.innerHTML = emptyHtml('📡', '인기검색어를 불러오지 못했어요', state.trends.error,
        '<button type="button" class="btn btn-primary" data-action="retry-trends">다시 시도</button>');
      return;
    }

    if (!data) {
      list.innerHTML = loadingHtml('인기검색어를 불러오는 중…');
      strip.innerHTML = '';
      return;
    }

    $('trend-count').textContent = String(data.total);

    const isLive = data.source === 'live';
    strip.innerHTML =
      '<span class="source-pill ' + (isLive ? 'live' : 'sample') + '"><span class="source-dot"></span>' +
      (isLive ? 'LIVE 실시간' : 'SAMPLE 샘플') + '</span>' +
      '<span class="status-message">' + escapeHtml(data.message) + '</span>' +
      '<span class="status-meta">실시간 ' + data.liveCount + ' · 샘플 ' + data.sampleCount +
      ' · 기준 ' + escapeHtml(formatDateTime(data.refreshedAt)) + '</span>';

    if (!data.items || data.items.length === 0) {
      list.innerHTML = emptyHtml('🔍', '표시할 인기검색어가 없어요', '새로고침을 눌러 다시 수집해 보세요.',
        '<button type="button" class="btn btn-primary" data-action="retry-trends">트렌드 새로고침</button>');
      return;
    }

    list.innerHTML = data.items.map((item, idx) => {
      const sourceLive = item.source === 'live';
      const saved = !!item.keyword && state.savedKeywords.has(item.keyword);
      const catClass = CATEGORY_CLASS[item.category] || 'issue';
      const newsHtml = item.newsTitle
        ? (item.newsUrl
          ? '<a class="news" href="' + escapeHtml(item.newsUrl) + '" target="_blank" rel="noopener noreferrer">' +
            (item.newsSource ? '<span class="news-source">' + escapeHtml(item.newsSource) + '</span>' : '') +
            escapeHtml(item.newsTitle) + '</a>'
          : '<p class="news-empty">' + escapeHtml(item.newsTitle) + '</p>')
        : '<p class="news-empty">관련 기사 정보가 없어요</p>';

      const buttonHtml = saved
        ? '<button type="button" class="btn btn-saved" disabled>✓ 글감에 저장됨</button>'
        : '<button type="button" class="btn btn-soft save-trend-btn" data-action="save-trend" data-keyword="' +
          escapeHtml(item.keyword) + '" data-category="' + escapeHtml(item.category) + '">＋ 글감으로 저장</button>';

      return '<article class="trend-card' + (sourceLive ? '' : ' is-sample') + '" style="animation-delay:' + Math.min(idx * 25, 220) + 'ms">' +
        '<div class="trend-top">' +
          '<span class="rank">' + escapeHtml(item.rank) + '</span>' +
          '<div class="trend-tags">' +
            '<span class="tag cat-' + catClass + '">' + escapeHtml(item.category) + '</span>' +
            '<span class="badge ' + (sourceLive ? 'badge-live' : 'badge-sample') + '">' + (sourceLive ? '실시간' : '샘플') + '</span>' +
          '</div>' +
        '</div>' +
        '<h3 class="trend-keyword">' + escapeHtml(item.keyword) + '</h3>' +
        (item.traffic ? '<span class="traffic">검색량 ' + escapeHtml(item.traffic) + '</span>' : '') +
        newsHtml +
        '<div class="trend-foot">' + buttonHtml + '</div>' +
      '</article>';
    }).join('');
  }

  async function handleRefreshTrends() {
    await loadTrends(true);
    const d = state.trends.data;
    if (state.trends.error) {
      showToast(state.trends.error, 'error');
    } else if (d) {
      if (d.liveCount > 0) showToast('인기검색어를 새로고침했어요. (실시간 ' + d.liveCount + '개)');
      else showToast('실시간 피드에 연결할 수 없어 샘플 트렌드를 표시해요.');
    }
  }

  async function saveTrendToBoard(btn) {
    if (state.busy) return;
    const keyword = btn.getAttribute('data-keyword') || '';
    const category = btn.getAttribute('data-category') || '이슈';
    if (!keyword) return;
    state.busy = true;
    btn.disabled = true;
    btn.textContent = '저장 중…';
    try {
      await api('/api/ideas', {
        method: 'POST',
        body: { title: keyword, category: category, sourceKeyword: keyword, generateTemplate: true }
      });
      showToast('글감 보드에 저장했어요. 제목 후보와 아웃라인이 자동 생성됐어요.');
      await refreshBoardData();
      renderTrends();
    } catch (err) {
      showToast(err.message || '저장에 실패했어요.', 'error');
      btn.disabled = false;
      btn.textContent = '＋ 글감으로 저장';
    } finally {
      state.busy = false;
    }
  }

  /* ── ② 내 글감 보드 ──────────────────────── */
  function renderStatusChips() {
    const options = [{ value: '전체', label: '전체' }].concat(STATUSES);
    $('status-chips').innerHTML = options.map((opt) =>
      '<button type="button" class="chip' + (state.ideas.status === opt.value ? ' is-active' : '') +
      '" data-status-filter="' + opt.value + '" aria-pressed="' + (state.ideas.status === opt.value) + '">' +
      opt.label + '</button>'
    ).join('');
  }

  function renderStats() {
    const s = state.stats;
    if (!s) { $('stats-grid').innerHTML = ''; return; }
    const topCategory = Object.keys(s.byCategory || {}).sort((a, b) => s.byCategory[b] - s.byCategory[a])[0];
    const cards = [
      { label: '전체 글감', value: s.total, sub: '모든 상태 합계', color: 'var(--accent)' },
      { label: '아이디어', value: s.ideaCount, sub: '저장만 해 둔 글감', color: 'var(--violet)' },
      { label: '작성중', value: s.draftingCount, sub: '초안 작성 단계', color: 'var(--amber)' },
      { label: '발행완료', value: s.publishedCount, sub: '발행률 ' + s.publishedRate + '%' + (topCategory ? ' · 인기 ' + topCategory : ''), color: 'var(--mint)' }
    ];
    $('stats-grid').innerHTML = cards.map((c) =>
      '<div class="stat-card" style="--stat-color:' + c.color + '">' +
        '<div class="stat-label">' + escapeHtml(c.label) + '</div>' +
        '<div class="stat-value">' + escapeHtml(c.value) + '</div>' +
        '<div class="stat-sub">' + escapeHtml(c.sub) + '</div>' +
      '</div>'
    ).join('');
  }

  function buildIdeaParams() {
    const params = new URLSearchParams();
    const f = state.ideas;
    if (f.status && f.status !== '전체') params.set('status', f.status);
    if (f.category && f.category !== '전체') params.set('category', f.category);
    if (f.q && f.q.trim()) params.set('q', f.q.trim());
    if (f.sort && f.sort !== 'newest') params.set('sort', f.sort);
    return params;
  }

  async function loadIdeas() {
    state.ideas.loading = true;
    state.ideas.error = null;
    if (!state.ideas.items.length) {
      $('idea-list').innerHTML = loadingHtml('글감을 불러오는 중…');
    }
    try {
      const qs = buildIdeaParams().toString();
      const data = await api('/api/ideas' + (qs ? '?' + qs : ''));
      state.ideas.items = data.items || [];
      state.ideas.error = null;
    } catch (err) {
      state.ideas.error = err.message || '글감 목록을 불러오지 못했어요.';
      state.ideas.items = [];
    } finally {
      state.ideas.loading = false;
    }
    renderIdeas();
  }

  async function loadAllIdeas() {
    try {
      const data = await api('/api/ideas');
      state.allIdeas = data.items || [];
      state.savedKeywords = new Set(state.allIdeas.map((i) => i.sourceKeyword).filter(Boolean));
    } catch (err) { /* 통계·저장표시용 보조 데이터라 조용히 무시 */ }
    $('idea-count').textContent = String(state.allIdeas.length);
    // 저장 키워드 목록이 갱신되면 트렌드 카드의 '저장됨' 표시도 다시 그린다.
    if (state.trends.data) renderTrends();
  }

  async function loadStats() {
    try {
      state.stats = await api('/api/ideas/stats');
    } catch (err) { state.stats = null; }
    renderStats();
  }

  async function refreshBoardData() {
    await Promise.all([loadAllIdeas(), loadIdeas(), loadStats()]);
  }

  function renderIdeas() {
    const list = $('idea-list');
    if (state.ideas.error) {
      list.innerHTML = emptyHtml('⚠️', '글감을 불러오지 못했어요', state.ideas.error,
        '<button type="button" class="btn btn-primary" data-action="retry-ideas">다시 시도</button>');
      return;
    }
    if (!state.ideas.items.length) {
      const filtered = state.ideas.status !== '전체' || state.ideas.category !== '전체' || (state.ideas.q && state.ideas.q.trim());
      if (filtered) {
        list.innerHTML = emptyHtml('🗂', '조건에 맞는 글감이 없어요', '필터나 검색어를 바꿔 보세요.',
          '<button type="button" class="btn btn-ghost" data-action="reset-filters">필터 초기화</button>');
      } else {
        list.innerHTML = emptyHtml('🌱', '아직 저장한 글감이 없어요', '인기검색어 탭에서 키워드를 골라 저장하거나 직접 새 글감을 등록해 보세요.',
          '<button type="button" class="btn btn-primary" data-action="go-trends">인기검색어 보러 가기</button>');
      }
      return;
    }

    list.innerHTML = state.ideas.items.map((idea) => {
      const catClass = CATEGORY_CLASS[idea.category] || 'issue';
      const candidates = Array.isArray(idea.titleCandidates) ? idea.titleCandidates : [];
      const hasDetails = candidates.length > 0 || !!idea.outline;

      const detailsHtml = hasDetails
        ? '<details class="idea-details">' +
            '<summary>제목 후보 ' + candidates.length + '개 · 아웃라인 보기</summary>' +
            (candidates.length
              ? '<ol class="cand-list">' + candidates.map((c) => '<li>' + escapeHtml(c) + '</li>').join('') + '</ol>'
              : '') +
            (idea.outline ? '<pre class="outline">' + escapeHtml(idea.outline) + '</pre>' : '') +
          '</details>'
        : '';

      const statusButtons = STATUSES.map((s) =>
        '<button type="button" class="status-btn' + (idea.status === s.value ? ' is-active' : '') +
        '" data-action="status" data-status="' + s.value + '"' +
        (idea.status === s.value ? ' aria-pressed="true"' : ' aria-pressed="false"') + '>' + s.label + '</button>'
      ).join('');

      return '<article class="idea-card" data-id="' + idea.id + '">' +
        '<div class="idea-card-head">' +
          '<div class="idea-tags">' +
            '<span class="status-pill ' + escapeHtml(idea.status) + '">' + escapeHtml(idea.statusLabel || STATUS_LABEL[idea.status] || idea.status) + '</span>' +
            '<span class="tag cat-' + catClass + '">' + escapeHtml(idea.category) + '</span>' +
            (idea.sourceKeyword ? '<span class="keyword-chip" title="원본 키워드">🔎 ' + escapeHtml(idea.sourceKeyword) + '</span>' : '') +
          '</div>' +
          '<span class="idea-date">' + escapeHtml(formatDateTime(idea.updatedAt)) + ' 수정</span>' +
        '</div>' +
        '<h3 class="idea-title">' + escapeHtml(idea.title) + '</h3>' +
        (idea.notes ? '<p class="idea-notes">' + escapeHtml(idea.notes) + '</p>' : '') +
        (idea.publishedUrl
          ? '<a class="published-link" href="' + escapeHtml(idea.publishedUrl) + '" target="_blank" rel="noopener noreferrer">발행 글 보기 ↗</a>'
          : '') +
        detailsHtml +
        '<div class="idea-actions">' +
          '<div class="status-switch" role="group" aria-label="상태 변경">' + statusButtons + '</div>' +
          '<div class="action-btns">' +
            '<button type="button" class="btn btn-ghost btn-sm" data-action="copy">📋 마크다운 복사</button>' +
            '<button type="button" class="btn btn-ghost btn-sm" data-action="edit">수정</button>' +
            '<button type="button" class="btn btn-ghost btn-sm danger" data-action="delete">삭제</button>' +
          '</div>' +
        '</div>' +
      '</article>';
    }).join('');
  }

  function findIdea(id) {
    return state.ideas.items.find((i) => String(i.id) === String(id));
  }

  async function handleIdeaAction(event) {
    const target = event.target.closest('[data-action]');
    if (!target) return;
    const action = target.getAttribute('data-action');

    if (action === 'retry-ideas') { loadIdeas(); return; }
    if (action === 'go-trends') { switchTab('trends'); return; }
    if (action === 'reset-filters') {
      state.ideas.status = '전체';
      state.ideas.category = '전체';
      state.ideas.q = '';
      $('idea-category-filter').value = '전체';
      $('idea-search').value = '';
      renderStatusChips();
      loadIdeas();
      return;
    }

    const card = target.closest('.idea-card');
    if (!card) return;
    const idea = findIdea(card.getAttribute('data-id'));
    if (!idea) return;

    if (action === 'status') {
      const nextStatus = target.getAttribute('data-status');
      if (!nextStatus || nextStatus === idea.status || state.busy) return;
      state.busy = true;
      card.querySelectorAll('button').forEach((b) => { b.disabled = true; });
      try {
        await api('/api/ideas/' + idea.id, { method: 'PATCH', body: { status: nextStatus } });
        showToast("상태를 '" + (STATUS_LABEL[nextStatus] || nextStatus) + "'로 바꿨어요.");
        await refreshBoardData();
      } catch (err) {
        showToast(err.message || '상태 변경에 실패했어요.', 'error');
        card.querySelectorAll('button').forEach((b) => { b.disabled = false; });
      } finally {
        state.busy = false;
      }
      return;
    }

    if (action === 'copy') {
      target.disabled = true;
      try {
        const res = await fetch('/api/ideas/' + idea.id + '/markdown');
        if (!res.ok) throw new Error('마크다운을 불러오지 못했어요.');
        const text = await res.text();
        const ok = await copyText(text);
        showToast(ok ? '마크다운을 클립보드에 복사했어요.' : '복사에 실패했어요. 내보내기를 이용해 주세요.', ok ? undefined : 'error');
      } catch (err) {
        showToast(err.message || '복사에 실패했어요.', 'error');
      } finally {
        target.disabled = false;
      }
      return;
    }

    if (action === 'edit') {
      openIdeaModal(idea);
      return;
    }

    if (action === 'delete') {
      if (state.busy) return;
      if (!window.confirm('"' + idea.title + '" 글감을 삭제할까요?\n삭제한 글감은 되돌릴 수 없어요.')) return;
      state.busy = true;
      target.disabled = true;
      try {
        await api('/api/ideas/' + idea.id, { method: 'DELETE' });
        showToast('글감을 삭제했어요.');
        await refreshBoardData();
      } catch (err) {
        showToast(err.message || '삭제에 실패했어요.', 'error');
        target.disabled = false;
      } finally {
        state.busy = false;
      }
    }
  }

  async function exportMarkdown() {
    const btn = $('export-btn');
    btn.disabled = true;
    try {
      const qs = buildIdeaParams().toString();
      const res = await fetch('/api/ideas/export' + (qs ? '?' + qs : ''));
      if (!res.ok) {
        let message = '마크다운 내보내기에 실패했어요.';
        try { const j = await res.json(); if (j && j.message) message = j.message; } catch (e) { /* 무시 */ }
        throw new Error(message);
      }
      const text = await res.text();
      const blob = new Blob([text], { type: 'text/markdown;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const now = new Date();
      const stamp = String(now.getFullYear()) + String(now.getMonth() + 1).padStart(2, '0') + String(now.getDate()).padStart(2, '0');
      const a = document.createElement('a');
      a.href = url;
      a.download = 'blog-ideas-' + stamp + '.md';
      document.body.appendChild(a);
      a.click();
      a.remove();
      setTimeout(() => URL.revokeObjectURL(url), 1500);
      showToast('마크다운 파일을 내려받았어요.');
    } catch (err) {
      showToast(err.message || '내보내기에 실패했어요.', 'error');
    } finally {
      btn.disabled = false;
    }
  }

  /* ── 글감 모달 ───────────────────────────── */
  function fillSelect(select, options) {
    select.innerHTML = options.map((o) => '<option value="' + escapeHtml(o.value) + '">' + escapeHtml(o.label) + '</option>').join('');
  }

  function resetTemplatePreview() {
    const preview = $('template-preview');
    preview.classList.add('is-hidden');
    preview.innerHTML = '';
  }

  function openIdeaModal(idea) {
    const modal = $('idea-modal');
    const isEdit = !!idea;

    $('modal-title').textContent = isEdit ? '글감 수정' : '새 글감';
    $('modal-save').textContent = isEdit ? '수정 저장' : '저장';
    $('idea-id').value = isEdit ? idea.id : '';
    $('idea-title').value = isEdit ? idea.title : '';
    $('idea-category').value = isEdit ? idea.category : (state.ideas.category !== '전체' ? state.ideas.category : '이슈');
    $('idea-status').value = isEdit ? idea.status : 'Idea';
    $('idea-keyword').value = isEdit && idea.sourceKeyword ? idea.sourceKeyword : '';
    $('idea-url').value = isEdit && idea.publishedUrl ? idea.publishedUrl : '';
    $('idea-notes').value = isEdit && idea.notes ? idea.notes : '';

    $('idea-generate').checked = !isEdit;
    $('generate-label').textContent = isEdit ? '제목 후보·아웃라인 템플릿 다시 생성' : '제목 후보·아웃라인 템플릿 자동 생성';
    resetTemplatePreview();

    modal.classList.remove('is-hidden');
    document.body.style.overflow = 'hidden';
    setTimeout(() => $('idea-title').focus(), 30);
  }

  function closeIdeaModal() {
    $('idea-modal').classList.add('is-hidden');
    document.body.style.overflow = '';
  }

  async function previewTemplate() {
    const keyword = ($('idea-keyword').value.trim() || $('idea-title').value.trim());
    const category = $('idea-category').value;
    if (!keyword) {
      showToast('키워드나 제목을 먼저 입력해 주세요.', 'error');
      $('idea-title').focus();
      return;
    }
    const btn = $('preview-template-btn');
    btn.disabled = true;
    try {
      const tpl = await api('/api/ideas/templates', { method: 'POST', body: { keyword: keyword, category: category } });
      const preview = $('template-preview');
      preview.innerHTML =
        '<h4>예상 제목 후보 ' + tpl.titleCandidates.length + '개</h4>' +
        '<ol class="cand-list">' + tpl.titleCandidates.map((c) => '<li>' + escapeHtml(c) + '</li>').join('') + '</ol>' +
        '<h4>아웃라인</h4>' +
        '<pre class="outline">' + escapeHtml(tpl.outline) + '</pre>';
      preview.classList.remove('is-hidden');
    } catch (err) {
      showToast(err.message || '템플릿을 만들지 못했어요.', 'error');
    } finally {
      btn.disabled = false;
    }
  }

  async function submitIdeaForm(event) {
    event.preventDefault();
    const id = $('idea-id').value;
    const isEdit = !!id;
    const title = $('idea-title').value.trim();
    const category = $('idea-category').value;
    const status = $('idea-status').value;
    const sourceKeyword = $('idea-keyword').value.trim();
    const publishedUrl = $('idea-url').value.trim();
    const notes = $('idea-notes').value;
    const generate = $('idea-generate').checked;

    if (!title) {
      showToast('제목을 입력해 주세요.', 'error');
      $('idea-title').focus();
      return;
    }
    if (publishedUrl && !/^https?:\/\/\S+$/i.test(publishedUrl)) {
      showToast('발행 URL은 http:// 또는 https://로 시작하는 주소여야 해요.', 'error');
      $('idea-url').focus();
      return;
    }

    const saveBtn = $('modal-save');
    const originalLabel = saveBtn.textContent;
    saveBtn.disabled = true;
    saveBtn.textContent = '저장 중…';

    try {
      if (isEdit) {
        await api('/api/ideas/' + id, {
          method: 'PUT',
          body: {
            title: title,
            category: category,
            status: status,
            sourceKeyword: sourceKeyword,
            notes: notes,
            publishedUrl: publishedUrl,
            regenerateTemplate: generate
          }
        });
        showToast('글감을 수정했어요.');
      } else {
        await api('/api/ideas', {
          method: 'POST',
          body: {
            title: title,
            category: category,
            status: status,
            sourceKeyword: sourceKeyword || null,
            notes: notes || null,
            publishedUrl: publishedUrl || null,
            generateTemplate: generate
          }
        });
        showToast(generate ? '글감을 저장했어요. 제목 후보와 아웃라인이 생성됐어요.' : '글감을 저장했어요.');
      }
      closeIdeaModal();
      await refreshBoardData();
      renderTrends();
    } catch (err) {
      showToast(err.message || '저장에 실패했어요.', 'error');
    } finally {
      saveBtn.disabled = false;
      saveBtn.textContent = originalLabel;
    }
  }

  /* ── 이벤트 바인딩 & 초기화 ───────────────── */
  function bindEvents() {
    // 탭
    document.querySelectorAll('.tab').forEach((tabBtn) => {
      tabBtn.addEventListener('click', () => switchTab(tabBtn.getAttribute('data-tab')));
    });

    // 트렌드 카테고리 칩
    $('trend-category-chips').addEventListener('click', (e) => {
      const chip = e.target.closest('[data-trend-cat]');
      if (!chip) return;
      const cat = chip.getAttribute('data-trend-cat');
      if (cat === state.trends.category && state.trends.data) return;
      state.trends.category = cat;
      state.trends.data = null;
      state.trends.error = null;
      renderTrendCategoryChips();
      loadTrends(false);
    });

    $('refresh-trends-btn').addEventListener('click', handleRefreshTrends);

    $('trend-list').addEventListener('click', (e) => {
      const target = e.target.closest('[data-action]');
      if (!target) return;
      const action = target.getAttribute('data-action');
      if (action === 'retry-trends') {
        handleRefreshTrends();
      } else if (action === 'save-trend') {
        saveTrendToBoard(target);
      }
    });

    // 상태 필터 칩
    $('status-chips').addEventListener('click', (e) => {
      const chip = e.target.closest('[data-status-filter]');
      if (!chip) return;
      state.ideas.status = chip.getAttribute('data-status-filter');
      renderStatusChips();
      loadIdeas();
    });

    $('idea-category-filter').addEventListener('change', (e) => {
      state.ideas.category = e.target.value;
      loadIdeas();
    });

    $('idea-sort').addEventListener('change', (e) => {
      state.ideas.sort = e.target.value;
      loadIdeas();
    });

    let searchTimer = null;
    $('idea-search').addEventListener('input', (e) => {
      clearTimeout(searchTimer);
      const value = e.target.value;
      searchTimer = setTimeout(() => {
        state.ideas.q = value;
        loadIdeas();
      }, 250);
    });

    $('new-idea-btn').addEventListener('click', () => openIdeaModal(null));
    $('export-btn').addEventListener('click', exportMarkdown);
    $('idea-list').addEventListener('click', handleIdeaAction);

    // 모달
    $('modal-close').addEventListener('click', closeIdeaModal);
    $('modal-cancel').addEventListener('click', closeIdeaModal);
    $('idea-modal').addEventListener('mousedown', (e) => {
      if (e.target === $('idea-modal')) closeIdeaModal();
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && !$('idea-modal').classList.contains('is-hidden')) closeIdeaModal();
    });
    $('preview-template-btn').addEventListener('click', previewTemplate);
    $('idea-form').addEventListener('submit', submitIdeaForm);
  }

  function init() {
    // 셀렉트 옵션 구성
    fillSelect($('idea-category'), CATEGORIES.map((c) => ({ value: c, label: c })));
    fillSelect($('idea-status'), STATUSES);
    fillSelect($('idea-category-filter'), [{ value: '전체', label: '전체 카테고리' }].concat(CATEGORIES.map((c) => ({ value: c, label: c }))));
    fillSelect($('idea-sort'), [
      { value: 'newest', label: '최신순' },
      { value: 'updated', label: '최근 수정순' },
      { value: 'oldest', label: '오래된순' },
      { value: 'title', label: '제목순' }
    ]);
    $('idea-sort').value = 'newest';

    renderTrendCategoryChips();
    renderStatusChips();
    bindEvents();

    if (window.location.hash === '#ideas') switchTab('ideas');

    loadTrends(false);
    refreshBoardData();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
