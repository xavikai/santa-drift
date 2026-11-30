"""Genera un PDF A4 amb fronts i reversos alternats. Requereix ReportLab."""

import json
from pathlib import Path

from reportlab.lib.colors import HexColor, white
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib.utils import ImageReader, simpleSplit
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas

ROOT = Path(__file__).resolve().parents[2]
GUIDE = ROOT / 'santa-racer-web/guia'
SHEET_W, SHEET_H = A4
WIDTH, HEIGHT = 61.5 * mm, 95 * mm
GUTTER = 5 * mm
ORIGIN_X = (SHEET_W - 3 * WIDTH - 2 * GUTTER) / 2
ORIGIN_Y = (SHEET_H - 2 * HEIGHT - GUTTER) / 2
INK = HexColor('#122d43')
MUTED = HexColor('#4e6373')
COLORS = {'3D': HexColor('#175686'), 'UI': HexColor('#a3420b')}
LABELS = {'3D': 'Modelat 3D', 'UI': 'Interfície (UI)'}
FONT = 'Atkinson'
BODY = 'Helvetica'
pdfmetrics.registerFont(TTFont(FONT, ROOT / 'PodRacer/Assets/ALUMNAT/UI/font-text.ttf'))

raw = (GUIDE / 'assets/fitxes-data.js').read_text(encoding='utf-8')
manifest = json.loads(raw[raw.index('{'):raw.rindex(';')])
assets = {item['id']: item for item in manifest['assets']}
output = GUIDE / 'assets/cartes-racer-doble-cara.pdf'
pdf = canvas.Canvas(str(output), pagesize=A4, pageCompression=1)
pdf.setTitle('Cartes de Santa Drift Racer · Modelat 3D i UI')
pdf.setAuthor('Santa Drift Racer')


def position(index, reverse):
    row, col = divmod(index, 3)
    if reverse:
        col = 2 - col
    return ORIGIN_X + col * (WIDTH + GUTTER), ORIGIN_Y + (1 - row) * (HEIGHT + GUTTER)


def marks(x, y):
    pdf.setStrokeColor(HexColor('#83929b'))
    pdf.setLineWidth(.28)
    for dx, hx in ((0, -1), (WIDTH, 1)):
        for dy, hy in ((0, -1), (HEIGHT, 1)):
            px, py = x + dx, y + dy
            pdf.line(px + hx * 1.1 * mm, py, px + hx * 2.2 * mm, py)
            pdf.line(px, py + hy * 1.1 * mm, px, py + hy * 2.2 * mm)


def picture(path, x, y, width, height):
    image = ImageReader(str(GUIDE / path))
    source_w, source_h = image.getSize()
    ratio = min(width / source_w, height / source_h)
    w, h = source_w * ratio, source_h * ratio
    pdf.drawImage(image, x + (width - w) / 2, y + (height - h) / 2, w, h, mask='auto')


def front(x, y, card):
    asset = assets[card['id']]
    color = COLORS[asset['type']]
    pad = 4.5 * mm
    column = WIDTH - pad * 2
    pdf.setStrokeColor(HexColor('#9badba'))
    pdf.setLineWidth(.45)
    pdf.rect(x, y, WIDTH, HEIGHT)
    pdf.setFillColor(color)
    pdf.rect(x, y + HEIGHT - 2.4 * mm, WIDTH, 2.4 * mm, fill=1, stroke=0)
    pdf.setFont(FONT, 8)
    pdf.drawString(x + pad, y + HEIGHT - 7.2 * mm, f"{asset['type']}  /  {asset['group']}")
    top = y + HEIGHT - 13.2 * mm
    pdf.setFont(FONT, 14)
    pdf.setFillColor(INK)
    for line in simpleSplit(asset['title'], FONT, 14, column):
        pdf.drawString(x + pad, top, line)
        top -= 15
    top -= 1
    pdf.setStrokeColor(HexColor('#d7e0e5'))
    pdf.line(x + pad, top, x + WIDTH - pad, top)
    top -= 11

    for identifier in card['files']:
        file = assets[identifier]
        if len(card['files']) > 1:
            pdf.setFont(FONT, 7.6)
            pdf.setFillColor(color)
            pdf.drawString(x + pad, top, file.get('state') or 'Base')
            top -= 8.5
        size = 7.1
        while pdfmetrics.stringWidth(file['filename'], BODY, size) > column:
            size -= .2
        pdf.setFont(BODY, size)
        pdf.setFillColor(MUTED)
        pdf.drawString(x + pad, top, file['filename'])
        top -= 12

    qr_side = 26 * mm
    qr_y = y + 3.3 * mm
    if top > qr_y + qr_side + 15 * mm and asset.get('preview'):
        picture(asset['preview'], x + pad, qr_y + qr_side + 3 * mm, column,
                min(28 * mm, top - qr_y - qr_side - 3 * mm))
    pdf.drawImage(str(GUIDE / asset['qr']), x + (WIDTH - qr_side) / 2, qr_y, qr_side, qr_side)
    pdf.linkURL('https://santa-drift-racer.pages.dev/guia/asset.html?a=' + asset['id'],
                (x + (WIDTH - qr_side) / 2, qr_y, x + (WIDTH + qr_side) / 2, qr_y + qr_side))


def back(x, y, kind):
    pdf.setFillColor(COLORS[kind])
    bleed = .8 * mm
    pdf.rect(x - bleed, y - bleed, WIDTH + 2 * bleed, HEIGHT + 2 * bleed, fill=1, stroke=0)
    pdf.setStrokeColor(white)
    pdf.setLineWidth(.65)
    for inset in (4 * mm, 6 * mm):
        pdf.rect(x + inset, y + inset, WIDTH - 2 * inset, HEIGHT - 2 * inset)
    center = x + WIDTH / 2
    middle = y + HEIGHT / 2
    pdf.setFillColor(white)
    pdf.setFont(FONT, 10)
    pdf.drawCentredString(center, middle + 24, 'SANTA DRIFT RACER')
    pdf.setFont(FONT, 18)
    pdf.drawCentredString(center, middle - 7, LABELS[kind])


def sheet(cards, kind, number, count, reverse):
    pdf.setFillColor(INK)
    pdf.setFont(FONT, 13)
    side = 'revers' if reverse else 'anvers'
    pdf.drawString(ORIGIN_X, SHEET_H - 18 * mm, f'{LABELS[kind]} · {number}/{count} · {side}')
    pdf.setFont(BODY, 8.5)
    pdf.setFillColor(MUTED)
    pdf.drawString(ORIGIN_X, 16 * mm, 'A4 · 100 % · Doble cara · Gir per la vora llarga · 61,5 × 95 mm')
    for index, card in enumerate(cards):
        x, y = position(index, reverse)
        if reverse:
            back(x, y, kind)
        else:
            front(x, y, card)
        marks(x, y)
    pdf.showPage()


for kind in LABELS:
    deck = [card for card in manifest['cards'] if assets[card['id']]['type'] == kind]
    sheets = [deck[start:start + 6] for start in range(0, len(deck), 6)]
    for number, cards in enumerate(sheets, 1):
        sheet(cards, kind, number, len(sheets), reverse=False)
        sheet(cards, kind, number, len(sheets), reverse=True)
pdf.save()
print(output)
