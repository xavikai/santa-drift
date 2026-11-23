const get = id => document.getElementById(id);
const storage = 'racer-cartes-onze-v1';

function cardFor(mission) {
  const card = document.createElement('article');
  card.className = 'mission-card';
  card.dataset.kind = mission.isAnimal ? 'animal' : 'character';
  const header = document.createElement('header');
  const heading = document.createElement('div');
  const id = document.createElement('p');
  id.className = 'card-id';
  const number = String(mission.number).padStart(2, '0');
  id.textContent = `Carta ${number}`;
  const title = document.createElement('h3');
  title.textContent = mission.title;
  heading.append(id, title);
  const image = new Image();
  image.src = `assets/models/${mission.model}.webp`;
  image.alt = '';
  image.width = 440;
  image.height = 320;
  header.append(heading, image);
  card.append(header);

  const descriptor = mission.isAnimal ? 'Animal' : `Personatge ${mission.number}`;
  const model = document.createElement('p');
  const modelLabel = document.createElement('strong');
  modelLabel.textContent = `3D · ${descriptor}`;
  const suffix = document.createElement('code');
  suffix.textContent = mission.model;
  model.append(modelLabel, suffix, mission.isAnimal
    ? 'Conserva el rig i comprova que l’animal mou les potes al joc.'
    : 'Inventa el nom i l’aspecte. Adjunta el TXT amb el nom del garatge.');
  const interfaceAsset = document.createElement('p');
  const interfaceLabel = document.createElement('strong');
  interfaceLabel.textContent = 'UI · Fitxers';
  interfaceAsset.append(interfaceLabel);
  for (const filename of mission.files) {
    const file = document.createElement('code');
    file.textContent = filename;
    interfaceAsset.append(file);
  }
  const goal = document.createElement('p');
  goal.textContent = mission.goal;
  const checks = document.createElement('p');
  checks.className = 'checks';
  checks.textContent = '□ Prototip  □ Fitxers  □ Prova al joc';
  const access = document.createElement('div');
  access.className = 'card-access';
  const qr = document.createElement('a');
  const guide = `index.html?c=${number}`;
  qr.className = 'card-qr';
  qr.href = guide;
  const code = new Image(369, 369);
  code.src = `assets/qr/carta-${number}.png`;
  code.alt = `Obre la guia de la carta ${number}`;
  qr.append(code);
  const links = document.createElement('div');
  links.className = 'links';
  const modelLink = document.createElement('a');
  modelLink.href = `${guide}#models`;
  modelLink.textContent = 'Fitxa 3D';
  const uiLink = document.createElement('a');
  uiLink.href = `${guide}#interficie`;
  uiLink.textContent = 'Fitxa de la UI';
  links.append(modelLink, uiLink);
  const caption = document.createElement('span');
  caption.className = 'qr-caption';
  caption.textContent = 'Escaneja per obrir la teva missió';
  access.append(qr, caption, links);
  card.append(model, interfaceAsset, goal, checks, access);
  return card;
}

function setupDeck() {
  const models = new Map(racerCatalog.models.map(asset => [asset.slug, asset]));
  const uiFiles = new Set(racerCatalog.ui.flatMap(piece => Object.values(piece.files)));
  const assignedUi = racerMissions.flatMap(mission => mission.files);
  if (new Set(racerMissions.map(mission => mission.model)).size !== models.size ||
      assignedUi.length !== new Set(assignedUi).size ||
      racerMissions.some(mission => !models.has(mission.model) || mission.files.some(file => !uiFiles.has(file)))) {
    throw new Error('Invalid mission assets');
  }
  const deck = racerMissions.map((mission, index) => ({
    ...mission, number: index + 1, isAnimal: models.get(mission.model).group === 'Animals'
  }));
  let drawn = [];
  try {
    const saved = JSON.parse(localStorage.getItem(storage) ?? '[]');
    if (Array.isArray(saved)) drawn = [...new Set(saved.filter(number => Number.isInteger(number) && deck[number - 1]))];
  } catch {}
  const drawer = get('draw');
  const undo = get('undo');
  const output = get('drawn-card');
  const cards = deck.map(mission => cardFor(mission));
  get('deck').append(...cards);
  get('print').addEventListener('click', () => window.print());
  drawer.addEventListener('click', () => {
    const pending = deck.filter(mission => !drawn.includes(mission.number));
    if (!pending.length) return;
    drawn.push(pending[Math.floor(Math.random() * pending.length)].number);
    update();
  });
  undo.addEventListener('click', () => {
    drawn.pop();
    update();
  });
  update();

  function update() {
    const remaining = deck.length - drawn.length;
    const latest = deck[drawn.at(-1) - 1];
    const label = remaining === 1 ? 'Queda 1 carta per treure.' : `Queden ${remaining} cartes per treure.`;
    get('deck-progress').textContent = latest ? `Carta treta: ${latest.number}. ${label}` : label;
    drawer.disabled = remaining === 0;
    undo.disabled = drawn.length === 0;
    output.replaceChildren(...(latest ? [cardFor(latest)] : []));
    output.hidden = !latest;
    for (const [index, card] of cards.entries()) card.dataset.drawn = String(drawn.includes(index + 1));
    try { localStorage.setItem(storage, JSON.stringify(drawn)); } catch {}
  }
}

try {
  setupDeck();
} catch {
  get('draw').disabled = get('print').disabled = get('undo').disabled = true;
  const error = get('deck-error');
  error.textContent = 'No s’han pogut carregar totes les cartes. Torna a obrir la guia completa.';
  error.hidden = false;
}
