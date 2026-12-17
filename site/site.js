'use strict';

const menu = document.querySelector('.menu');
const nav = document.querySelector('nav');
const links = Array.from(nav.querySelectorAll('a'));
const sections = links.map(link => document.querySelector(link.hash));

function toggleMenu(isOpen) {
  nav.classList.toggle('open', isOpen);
  menu.setAttribute('aria-expanded', String(isOpen));
  menu.setAttribute('aria-label', isOpen ? '收起导航' : '展开导航');
  menu.querySelector('use').setAttribute('href', isOpen ? '#cross' : '#bars');
}
menu.addEventListener('click', () => toggleMenu(!nav.classList.contains('open')));
document.addEventListener('click', e => {
  if (nav.classList.contains('open') && !menu.contains(e.target)) toggleMenu(false);
});

let activeSection = -1;
function updateNav() {
  const index = sections.reduce((i, section, j) =>
    section.getBoundingClientRect().top < innerHeight * 0.35 ? j : i, 0);
  if (index === activeSection) return;
  activeSection = index;
  links.forEach((link, i) => {
    if (i === index) link.setAttribute('aria-current', 'location');
    else link.removeAttribute('aria-current');
  });
}
window.addEventListener('scroll', updateNav, {passive: true});
updateNav();

const choices = document.querySelector('.choices');
const tabs = Array.from(choices.querySelectorAll('[role="tab"]'));
const panel = document.querySelector('.preview');
const thumb = panel.querySelector('img');
const caption = document.createElement('p');
caption.className = 'caption';
panel.prepend(caption);
const dialog = document.querySelector('dialog');
const large = dialog.querySelector('.big');
const zoom = document.querySelector('.zoom');
let current = 0;

function select(index, focus = false) {
  current = (index + tabs.length) % tabs.length;
  const tab = tabs[current];
  tabs.forEach((item, i) => {
    item.setAttribute('aria-selected', String(i === current));
    item.tabIndex = i === current ? 0 : -1;
  });
  if (focus) tab.focus({preventScroll: true});
  panel.setAttribute('aria-labelledby', tab.id);
  caption.textContent = tab.querySelector('small').textContent;
  for (const img of [thumb, large]) {
    const src = 'assets/' + tab.id + '.webp';
    if (img.getAttribute('src') !== src) img.src = src;
    img.alt = tab.dataset.title + '客户端截图';
  }
  dialog.querySelector('strong').textContent = tab.dataset.title;
  document.querySelectorAll('.pager output').forEach(item => {
    item.textContent = (current + 1) + ' / ' + tabs.length;
  });
}
tabs.forEach((tab, i) => tab.addEventListener('click', () => select(i)));
document.querySelectorAll('[data-step]').forEach(btn =>
  btn.addEventListener('click', () => select(current + Number(btn.dataset.step))));

zoom.addEventListener('click', () => dialog.showModal());
dialog.querySelector('.close').addEventListener('click', () => dialog.close());
dialog.addEventListener('click', e => {
  if (e.target !== dialog) return;
  const area = dialog.getBoundingClientRect();
  if (e.clientX < area.left || e.clientX > area.right ||
      e.clientY < area.top || e.clientY > area.bottom) dialog.close();
});
document.addEventListener('keydown', e => {
  if (!dialog.open && e.key === 'Escape' && nav.classList.contains('open')) {
    toggleMenu(false);
    menu.focus();
  }
  if (!dialog.open && !choices.contains(e.target)) return;
  const keys = {ArrowRight: current + 1, ArrowLeft: current - 1, Home: 0, End: tabs.length - 1};
  if (choices.getAttribute('aria-orientation') === 'vertical' && !dialog.open) {
    keys.ArrowDown = current + 1;
    keys.ArrowUp = current - 1;
  }
  if (Object.hasOwn(keys, e.key)) {
    e.preventDefault();
    select(keys[e.key], !dialog.open);
  }
});

function resize() {
  choices.setAttribute('aria-orientation', innerWidth <= 960 ? 'horizontal' : 'vertical');
  if (innerWidth > 800 && nav.classList.contains('open')) toggleMenu(false);
  updateNav();
}
window.addEventListener('resize', resize);
resize();
select(0);
