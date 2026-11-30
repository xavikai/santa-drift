const get = id => document.getElementById(id);
const id = new URLSearchParams(location.search).get('a');
const asset = racerAssetCards.assets.find(card => card.id === id);
const card = racerAssetCards.cards.find(card => card.files.includes(id));

function addSpec(label, value) {
  if (!value) return;
  const row = document.createElement('div');
  const term = document.createElement('dt');
  const description = document.createElement('dd');
  term.textContent = label;
  description.textContent = value;
  row.append(term, description);
  get('asset-specs').append(row);
}

function addStep(label, text) {
  const item = document.createElement('li');
  const title = document.createElement('h3');
  const body = document.createElement('p');
  title.textContent = label;
  body.textContent = text;
  item.append(title, body);
  get('asset-steps').append(item);
}

function prepareName() {
  get('asset-name').hidden = false;
  const driver = get('asset-driver');
  driver.addEventListener('input', () => driver.setCustomValidity(''));
  get('asset-name-form').addEventListener('submit', event => {
    event.preventDefault();
    const name = driver.value.trim();
    if (!name || /[\p{Cc}\p{Cf}\p{Zl}\p{Zp}<>]/u.test(name)) {
      driver.setCustomValidity('Escriu el nom en una sola línia i sense etiquetes.');
      driver.reportValidity();
      return;
    }
    const link = document.createElement('a');
    link.download = `${get('asset-prefix').value}-${asset.filename.slice(0, -4)}.txt`;
    link.href = URL.createObjectURL(new Blob([name + '\n'], { type: 'text/plain;charset=utf-8' }));
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 1000);
  });
}

function modelSteps() {
  addSpec('Alçada de referència (±15 %)', asset.height + ' m');
  addSpec('Dimensions de referència', asset.size && asset.size + ' m');
  addSpec('Triangles màxims', asset.triangles);
  addSpec('Pes màxim', asset.weight + ' KB');
  addSpec('Esquelet', asset.rig || 'Peça rígida');
  addStep('Modela amb la referència', 'Importa el GLB a Blender. Conserva l’escala, l’orientació i l’origen del model de partida. Si té esquelet, conserva els noms dels ossos i comprova la deformació.');
  addStep('Aplica la paleta', 'Fes servir un sol material amb la paleta oficial a Base Color i interpolació Closest. Col·loca les UV dins de les caselles de color.');
  get('asset-palette').href = racerAssetCards.palette;
  get('asset-palette').hidden = false;
  if (asset.kind === 'Adorns') {
    addStep('Prova l’ornament al trineu', 'Incorpora’l al GLB complet del trineu i selecciona el trineu al garatge de Unity.');
    return;
  }
  const companion = asset.kind === 'Conductors' ? ' Desa-hi el TXT amb el mateix nom base que el GLB.' : '';
  addStep('Exporta i comprova', `Exporta la selecció com a glTF Binary amb +Y Up. Desa un fitxer com ara 3d-garcia-marta-${asset.filename} a ${asset.folder}.${companion} Executa Santa Drift › Alumnat › Comprova els assets i fes una prova al joc.`);
  if (asset.kind === 'Conductors') prepareName();
}

async function previewFont() {
  try {
    const font = await new FontFace('ReferenceFont', `url("${asset.reference}")`).load();
    document.fonts.add(font);
    get('asset-font').hidden = false;
  } catch {}
}

function uiSteps() {
  const locationLink = get('asset-location');
  locationLink.href = `ubicacions-ui.html?a=${encodeURIComponent(asset.id)}`;
  locationLink.hidden = false;
  addSpec('Mida del llenç', asset.dimensions);
  addSpec('Estat', asset.state);
  addSpec('On surt', asset.where);
  addSpec('Adaptació', asset.fit);
  if (asset.dimensions) {
    addStep('Redissenya la imatge', 'Obre el PNG de referència i conserva les dimensions del llenç i la transparència. Respecta la proporció i l’espai destinat al text o a la icona.');
  }
  if (card?.files.length > 1) {
    get('asset-subtasks').hidden = false;
    get('asset-download').hidden = true;
    for (const id of card.files) {
      const file = racerAssetCards.assets.find(asset => asset.id === id);
      const item = document.createElement('li');
      const state = document.createElement('strong');
      state.textContent = file.state || 'Base';
      const link = document.createElement('a');
      link.textContent = file.filename;
      link.href = file.reference;
      link.download = file.filename;
      item.append(state, link);
      get('asset-files').append(item);
    }
    addStep('Substitueix els fitxers', `Prepara els estats de la llista de subtasques i desa’ls a ${asset.folder} amb els noms indicats.`);
  } else {
    addStep('Substitueix el fitxer', `Desa ${asset.filename} a ${asset.folder} amb aquest mateix nom.`);
  }
  const flight = asset.filename.startsWith('resistencia-vol-')
    ? ' A Cursa · HUD, fes servir el selector Resistència de vol per provar els estats de la barra.'
    : asset.filename.startsWith('tactil-')
      ? ' Activa Mostra els controls tàctils per veure aquesta peça.'
      : '';
  addStep('Prova-ho a Unity', `Obre Santa Drift › Alumnat › Proves de la interfície, prem Play i tria la pantalla corresponent.${flight} Quan canviïs un fitxer, surt de Play i torna-hi a entrar.`);
  if (asset.filename.endsWith('.ttf')) {
    const license = get('asset-font-license');
    license.querySelector('a').href = racerAssetCards.fontLicense;
    license.hidden = false;
    previewFont();
  }
}

if (asset) {
  document.title = `${asset.title} · Santa Drift Racer`;
  get('asset-title').textContent = asset.title;
  get('asset-group').textContent = `${asset.type} · ${asset.group}`;
  get('asset-file').textContent = asset.filename;
  get('asset-file').hidden = false;
  get('asset-detail').hidden = false;
  addSpec('Carpeta a Unity', asset.folder);
  const download = get('asset-download');
  download.href = asset.reference;
  download.download = asset.filename;
  if (asset.preview) {
    const image = get('asset-image');
    image.src = asset.preview;
    image.alt = `Referència de ${asset.title}`;
    image.hidden = false;
  }
  if (asset.note) {
    get('asset-note').textContent = asset.note;
    get('asset-note').hidden = false;
  }
  if (asset.type === '3D') modelSteps();
  else uiSteps();
} else {
  get('asset-error').hidden = false;
}
