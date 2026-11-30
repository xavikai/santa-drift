"""Genera les fitxes i els QR dels assets d'ALUMNAT. Requereix Pillow i ReportLab."""

import filecmp
import json
import re
import shutil
from pathlib import Path
from urllib.parse import quote

from PIL import Image, ImageDraw
from reportlab.graphics.barcode.qrencoder import QRCode, QRErrorCorrectLevel

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / 'PodRacer'
ASSETS = PROJECT / 'Assets'
GUIDE = ROOT / 'santa-racer-web/guia'
KIT = GUIDE / 'assets/carpeta-alumnat-santa-drift'
PUBLIC = 'https://santa-drift-racer.pages.dev/guia/'
STATES = {
    'hover': 'Hover (ratolí a sobre)', 'premut': 'Premut', 'desactivat': 'Desactivat',
    'actiu': 'Actiu', 'seleccionada': 'Seleccionada', 'jo': 'Jugador', 'recarregant': 'Recarregant',
}
CUSTOM_UI = {
    'font-titols.ttf': ('Tipografia dels títols', 'Títols, números i textos destacats', 'Substitueix el TTF per una font que permeti la redistribució i inclogui accents, ela geminada i xifres. Comprova que els títols i els números no quedin retallats.'),
    'font-text.ttf': ('Tipografia del text', 'Textos i instruccions de la interfície', 'Substitueix el TTF per una font que permeti la redistribució. Comprova la llegibilitat, els accents i la mida dels textos a escriptori i mòbil.'),
    'SantaDrift.uss': ('Full d’estil de la interfície', 'Pantalles i HUD del joc', 'Edita els selectors USS per ajustar els colors, les mides o els marges. Conserva els noms de les classes i comprova la distribució a escriptori i mòbil.'),
}
PNG_TITLES = {
    'boto-fletxa-dreta.png': 'Fletxa dreta',
    'boto-fletxa-esquerra.png': 'Fletxa esquerra',
    'resistencia-vol-fons.png': 'Fons de la barra de resistència',
    'resistencia-vol-carrega.png': 'Càrrega de la barra de resistència',
    'resistencia-vol-carrega-recarregant.png': 'Càrrega de la barra de resistència · Recarregant',
    'tactil-alcada.png': 'Carril del control d’alçada',
    'tactil-alcada-boto.png': 'Mànec del control d’alçada',
    'tactil-alcada-boto-premut.png': 'Mànec del control d’alçada · Premut',
}
UI_WORDS = {'boto': 'botó', 'rodo': 'rodó', 'tactil': 'tàctil', 'opcio': 'opció', 'alcada': 'alçada'}
UI_REFERENCE_ONLY = {'icona-avall.png', 'icona-floc.png'}
BUTTON_ARTWORK = {
    'boto-rodo', 'tactil-gas', 'tactil-fre', 'tactil-derrapa', 'tactil-regal', 'tactil-recupera',
    'tactil-esquerra', 'tactil-dreta', 'tactil-alcada-boto', 'boto-fletxa-esquerra', 'boto-fletxa-dreta',
}


def reference(source, *alternatives):
    for path in alternatives:
        if path.is_file() and filecmp.cmp(source, path, shallow=False):
            return path.relative_to(GUIDE).as_posix()
    path = GUIDE / 'assets/fitxes/referencies' / source.name
    path.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, path)
    return path.relative_to(GUIDE).as_posix()


def qr_for(asset):
    code = QRCode(None, QRErrorCorrectLevel.M)
    code.addData(f"{PUBLIC}asset.html?a={quote(asset['id'])}")
    code.make()
    count, scale, border = code.getModuleCount(), 8, 4
    size = (count + border * 2) * scale
    image = Image.new('1', (size, size), 1)
    draw = ImageDraw.Draw(image)
    for row in range(count):
        for col in range(count):
            if code.isDark(row, col):
                x, y = (col + border) * scale, (row + border) * scale
                draw.rectangle((x, y, x + scale - 1, y + scale - 1), fill=0)
    path = GUIDE / 'assets/fitxes/qr' / f"{asset['id']}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, optimize=True)
    return path.relative_to(GUIDE).as_posix()


catalog_text = (GUIDE / 'assets/cataleg.js').read_text(encoding='utf-8-sig')
catalog = json.loads(catalog_text[catalog_text.index('{'):catalog_text.rindex(';')])
model_details = {model['slug']: model for model in catalog['models']}
ui_details = {
    filename: (piece, state)
    for piece in catalog['ui'] for state, filename in piece['files'].items()
}
slots = (ASSETS / 'SantaDrift/Port/Alumnat/Slots.cs').read_text(encoding='utf-8-sig')
slot_pattern = re.compile(
    r'new\("([^"]+)", "([^"]+)", "([^"]+)", ([\d.]+)f, (\d+), (\d+)([^\n]*)\)'
)
model_specs = {match[0]: match[1:] for match in slot_pattern.findall(slots)}
deck = []
for source in sorted((ASSETS / 'ALUMNAT').rglob('*.glb')):
    slug = source.stem
    name, group, height, triangles, max_kb, extra = model_specs[slug]
    detail = model_details.get(slug, {})
    note = re.findall(r'"([^"]*)"', extra)
    preview = f'assets/models/{slug}.webp'
    asset = dict(
        id=source.name, filename=source.name, title=name, type='3D', group='Personatges' if group == 'Conductors' else group,
        folder=source.parent.relative_to(PROJECT).as_posix(), kind=group,
        reference=reference(source, KIT / 'models-referencia' / source.name),
        height=height.replace('.', ','), triangles=triangles, weight=max_kb, size=detail.get('size'),
        rig=detail.get('rig'), note=note[0] if note else detail.get('note', ''),
        preview=preview if (GUIDE / preview).is_file() else None,
    )
    if group == 'Adorns':
        asset['note'] = 'Modela un ornament amb l’origen a la base. Integra’l dins del GLB del trineu amb la carrosseria i els patins.'
    deck.append(asset)

ui = ASSETS / 'ALUMNAT/UI'
for source in sorted(ui.iterdir()):
    if source.name in UI_REFERENCE_ONLY or source.suffix.lower() not in {'.png', '.ttf', '.uss'}:
        continue
    asset = dict(id=source.name.lower(), filename=source.name, type='UI',
                 folder=ui.relative_to(PROJECT).as_posix(),
                 reference=reference(source, KIT / 'plantilla-ui/peces' / source.name))
    if source.suffix.lower() == '.png':
        piece, state = ui_details.get(source.name, (None, None))
        with Image.open(source) as image:
            width, height = image.size
        asset.update(
            title=PNG_TITLES.get(source.name, ' '.join(UI_WORDS.get(word, word) for word in source.stem.split('-')).capitalize()),
            group=piece['group'] if piece else 'Icones',
            preview=asset['reference'], dimensions=f'{width} × {height} px', state=STATES.get(state),
            where=piece['where'] if piece else '',
            fit=piece['fit'] if piece else '', note=piece['note'] if piece else '',
        )
        if piece and Path(piece['file']).stem in BUTTON_ARTWORK:
            asset['note'] = 'Dibuixa dins del PNG el text o el símbol que identifica el botó, també als estats que exportis.'
            if piece['file'] == 'tactil-regal.png':
                asset['where'] = 'Botó per llançar regals'
                asset['note'] += ' El joc hi mostra el nombre de regals disponibles.'
    else:
        title, where, note = CUSTOM_UI[source.name]
        asset.update(title=title, where=where, note=note, group='Estils i tipografia')
    deck.append(asset)

assert len({item['id'] for item in deck}) == len(deck), 'Hi ha noms de fitxer duplicats.'
for item in deck:
    item['qr'] = qr_for(item)

palette = reference(ASSETS / 'ALUMNAT/MODELS/paleta-santa-drift.png', KIT / 'paleta-santa-drift.png')
license_path = GUIDE / 'assets/fitxes/referencies/Llicencies-tipografies.txt'
license_text = (ui / license_path.name).read_text(encoding='utf-8-sig')
license_path.write_text('\n'.join(line.rstrip() for line in license_text.splitlines()) + '\n', encoding='utf-8', newline='\n')
by_id = {item['id']: item for item in deck}
cards = []
for item in deck:
    if item.get('kind') == 'Conductors':
        continue
    piece, state = ui_details.get(item['filename'], (None, None))
    if state and state != 'base' and piece['files']['base'] in by_id:
        continue
    files = [item['id']]
    if piece and state == 'base':
        files = [name for name in piece['files'].values() if name in by_id]
    cards.append(dict(id=item['id'], files=files))
manifest = dict(assets=deck, cards=cards, palette=palette, fontLicense=license_path.relative_to(GUIDE).as_posix())
(GUIDE / 'assets/fitxes-data.js').write_text(
    'const racerAssetCards = ' + json.dumps(manifest, ensure_ascii=False, indent=2) + ';\n', encoding='utf-8', newline='\n'
)
print(f"{sum(by_id[card['id']]['type'] == '3D' for card in cards)} cartes 3D · {sum(by_id[card['id']]['type'] == 'UI' for card in cards)} cartes UI")
