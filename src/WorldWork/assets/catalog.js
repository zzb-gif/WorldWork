(() => {
  const query = document.querySelector('#query');
  if (!query) {
    const back = document.querySelector('#back');
    const from = new URLSearchParams(location.search).get('from');
    if (back && from) {
      const value = new URLSearchParams(from);
      const allowed = new URLSearchParams();
      for (const k of ['q', 'field', 'mode']) if (value.get(k)) allowed.set(k, value.get(k).slice(0,80));
      back.href = 'index.html?' + allowed + '#directory';
      for (const a of document.querySelectorAll('.more a')) a.search = new URLSearchParams({from: allowed.toString()});
    }
    return;
  }
  const cards = [...document.querySelectorAll('.card')];
  const filters = [...document.querySelectorAll('.filters button')];
  const mode = document.querySelector('#mode');
  const normalize = s => s.normalize('NFKC').toLowerCase().replace(/\s+/g,'');
  const index = cards.map(c => normalize(c.textContent + c.dataset.search));
  const params = new URLSearchParams(location.search);
  let field = filters.find(b => b.dataset.field === params.get('field'))?.dataset.field || '';
  query.value = (params.get('q') || '').slice(0,80);
  mode.value = params.get('mode') || '';
  if (mode.selectedIndex < 0) mode.value = '';
  function update() {
    const state = new URLSearchParams();
    if (query.value.trim()) state.set('q', query.value.trim());
    if (field) state.set('field', field);
    if (mode.value) state.set('mode', mode.value);
    const url = new URL(location.href);
    url.search = state;
    if (location.protocol !== 'file:') history.replaceState(null, '', url);
    const terms = query.value.trim().split(/\s+/).map(normalize);
    let count = 0;
    filters.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.field === field)));
    cards.forEach((c,i) => {
      c.hidden = Boolean((field && c.dataset.field !== field) || (mode.value && c.dataset.mode !== mode.value) || !terms.every(t => index[i].includes(t)));
      c.search = state.size ? new URLSearchParams({from:state.toString()}) : '';
      if (!c.hidden) count++;
    });
    document.querySelector('#count').textContent = count;
    document.querySelector('#empty').hidden = count !== 0;
  }
  filters.forEach(b => b.addEventListener('click', () => {field = b.dataset.field; update();}));
  query.addEventListener('input', update);
  mode.addEventListener('change', update);
  document.querySelector('#reset').addEventListener('click', () => {
    query.value = field = mode.value = ''; update(); filters[0].focus();
  });
  document.addEventListener('keydown', e => {
    if (e.key === '/' && !e.ctrlKey && !e.metaKey && !e.altKey && e.target !== query) {
      e.preventDefault(); query.focus();
    }
  });
  update();
  document.documentElement.classList.add('js');
})();
