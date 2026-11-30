const get = id => document.getElementById(id);
const storage = 'racer-cartes-assets-v2';
const files = new Map(racerAssetCards.assets.map(asset => [asset.id, asset]));
const assets = racerAssetCards.cards.map(card => ({ ...files.get(card.id), files: card.files.map(id => files.get(id)) }));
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
  header.append(id, title);
  const tasks = document.createElement('ul');
  tasks.className = 'card-files';
  for (const file of asset.files) {
    const task = document.createElement('li');
    const filename = document.createElement('code');
    filename.textContent = file.filename;
    if (asset.files.length > 1) {
      const label = document.createElement('strong');
      label.textContent = file.state || 'Base';
      task.append(label);
    }
    task.append(filename);
    tasks.append(task);
  }
  const access = document.createElement('a');
  access.className = 'card-access';
  access.href = `asset.html?a=${encodeURIComponent(asset.id)}`;
  const qr = new Image(328, 328);
  qr.src = asset.qr;
  qr.alt = '';
  access.append(qr);
  access.setAttribute('aria-label', `Fitxa de ${asset.title}`);
  card.append(header, tasks, access);
  return card;
}

const filter = get('card-type');
const search = get('card-search');
const draw = get('draw');
const undo = get('undo');
const output = get('drawn-card');
const cards = new Map(assets.map(asset => [asset.id, cardFor(asset)]));
const categories = new Map([['3D', get('deck-3d')], ['UI', get('deck-ui')]]);
for (const [id, card] of cards) categories.get(byId.get(id).type).querySelector('.mission-grid').append(card);
let drawn = [];
try {
  const saved = JSON.parse(localStorage.getItem(storage) ?? '[]');
  if (Array.isArray(saved)) drawn = [...new Set(saved.filter(id => byId.has(id)))];
} catch {}

function visibleAssets() {
  const normalize = text => text.toLocaleLowerCase('ca').normalize('NFD').replace(/\p{Diacritic}/gu, '');
  const query = normalize(search.value.trim());
  return assets.filter(asset => (!filter.value || asset.type === filter.value)
    && normalize([asset.title, asset.group, ...asset.files.map(file => file.filename)].join(' ')).includes(query));
}

function update() {
  const visible = visibleAssets();
  const visibleIds = new Set(visible.map(asset => asset.id));
  const pending = visible.filter(asset => !drawn.includes(asset.id));
  for (const [id, card] of cards) {
    card.hidden = !visibleIds.has(id);
    card.dataset.drawn = String(drawn.includes(id));
  }
  for (const [type, section] of categories) section.hidden = !visible.some(asset => asset.type === type);
  const latest = byId.get(drawn.at(-1));
  output.replaceChildren(...(latest ? [cardFor(latest)] : []));
  output.hidden = !latest;
  draw.disabled = !pending.length;
  undo.disabled = !latest;
  get('deck-progress').textContent = `${visible.length} cartes visibles · ${pending.length} disponibles per sortejar`;
  get('deck-empty').hidden = visible.length > 0;
  try { localStorage.setItem(storage, JSON.stringify(drawn)); } catch {}
}

for (const field of [filter, search]) field.addEventListener('input', update);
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
