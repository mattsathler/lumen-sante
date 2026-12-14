const params = new URLSearchParams(location.search);
const exportMode = params.get('export');
if (exportMode) document.documentElement.classList.add(`export-${exportMode}`);

const pages = [...document.querySelectorAll('.page')];
let pendingHide;

function show(id) {
  const target = document.getElementById(id);
  const current = pages.find(page => page.classList.contains('is-active'));
  if (!target || target === current) return;

  clearTimeout(pendingHide);
  document.querySelector('.phone').classList.toggle('is-app-open', id !== 'home');
  target.hidden = false;
  target.classList.remove('is-leaving');
  void target.offsetWidth;
  target.classList.add('is-active');
  if (current) current.classList.add('is-leaving');

  pendingHide = setTimeout(() => {
    if (current) {
      current.classList.remove('is-active', 'is-leaving');
      current.hidden = true;
    }
    target.classList.remove('is-leaving');
  }, 340);
}

document.querySelectorAll('[data-page]').forEach(button => {
  button.addEventListener('click', () => show(button.dataset.page));
});
document.querySelector('.home-indicator').addEventListener('click', () => show('home'));
document.addEventListener('keydown', event => {
  if (event.key === 'Escape') show('home');
});

function tick() {
  const now = new Date();
  const time = now.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  document.getElementById('time').textContent = time;
  document.getElementById('home-time').textContent = time;
  document.getElementById('home-date').textContent = now.toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' });
  document.getElementById('clock-time').textContent = time;
  document.getElementById('date').textContent = now.toLocaleDateString('pt-BR', { dateStyle: 'full' });
}

tick();
setInterval(tick, 1000);
