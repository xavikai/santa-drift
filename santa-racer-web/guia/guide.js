const get = id => document.getElementById(id);
const kit = 'assets/carpeta-alumnat-santa-drift';
const parameters = new URLSearchParams(location.search);
const model = { select: get('model-select'), file: get('model-file'), feedback: get('model-feedback') };
const ui = { select: get('ui-select'), state: get('ui-state'), file: get('ui-file'), feedback: get('ui-feedback') };

function fillSelect(select, rows, value, label, initial) {
  const groups = new Map();
  for (const row of rows) {
    if (!groups.has(row.group)) {
      const group = document.createElement('optgroup');
      group.label = row.group;
      groups.set(row.group, group);
    }
    groups.get(row.group).append(new Option(label(row), value(row)));
  }
  select.replaceChildren(...groups.values());
  select.value = initial;
  select.disabled = false;
}

function setSpecs(list, specs) {
  list.replaceChildren(...specs.map(([label, value]) => {
    const row = document.createElement('div');
    const title = document.createElement('dt');
    const detail = document.createElement('dd');
    title.textContent = label;
    detail.textContent = value;
    row.append(title, detail);
    return row;
  }));
}

function showFeedback(target, issues, success) {
  target.dataset.state = issues.length ? 'error' : 'success';
  target.textContent = issues.length ? issues.join(' ') : success;
}

function previewCard(container, { source, label, isModel = false }, select) {
  const card = document.createElement('button');
  card.type = 'button';
  card.className = 'asset-card';
  const figure = document.createElement('span');
  figure.className = isModel ? 'asset-card-image model-image' : 'asset-card-image';
  const image = new Image();
  image.src = source;
  image.alt = '';
  image.loading = 'lazy';
  image.decoding = 'async';
  figure.append(image);
  const name = document.createElement('span');
  name.textContent = label;
  card.append(figure, name);
  card.addEventListener('click', select);
  container.append(card);
  return card;
}

function focusTool(select) {
  select.scrollIntoView({ block: 'center' });
  select.focus({ preventScroll: true });
}

function validModelFilename(name, slug) {
  const suffix = `-${slug}.glb`;
  return name.endsWith(suffix) && /^[^\s\\/:*?"<>|-]+-[^\s\\/:*?"<>|-]+-[^\s\\/:*?"<>|-]+$/.test(name.slice(0, -suffix.length));
}

function setupModels(rows, assignedModel) {
  const entries = new Map(rows.map(row => [row.slug, row]));
  const naming = get('character-naming');
  const filenameField = get('character-glb');
  const nameFeedback = get('character-feedback');
  const modelPicture = get('model-reference');
  const cards = new Map();
  let revision = 0;
  const first = parameters.get('model');
  fillSelect(model.select, rows, row => row.slug, row => row.name,
    assignedModel ?? (entries.has(first) ? first : 'animal-ren'));
  if (!assignedModel) {
    for (const row of rows) {
      const container = get(row.group === 'Conductors' ? 'driver-images' : 'animal-images');
      cards.set(row.slug, previewCard(container, {
        source: `assets/models/${row.slug}.webp`, label: row.name, isModel: true
      }, () => {
        model.select.value = row.slug;
        render();
        focusTool(model.select);
      }));
    }
    get('model-gallery').hidden = false;
  }

  model.select.addEventListener('change', render);
  model.file.addEventListener('change', checkFile);
  get('character-form').addEventListener('submit', downloadName);
  render();

  function render() {
    const row = entries.get(model.select.value);
    modelPicture.src = `assets/models/${row.slug}.webp`;
    modelPicture.alt = `Model 3D de referència: ${row.name}`;
    modelPicture.hidden = false;
    for (const [slug, card] of cards) card.setAttribute('aria-pressed', String(slug === row.slug));
    setSpecs(get('model-specs'), [
      ['Alçada de referència (±15 %)', row.height + ' m'],
      ['Dimensions de referència', row.size + ' m'],
      ['Triangles màxims', row.triangles],
      ['Pes màxim', row.weight + ' KB'],
      ['Rig', row.rig],
      ['Color del jugador', row.playerColor]
    ]);
    get('model-note').textContent = row.note;
    const example = `3d-garcia-marta-${row.slug}.glb`;
    get('model-name').textContent = example;
    get('model-download').href = `${kit}/models-referencia/${row.slug}.glb`;
    naming.hidden = row.group !== 'Conductors';
    filenameField.value = example;
    nameFeedback.textContent = '';
    checkFile();
  }

  async function checkFile() {
    const current = ++revision;
    model.feedback.textContent = '';
    const file = model.file.files[0];
    if (!file) return;
    const row = entries.get(model.select.value);
    const issues = [];
    const suffix = `-${row.slug}.glb`;
    if (!validModelFilename(file.name, row.slug)) {
      issues.push(`Fes servir el patró curs-cognom-nom${suffix}.`);
    } else if (!naming.hidden) {
      filenameField.value = file.name;
    }
    if (file.size > row.weight * 1024) {
      issues.push(`Pesa ${(file.size / 1024).toFixed(1)} KB. El límit és de ${row.weight} KB.`);
    }
    try {
      const header = new DataView(await file.slice(0, 12).arrayBuffer());
      if (header.byteLength !== 12 || header.getUint32(0, true) !== 0x46546c67 ||
          header.getUint32(4, true) !== 2 || header.getUint32(8, true) !== file.size) {
        issues.push('Torna a exportar el model com a glTF Binary (.glb).');
      }
    } catch {
      issues.push('No s’ha pogut llegir el fitxer.');
    }
    if (current !== revision) return;
    showFeedback(model.feedback, issues, 'La capçalera GLB, el nom i el pes són correctes. Revisa la peça amb el comprovador de Unity.');
  }

  function downloadName(event) {
    event.preventDefault();
    const row = entries.get(model.select.value);
    if (row.group !== 'Conductors') return;
    const filename = filenameField.value.trim();
    const title = get('character-name').value.trim();
    if (!validModelFilename(filename, row.slug)) {
      showFeedback(nameFeedback, [`El nom del GLB ha de seguir el patró curs-cognom-nom-${row.slug}.glb.`], '');
      return;
    }
    if (!title || title.length > 32 || /[\p{Cc}\p{Cf}\p{Zl}\p{Zp}<>]/u.test(title)) {
      showFeedback(nameFeedback, ['Escriu el nom en una sola línia, amb un màxim de 32 caràcters i sense etiquetes.'], '');
      return;
    }
    const link = document.createElement('a');
    link.download = filename.slice(0, -4) + '.txt';
    link.href = URL.createObjectURL(new Blob([title + '\n'], { type: 'text/plain;charset=utf-8' }));
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    showFeedback(nameFeedback, [], `Desa ${link.download} al costat del teu GLB.`);
  }
}

const stateLabels = {
  base: 'Base', hover: 'Ratolí a sobre', premut: 'Premut', desactivat: 'Desactivat',
  actiu: 'Actiu', seleccionada: 'Seleccionada', jo: 'Fila del jugador', recarregant: 'Recarregant'
};

function setupInterface(rows, scoped = false) {
  const entries = new Map(rows.map(row => [row.file, row]));
  const galleryGroup = get('ui-gallery-group');
  const galleryItems = get('ui-images');
  let cards = new Map();
  let revision = 0;
  let currentPreview;
  const first = parameters.get('ui');
  fillSelect(ui.select, rows, row => row.file, row => row.file,
    scoped ? rows[0].file : (entries.has(first) ? first : 'boto-principal.png'));
  const groups = [...new Set(rows.map(row => row.group))];
  galleryGroup.replaceChildren(new Option('Totes les peces', ''), ...groups.map(group => new Option(group, group)));
  galleryGroup.value = scoped ? '' : 'Botons';
  galleryGroup.addEventListener('change', renderGallery);
  get('ui-gallery').hidden = false;
  ui.state.disabled = false;
  ui.select.addEventListener('change', renderStates);
  ui.state.addEventListener('change', renderPiece);
  ui.file.addEventListener('change', checkFile);
  renderGallery();
  renderStates();

  function renderGallery() {
    galleryItems.replaceChildren();
    cards = new Map();
    for (const row of rows) {
      if (galleryGroup.value && row.group !== galleryGroup.value) continue;
      const previews = scoped ? Object.entries(row.files) : [['base', row.file]];
      for (const [state, filename] of previews) {
        const card = previewCard(galleryItems, {
          source: `${kit}/plantilla-ui/peces/${filename}`, label: filename
        }, () => {
          ui.select.value = row.file;
          renderStates(scoped ? state : undefined);
          focusTool(ui.select);
        });
        card.setAttribute('aria-pressed', String(row.file === ui.select.value && (!scoped || state === ui.state.value)));
        cards.set(filename, card);
      }
    }
  }

  function renderStates(state) {
    const row = entries.get(ui.select.value);
    ui.state.replaceChildren(...Object.keys(row.files).map(state => new Option(stateLabels[state] ?? state, state)));
    if (typeof state === 'string') ui.state.value = state;
    renderPiece();
  }

  function renderPiece() {
    const row = entries.get(ui.select.value);
    const filename = row.files[ui.state.value];
    const path = `${kit}/plantilla-ui/peces/${filename}`;
    for (const [file, card] of cards) card.setAttribute('aria-pressed', String(file === (scoped ? filename : row.file)));
    get('ui-reference').src = path;
    get('ui-reference').alt = `Referència de ${filename}`;
    get('ui-download').href = path;
    setSpecs(get('ui-specs'), [
      ['Nom exacte', filename],
      [row.file === 'logo.png' ? 'Mida màxima' : 'Mida del llenç', `${row.width} × ${row.height} px`],
      ['Adaptació', row.fit],
      ['On surt', row.where],
    ]);
    get('ui-note').textContent = row.note;
    checkFile();
  }

  async function checkFile() {
    const current = ++revision;
    ui.feedback.textContent = '';
    get('custom-preview').hidden = true;
    get('ui-custom').removeAttribute('src');
    if (currentPreview) URL.revokeObjectURL(currentPreview);
    currentPreview = undefined;
    const file = ui.file.files[0];
    if (!file) return;
    const row = entries.get(ui.select.value);
    const filename = row.files[ui.state.value];
    const issues = [];
    if (file.name !== filename) issues.push(`El nom ha de ser ${filename}.`);
    const signature = [137, 80, 78, 71, 13, 10, 26, 10];
    let candidate;
    try {
      const header = new Uint8Array(await file.slice(0, signature.length).arrayBuffer());
      if (!signature.every((byte, index) => header[index] === byte)) throw new Error('PNG signature');
      candidate = URL.createObjectURL(file);
      const image = new Image();
      image.src = candidate;
      await image.decode();
      if (current !== revision) {
        URL.revokeObjectURL(candidate);
        return;
      }
      const width = image.naturalWidth;
      const height = image.naturalHeight;
      const logo = row.file === 'logo.png';
      const hasRightSize = logo ? width <= row.width && height <= row.height : width === row.width && height === row.height;
      if (!hasRightSize) issues.push(`Fa ${width} × ${height} px. ${logo ? 'Màxim' : 'Mida esperada'}: ${row.width} × ${row.height} px.`);
      currentPreview = candidate;
      get('ui-custom').src = candidate;
      get('custom-preview').hidden = false;
      showFeedback(ui.feedback, issues, `Nom i format correctes. El PNG fa ${width} × ${height} px.`);
    } catch {
      if (candidate) URL.revokeObjectURL(candidate);
      if (current === revision) showFeedback(ui.feedback, [...issues, 'No s’ha pogut llegir com a PNG.'], '');
    }
  }
}

const checklist = get('checklist');
const checks = [...checklist.querySelectorAll('input')];
const cardNumber = parameters.get('c');
const storageKey = cardNumber === null ? 'santa-drift-racer-guia-v1' : `santa-drift-racer-missio-${cardNumber}`;

function updateProgress() {
  const completed = checks.filter(check => check.checked).map(check => check.value);
  get('progress-bar').value = completed.length;
  get('progress-text').textContent = `${completed.length} de ${checks.length} tasques completades`;
  try { localStorage.setItem(storageKey, JSON.stringify(completed)); } catch {}
}

try {
  const saved = JSON.parse(localStorage.getItem(storageKey) ?? '[]');
  if (Array.isArray(saved)) for (const check of checks) check.checked = saved.includes(check.value);
} catch {}
checklist.addEventListener('change', updateProgress);
updateProgress();

function setupMission() {
  const title = get('mission-title');
  get('mission-brief').hidden = false;
  const mission = /^\d{2}$/.test(cardNumber) ? racerMissions[Number(cardNumber) - 1] : undefined;
  if (!mission) {
    title.textContent = 'Carta de missió desconeguda';
    get('mission-goal').textContent = 'Torna a escanejar el QR de la teva carta.';
    get('mission-nav').hidden = true;
    get('mission-download').hidden = true;
    return;
  }
  const assignedModel = racerCatalog.models.find(row => row.slug === mission.model);
  const uiRows = racerCatalog.ui.flatMap(row => {
    const files = Object.fromEntries(Object.entries(row.files).filter(([, name]) => mission.files.includes(name)));
    const [first] = Object.values(files);
    return first ? [{ ...row, file: first, files }] : [];
  });
  get('mission-number').textContent = `Carta ${cardNumber}`;
  title.textContent = mission.title;
  get('mission-goal').textContent = mission.goal;
  document.title = `Carta ${cardNumber} · ${mission.title} · Santa Drift Racer`;
  const isAnimal = assignedModel.group === 'Animals';
  get('models-title').textContent = isAnimal ? 'El teu animal' : 'El teu personatge';
  get('mission-model').textContent = mission.model;
  get('ui-title').textContent = 'Les teves peces de la UI';
  get('mission-model-folder').textContent = `Assets/ALUMNAT/Models/${isAnimal ? 'Animals' : 'Personatges'}`;
  get('character-step').hidden = get('mission-delivery-txt').hidden = isAnimal;
  setupModels([assignedModel], mission.model);
  setupInterface(uiRows, true);
  document.documentElement.classList.add('mission-ready');
}

try {
  if (cardNumber === null) {
    setupModels(racerCatalog.models);
    setupInterface(racerCatalog.ui);
  } else {
    setupMission();
  }
} catch {
  if (cardNumber !== null) {
    get('mission-brief').hidden = false;
    get('mission-title').textContent = 'No s’ha pogut carregar la missió';
    get('mission-goal').textContent = 'Torna a obrir l’enllaç del QR.';
    get('mission-nav').hidden = true;
    get('mission-download').hidden = true;
  }
  for (const [tool, download] of [[model, 'model-download'], [ui, 'ui-download']]) {
    tool.select.disabled = true;
    get(download).hidden = true;
    const message = document.createElement('p');
    message.textContent = 'El catàleg no s’ha pogut carregar. Consulta els CSV del paquet de l’alumnat.';
    tool.select.after(message);
  }
}
