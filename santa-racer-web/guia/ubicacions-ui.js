const get = id => document.getElementById(id);
const assets = new Map(racerAssetCards.assets.map(asset => [asset.id, asset]));
const cards = racerAssetCards.cards.filter(card => assets.get(card.id).type === 'UI');
const select = get('atlas-select');
const groups = new Map();
for (const card of cards) {
  const asset = assets.get(card.id);
  if (!groups.has(asset.group)) {
    const group = document.createElement('optgroup');
    group.label = asset.group;
    groups.set(asset.group, group);
    select.append(group);
  }
  groups.get(asset.group).append(new Option(asset.title, asset.id));
}
const wanted = new URLSearchParams(location.search).get('a');
select.value = cards.find(card => card.files.includes(wanted))?.id ?? 'tactil-gas.png';
select.addEventListener('change', show);
show();

function show() {
  const asset = assets.get(select.value);
  const loc = racerUiLocations.locations[asset.id];
  const figure = get('atlas-figure');
  const preview = get('atlas-preview');
  const note = get('atlas-note');
  get('atlas-piece-title').textContent = asset.title;
  get('atlas-link').href = `asset.html?a=${encodeURIComponent(asset.id)}`;
  preview.hidden = !asset.preview;
  if (asset.preview) {
    preview.src = asset.preview;
    preview.alt = `Referència de ${asset.title}`;
  }
  figure.hidden = !loc.screen;
  if (loc.screen) {
    const [file, description] = racerUiLocations.screens[loc.screen];
    const image = get('atlas-image');
    image.src = file;
    image.alt = `${description}, amb un marc que assenyala ${asset.title}`;
    get('atlas-caption').textContent = description;
    get('atlas-markers').replaceChildren(...loc.boxes.map(([x, y, w, h]) => {
      const box = document.createElement('span');
      box.className = 'atlas-marker';
      Object.assign(box.style, { left: x + '%', top: y + '%', width: w + '%', height: h + '%' });
      return box;
    }));
  }
  note.textContent = loc.note ?? asset.where;
}
