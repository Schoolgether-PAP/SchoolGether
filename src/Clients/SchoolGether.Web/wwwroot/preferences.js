// Shared by the public pages and the application. Contains presentation preferences only.
(() => {
  const root = document.documentElement;
  const key = 'saguilearn.appearance';
  const system = matchMedia('(prefers-color-scheme: dark)');
  let theme = 'system', collapsed = false;
  try {
    const saved = JSON.parse(localStorage.getItem(key) || '{}');
    if (['light', 'dark', 'system'].includes(saved.theme)) theme = saved.theme;
    collapsed = saved.collapsed === true;
  } catch { /* Browser storage can be unavailable. Preferences still work for this page. */ }
  function apply() {
    root.dataset.theme = theme === 'system' ? (system.matches ? 'dark' : 'light') : theme;
    root.dataset.sidebar = collapsed ? 'collapsed' : 'expanded';
    root.style.colorScheme = root.dataset.theme;
    document.querySelectorAll('.appearance-control').forEach(control => {
      control.dataset.preference = theme;
      const select = control.querySelector('select');
      if (select) select.value = theme;
    });
  }
  function save() {
    apply();
    try { localStorage.setItem(key, JSON.stringify({theme, collapsed})); } catch { }
  }
  window.saguiPreferences = {
    get: () => ({theme, collapsed}),
    setTheme(value) { if (['light', 'dark', 'system'].includes(value)) { theme = value; save(); } },
    toggleSidebar() { collapsed = !collapsed; save(); return collapsed; }
  };
  system.addEventListener('change', apply);
  addEventListener('storage', e => {
    if (e.key !== key) return;
    try {
      const saved = JSON.parse(e.newValue || '{}');
      theme = ['light', 'dark', 'system'].includes(saved.theme) ? saved.theme : 'system';
      collapsed = saved.collapsed === true;
      apply();
    } catch { }
  });
  apply();
  document.addEventListener('DOMContentLoaded', () => {
    if (!document.body.classList.contains('company-site')) return;
    const nav = document.querySelector('.main-nav');
    if (!nav) return;
    const label = document.createElement('label');
    label.className = 'appearance-control';
    label.title = 'Aspeto do site';
    const symbol = document.createElement('span');
    symbol.className = 'appearance-symbol';
    symbol.setAttribute('aria-hidden', 'true');
    symbol.innerHTML = '<svg class="theme-light" viewBox="0 0 24 24"><circle cx="12" cy="12" r="4"/><path d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5"/></svg><svg class="theme-dark" viewBox="0 0 24 24"><path d="M20.5 14A9 9 0 0 1 10 3.5 9 9 0 1 0 20.5 14Z"/></svg><svg class="theme-system" viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="13" rx="2"/><path d="M8 21h8m-4-4v4"/></svg>';
    label.append(symbol);
    const select = document.createElement('select');
    select.setAttribute('aria-label', 'Aspeto do site');
    for (const [value, text] of [['system','Automático'],['light','Claro'],['dark','Escuro']]) {
      const option = document.createElement('option'); option.value = value; option.textContent = text;
      select.append(option);
    }
    select.value = theme;
    select.addEventListener('change', () => window.saguiPreferences.setTheme(select.value));
    label.append(select); nav.after(label);
    apply();
  });
})();
