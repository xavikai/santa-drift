"""Genera els botons de partida amb els textos i símbols integrats al PNG."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / 'PodRacer/Assets/ALUMNAT/UI'
KIT = ROOT / 'santa-racer-web/guia/assets/carpeta-alumnat-santa-drift/plantilla-ui/peces'
COLORS = {
    'gas': (46, 125, 72, 185), 'fre': (16, 36, 52, 185), 'derrapa': (30, 70, 110, 195),
}
DOWN = (49, 133, 88, 235)
ICON = {
    'esquerra': ('icona-esquerra', 92), 'dreta': ('icona-dreta', 92),
    'recupera': ('icona-recupera', 72), 'regal': ('icona-regal', 94),
}
LETTERING = {'gas': ('GAS', 66), 'fre': ('FRENA', 57), 'derrapa': ('DERRAPA\nTRUC', 44)}
SCALE = 3


def compose(stem, state, size, color, border, rounded, label=None, icon=None):
    width, height = size
    image = Image.new('RGBA', (width * SCALE, height * SCALE))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((0, 0, image.width - 1, image.height - 1),
                           radius=rounded * SCALE, fill=color, outline=border, width=3 * SCALE)
    if label:
        message, points = label
        font = ImageFont.truetype(str(UI / 'font-text.ttf'), points * SCALE)
        box = draw.multiline_textbbox((0, 0), message, font=font, align='center', spacing=4 * SCALE)
        draw.multiline_text(((image.width - box[2] - box[0]) / 2, (image.height - box[3] - box[1]) / 2),
                            message, font=font, fill='#f5faff', spacing=4 * SCALE, align='center')
    if icon:
        name, points = icon
        pixels = points * SCALE
        source = Image.open(UI / f'{name}.png').convert('RGBA').resize((pixels, pixels), Image.Resampling.LANCZOS)
        shift_y = -21 * SCALE if stem == 'tactil-regal' else 0
        image.alpha_composite(source, ((image.width - pixels) // 2, (image.height - pixels) // 2 + shift_y))
    filename = stem + state + '.png'
    image = image.resize(size, Image.Resampling.LANCZOS)
    for folder in (UI, KIT):
        image.save(folder / filename, optimize=True)


for action in (*LETTERING, *ICON):
    width = 128 if action == 'recupera' else 256
    for state in ('', '-premut'):
        color = DOWN if state else COLORS.get(action, (16, 36, 52, 184))
        border = '#b8ffcb' if state else (229, 246, 255, 103)
        compose('tactil-' + action, state, (width, width), color, border, width // 2,
                label=LETTERING.get(action), icon=ICON.get(action))
for state, fill in (('', '#e5b44f'), ('-premut', '#52a86c')):
    compose('tactil-alcada-boto', state, (160, 96), fill, '#f5faff', 48, icon=('icona-amunt', 50))
for state, fill in (('', '#233d50'), ('-hover', '#36576c'), ('-premut', '#387783'), ('-desactivat', '#596672')):
    compose('boto-rodo', state, (112, 112), fill, '#7694a8', 56, icon=('icona-pausa', 57))
