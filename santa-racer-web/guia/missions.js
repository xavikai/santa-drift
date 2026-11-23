const missions = [
  { title: 'Botó principal', model: 'conductor-pare-noel', files: ['boto-principal.png', 'boto-principal-hover.png', 'boto-principal-premut.png'], goal: 'Distingeix l’acció principal en passar-hi el ratolí i en prémer-la.' },
  { title: 'Botó secundari', model: 'conductor-mare-noel', files: ['boto-secundari.png', 'boto-secundari-hover.png', 'boto-secundari-premut.png'], goal: 'Dona prioritat al botó principal i mantén visible el text del secundari.' },
  { title: 'Fletxes del garatge', model: 'conductor-elf', files: ['boto-fletxa-esquerra.png', 'boto-fletxa-dreta.png'], goal: 'Les dues fletxes han de tenir el mateix pes visual i indicar bé cada direcció.' },
  { title: 'Taula de resultats', model: 'conductor-ninot-de-neu', files: ['panell-resultats.png', 'fila-resultat.png', 'fila-resultat-jo.png'], goal: 'Destaca la fila del jugador i comprova com s’estiren les vores amb 9-slice.' },
  { title: 'Regals al marcador', model: 'conductor-caganer', files: ['panell-hud.png', 'icona-regal.png'], goal: 'Fes llegible el marcador sobre fons clar i fosc. El regal s’ha de reconèixer a mida petita.' },
  { title: 'Compte enrere', model: 'conductor-tio', files: ['compte-3.png', 'compte-2.png', 'compte-1.png', 'compte-som-hi.png'], goal: 'Aplica un disseny coherent a tota la seqüència i comprova que els números es llegeixen de seguida.' },
  { title: 'Gas i fre al mòbil', model: 'conductor-rei-melcior', files: ['tactil-gas.png', 'tactil-gas-premut.png', 'tactil-fre.png', 'tactil-fre-premut.png'], goal: 'Distingeix els dos controls i fes visible quan cadascun està premut.' },
  { title: 'Icones d’habilitat', model: 'conductor-08', files: ['icona-habilitat-escut.png', 'icona-habilitat-bola.png', 'icona-habilitat-galetes.png'], goal: 'Usa un mateix estil visual i una silueta diferent per reconèixer cada habilitat.' },
  { title: 'Girs al mòbil', model: 'animal-ren', files: ['tactil-esquerra.png', 'tactil-esquerra-premut.png', 'tactil-dreta.png', 'tactil-dreta-premut.png'], goal: 'Comprova amb els polzes que els estats normals i premuts es reconeixen bé.' },
  { title: 'Control d’alçada', model: 'animal-husky', files: ['tactil-alcada.png', 'tactil-alcada-boto.png', 'tactil-alcada-boto-premut.png'], goal: 'Distingeix el carril del mànec i comprova que el mànec es veu en arrossegar-lo.' },
  { title: 'Pausa i retorn a la pista', model: 'animal-camell', files: ['boto-rodo.png', 'icona-pausa.png', 'tactil-recupera.png'], goal: 'Diferencia una pausa d’una recol·locació i revisa els controls en escriptori i mòbil.' }
];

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
  id.textContent = `Carta ${String(mission.number).padStart(2, '0')}`;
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
  const links = document.createElement('div');
  links.className = 'links';
  const modelLink = document.createElement('a');
  modelLink.href = `index.html?model=${encodeURIComponent(mission.model)}#model-tool-title`;
  modelLink.textContent = 'Fitxa 3D';
  const uiLink = document.createElement('a');
  uiLink.href = `index.html?ui=${encodeURIComponent(mission.files[0])}#ui-tool-title`;
  uiLink.textContent = 'Fitxa de la UI';
  links.append(modelLink, uiLink);
  card.append(model, interfaceAsset, goal, checks, links);
  return card;
}

function setupDeck() {
  const models = new Map(racerCatalog.models.map(asset => [asset.slug, asset]));
  const uiFiles = new Set(racerCatalog.ui.flatMap(piece => Object.values(piece.files)));
  const assignedUi = missions.flatMap(mission => mission.files);
  if (new Set(missions.map(mission => mission.model)).size !== models.size ||
      assignedUi.length !== new Set(assignedUi).size ||
      missions.some(mission => !models.has(mission.model) || mission.files.some(file => !uiFiles.has(file)))) {
    throw new Error('Invalid mission assets');
  }
  const deck = missions.map((mission, index) => ({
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
