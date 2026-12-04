'use strict';
const $ = selector => document.querySelector(selector);
// Resolve shared assets and page links from this script, on both public routes.
const scriptUrl = new URL(document.currentScript.src);
const iconSprite = new URL('assets/lucide.svg', scriptUrl).href;
const icon = name => `<svg class="icon" aria-hidden="true"><use href="${iconSprite}#i-${name}"/></svg>`;
const menu = $('.menu-button'), nav = $('#main-nav');
function closeMenu() {
  if (!menu || !nav) return;
  menu.setAttribute('aria-expanded', 'false');
  menu.setAttribute('aria-label', 'Abrir menu');
  nav.classList.remove('is-open');
}
menu?.addEventListener('click', () => {
  const expanded = menu.getAttribute('aria-expanded') !== 'true';
  menu.setAttribute('aria-expanded', String(expanded));
  menu.setAttribute('aria-label', expanded ? 'Fechar menu' : 'Abrir menu');
  nav.classList.toggle('is-open', expanded);
});
nav?.querySelectorAll('a').forEach(link => link.addEventListener('click', closeMenu));
document.addEventListener('click', event => { if (!event.target.closest('.site-header')) closeMenu(); });
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;
  if (nav?.classList.contains('is-open')) { closeMenu(); menu.focus(); }
  if ($('.search-results') && !$('.search-results').hidden) { $('.search-results').hidden = true; $('#search').focus(); }
});
const theme = $('.theme-button');
function updateThemeButton() {
  if (!theme) return;
  const dark = document.documentElement.dataset.theme === 'dark';
  theme.innerHTML = icon(dark ? 'sun' : 'moon');
  theme.setAttribute('aria-label', dark ? 'Ativar modo claro' : 'Ativar modo escuro');
}
theme?.addEventListener('click', () => {
  window.saguiPreferences?.setTheme(document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark');
  updateThemeButton();
});
new MutationObserver(updateThemeButton).observe(document.documentElement, {attributes:true, attributeFilter:['data-theme']});
updateThemeButton();
$('.testimonial-toggle')?.addEventListener('click', event => {
  const open = event.currentTarget.getAttribute('aria-expanded') !== 'true';
  event.currentTarget.setAttribute('aria-expanded', String(open));
  $('#depoimentos').hidden = !open;
  if (open) $('#depoimentos').scrollIntoView({block:'center', behavior:matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'});
});
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
const carousel = $('.carousel-toggle');
const automaticCarousel = $('.partners[data-carousel-autoplay="true"]');
function pauseCarousel(paused) {
  if (!carousel) return;
  $('.partners').classList.toggle('is-paused', paused);
  $('.partners').classList.toggle('is-playing', !paused);
  if (!paused) $('.partners').classList.add('motion-enabled');
  carousel.setAttribute('aria-pressed', String(paused));
  carousel.innerHTML = icon(paused ? 'play' : 'pause') + `<span>${paused ? 'Reproduzir' : 'Pausar'}</span><span class="sr-only"> carrossel de escolas</span>`;
}
function adaptMotion() {
  // This selected design explicitly requests continuous, control-free playback.
  if (automaticCarousel) {
    automaticCarousel.classList.remove('is-paused');
    automaticCarousel.classList.add('is-playing', 'motion-enabled');
    return;
  }
  if (!carousel) return;
  // Keep the control available so the visitor can explicitly allow motion.
  carousel.hidden = false;
  $('.partners').classList.remove('motion-enabled');
  pauseCarousel(reducedMotion.matches);
}
carousel?.addEventListener('click', () => pauseCarousel(carousel.getAttribute('aria-pressed') !== 'true'));
reducedMotion.addEventListener('change', adaptMotion);
adaptMotion();
const searchItems = [
  ['Sobre nós', 'A empresa SaguiLearn e a nossa missão.', '../empresa.html'],
  ['Contacto', 'Fale com a SaguiLearn.', '../contactos.html'],
  ['Planificação de aulas', 'Objetivos, atividades e preparação das aulas.', '#recurso-1'],
  ['Materiais da turma', 'Partilhar texto e ligações com os alunos.', '#recurso-2'],
  ['Calendário escolar', 'Aulas, reuniões e eventos da escola.', '#recurso-3'],
  ['Suporte', 'Pedidos e acompanhamento de ajuda.', '#recurso-4'],
  ['Planos e preços', 'Essencial 1 750 €, Profissional 2 950 €, Institucional 4 000 €.', '#planos'],
  ['Dúvidas frequentes', 'Adesão, alunos, preços e apoio.', '#duvidas'],
  ['Entrar na plataforma', 'Aceder à conta SchoolGether.', '../app/?view=entrar']
];
const normalize = text => text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('pt-PT');
$('.site-search')?.addEventListener('submit', event => {
  event.preventDefault();
  const query = $('#search').value.trim(), results = $('.search-results');
  results.hidden = false;
  const matches = query ? searchItems.filter(item => normalize(item.slice(0,2).join(' ')).includes(normalize(query))) : [];
  $('.search-status').textContent = !query ? 'Escreva um termo para pesquisar, como planos, calendário ou materiais.' : matches.length ? `${matches.length} resultado${matches.length === 1 ? '' : 's'} para “${query}”.` : `Não encontrámos resultados para “${query}”. Experimente planos, calendário ou contacto.`;
  const list = results.querySelector('ul');
  list.replaceChildren();
  matches.forEach(([title, description, href]) => {
    const li = document.createElement('li'), a = document.createElement('a'), strong = document.createElement('strong'), span = document.createElement('span');
    strong.textContent = title; span.textContent = description;
    a.href = href.startsWith('#') ? href : new URL(href, scriptUrl).href;
    a.append(strong,span); li.append(a); list.append(li);
    a.addEventListener('click', () => { results.hidden = true; });
  });
});
$('.close-search')?.addEventListener('click', () => { $('.search-results').hidden = true; $('#search').focus(); });
