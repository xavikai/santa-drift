const get = id => document.getElementById(id);
const storage = 'racer-cartes-assets-v1';
const assets = racerAssetCards.assets;
const byId = new Map(assets.map(asset => [asset.id, asset]));

function cardFor(asset) {
  const card = document.createElement('article');
  card.className = 'mission-card';
  card.dataset.kind = asset.type;
  card.dataset.asset = asset.id;
  const header = document.createElement('header');
  const id = document.createElement('p');
  id.className = 'card-id';
  id.textContent = `${asset.type} · ${asset.group}`;
  const title = document.createElement('h3');
  title.textContent = asset.title;
  const file = document.createElement('code');
  file.textContent = asset.filename;
  header.append(id, title, file);
  const access = document.createElement('a');
  access.className = 'card-access';
  access.href = `asset.html?a=${encodeURIComponent(asset.id)}`;
  const qr = new Image(328, 328);
  qr.src = asset.qr;
  qr.alt = '';
  const label = document.createElement('span');
  label.textContent = 'Obre la fitxa';
  access.append(qr, label);
  access.setAttribute('aria-label', `Obre la fitxa de ${asset.title}`);
  card.append(header, access);
  return card;
}

const filter = get('card-type');
const search = get('card-search');
const draw = get('draw');
const undo = get('undo');
const output = get('drawn-card');
const print = get('print');
const cards = new Map(assets.map(asset => [asset.id, cardFor(asset)]));
get('deck').append(...cards.values());
let drawn = [];
try {
  const saved = JSON.parse(localStorage.getItem(storage) ?? '[]');
  if (Array.isArray(saved)) drawn = [...new Set(saved.filter(id => byId.has(id)))];
} catch {}

function visibleAssets() {
  const normalize = text => text.toLocaleLowerCase('ca').normalize('NFD').replace(/\p{Diacritic}/gu, '');
  const query = normalize(search.value.trim());
  return assets.filter(asset => (!filter.value || asset.type === filter.value)
    && normalize(`${asset.title} ${asset.filename} ${asset.group}`).includes(query));
}

function update() {
  const visible = visibleAssets();
  const visibleIds = new Set(visible.map(asset => asset.id));
  const pending = visible.filter(asset => !drawn.includes(asset.id));
  for (const [id, card] of cards) {
    card.hidden = !visibleIds.has(id);
    card.dataset.drawn = String(drawn.includes(id));
  }
  const latest = byId.get(drawn.at(-1));
  output.replaceChildren(...(latest ? [cardFor(latest)] : []));
  output.hidden = !latest;
  draw.disabled = !pending.length;
  undo.disabled = !latest;
  print.disabled = !visible.length;
  get('deck-progress').textContent = `${visible.length} cartes visibles · ${pending.length} disponibles per sortejar`;
  get('deck-empty').hidden = visible.length > 0;
  try { localStorage.setItem(storage, JSON.stringify(drawn)); } catch {}
}

for (const field of [filter, search]) field.addEventListener('input', update);
print.addEventListener('click', async () => {
  const qrs = [...get('deck').querySelectorAll('.mission-card:not([hidden]) img')];
  await Promise.allSettled(qrs.map(img => img.decode()));
  window.print();
});
draw.addEventListener('click', () => {
  const available = visibleAssets().filter(asset => !drawn.includes(asset.id));
  if (available.length) drawn.push(available[Math.floor(Math.random() * available.length)].id);
  update();
});
undo.addEventListener('click', () => {
  drawn.pop();
  update();
});
update();
