// Conservar os links anteriores sem perder parâmetros de adesão.
const requestedView = new URLSearchParams(location.search).get('view');
if (['area', 'entrar', 'aderir'].includes(requestedView)) {
  const target = new URL('app/', location.href);
  target.search = location.search;
  target.hash = location.hash;
  location.replace(target.href);
}

// Keep links from the previous public homepage useful after the chosen redesign.
if (document.body.classList.contains('homepage')) {
  const aliases = { '#inicio':'#home', '#produto':'#servicos', '#funcionalidades':'#servicos', '#demonstracao':'#servicos', '#quem-somos':'#home' };
  function resolvePublicAnchor() {
    const target = aliases[location.hash];
    if (!target) return;
    history.replaceState(null, '', target);
    document.querySelector(target)?.scrollIntoView();
  }
  addEventListener('hashchange', resolvePublicAnchor);
  resolvePublicAnchor();
}
