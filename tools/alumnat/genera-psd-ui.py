"""Ajunta les peces de la plantilla en un PSD per grups. Cada capa es diu <peça>.png:
a Photoshop, Fitxer > Genera > Recursos d'imatge exporta cada capa amb el nom correcte.
Ús: python genera-psd-ui.py peces/ plantilla-ui-santa-drift.psd [font.ttf]"""
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer, Group
from psd_tools.constants import Compression

src, dst = sys.argv[1:3]
GROUPS = [("Menús", ["logo", "panell"]), ("Pantalla final", ["panell-resultats", "fila-resultat"]), ("Botons", ["boto-principal", "boto-secundari", "boto", "boto-fletxa-esquerra", "boto-fletxa-dreta", "boto-rodo", "xip"]),
          ("Garatge i sala", ["opcio", "placa"]), ("HUD", ["panell-hud", "logo-hud", "avis", "resistencia-vol-fons", "resistencia-vol-carrega"]), ("Controls tàctils", ["tactil-"]),
          ("Icones", ["icona-"]), ("Compte enrere", ["compte-"])]
ORDER = ["", "hover", "premut", "desactivat", "actiu", "seleccionada", "jo", "recarregant"]
def sort_key(f):
    for st in ORDER[1:]:
        if f.endswith("-" + st): return (f[:-len(st) - 1], ORDER.index(st))
    return (f, 0)
files = sorted((os.path.basename(f)[:-4] for f in glob.glob(os.path.join(src, "*.png"))), key=sort_key)
def group_of(f):
    # La clau més llarga que encaixa (panell-hud és del HUD, no de "panell").
    best = max(((len(k), name) for name, keys in GROUPS for k in keys
                if f == k or f.startswith(k + "-") or (k.endswith("-") and f.startswith(k))), default=(0, None))
    return best[1]
W = 3000; margin = 60
font_path = sys.argv[3] if len(sys.argv) > 3 else "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
font = ImageFont.truetype(font_path, 34)
placements = []; y = margin + 1440 + 120  # el fons-menu ocupa la part de dalt
labels = Image.new("RGBA", (W, 1), (0, 0, 0, 0)); label_list = [(margin, margin - 50, "fons-menu.png  (2560 x 1440)")]
placements.append(("Fons", "fons-menu", margin, margin))
for gname, _ in GROUPS:
    members = [f for f in files if group_of(f) == gname]
    label_list.append((margin, y, gname.upper())); y += 60; x = margin; row = 0
    for f in members:
        im = Image.open(os.path.join(src, f + ".png"))
        if x + max(im.width, int(font.getlength(f + ".png"))) > W - margin: x = margin; y += row + 70; row = 0
        placements.append((gname, f, x, y)); label_list.append((x, y + im.height + 6, f + ".png"))
        x += max(im.width, int(font.getlength(f + ".png"))) + 50; row = max(row, im.height)
    y += row + 160
H = y
# Capa de fons i etiquetes (no s'exporten: el nom no acaba en .png).
bg = Image.new("RGBA", (W, H), (60, 78, 96, 255)); d = ImageDraw.Draw(bg)
for x, yy, t in label_list: d.text((x, yy), t, fill=(240, 245, 255, 255), font=font)
psd = PSDImage.new("RGBA", (W, H))
PixelLayer.frompil(bg, psd, "Guia (no s'exporta)", 0, 0, Compression.ZIP)
groups = {}
for gname, f, x, yy in placements:
    if gname not in groups:
        groups[gname] = Group.new(psd, gname)
    im = Image.open(os.path.join(src, f + ".png")).convert("RGBA")
    PixelLayer.frompil(im, groups[gname], f + ".png", yy, x, Compression.ZIP)
psd.save(dst)
print(dst, W, H, len(placements))
# Imatge combinada comprimida (si no, el PSD pesa ~75 MB).
from psd_tools.psd.image_data import ImageData
p = PSDImage.open(dst); img = p.composite().convert("RGBA")
p._record.image_data = ImageData(compression=Compression.RLE)
p._record.image_data.set_data([ch.tobytes() for ch in img.split()], p._record.header)
p.save(dst); print(os.path.getsize(dst) // 1024, "KB")
