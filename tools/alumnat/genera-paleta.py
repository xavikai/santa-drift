"""Genera la paleta oficial de Santa Drift (512x512) i la guia amb els noms dels colors.

Mateixa distribució que la paleta de Castaween:
  - Esquerra (256 px): 8 files de 8 colors plans (caselles de 32 px).
  - Esquerra a baix: 16 caselles d'ulls de 64 px.
  - Dreta (256 px): 16 franges de degradat de 32 px d'alt.
La fila COLOR TRINEU i la franja ADORNS es repinten dins del joc amb el color que tria el jugador.
Ús: python genera-paleta.py <carpeta de sortida>
"""
import sys, os, math, json
from PIL import Image, ImageDraw, ImageFont

ROWS = [
    ("Pells", ["ffe6d2", "ffd7bb", "f2c29b", "e0a77c", "c98a5e", "a8704a", "85553a", "5e3b22"]),
    ("Cabells i barbes", ["f6f3ea", "dce0e9", "8f8b8a", "e2c674", "d35a2b", "8a5b3a", "4a2c1a", "1f1a1a"]),
    ("Roba de Nadal", ["e34858", "c8283b", "8f1d2c", "b73365", "259767", "1f6b4a", "3f6b34", "21233a"]),
    ("Bosc i fusta", ["24636b", "286c61", "587d43", "7a4a2a", "9b674c", "bc8a60", "c99a62", "612b43"]),
    ("Neu i gel", ["ffffff", "eef5ff", "e1eef7", "c6dfeb", "9dcad9", "8be9ed", "53aee6", "2c5ea8"]),
    ("Festa", ["ffd782", "eab44f", "f68c39", "ff6a2b", "65d9b0", "f08fba", "aa75e0", "6a3fa0"]),
    ("Neutres", ["ffffff", "d9d4cc", "a6a2a8", "786876", "594552", "433243", "2b2a33", "0f0f14"]),
    ("COLOR TRINEU", ["ff66ff", "ff33ff", "ff00ff", "e600e6", "cc00cc", "a300a3", "7a007a", "4d004d"]),
]
GRADIENTS = [
    ("Pell", ["ffe6d2", "c98a5e", "5e3b22"]),
    ("Barba i cabell blanc", ["ffffff", "dce0e9", "8f8b8a"]),
    ("Vermell Nadal", ["ff8a96", "e34858", "8f1d2c", "3a0a12"]),
    ("Verd avet", ["9fe0b0", "259767", "24636b", "0e2a2c"]),
    ("Fusta", ["f1d3a6", "c99a62", "7a4a2a", "3a2012"]),
    ("Pelatge de ren", ["f5e8d3", "bc8a60", "9b674c", "4a2c1a"]),
    ("Neu", ["ffffff", "e1eef7", "9dcad9", "5f7f99"]),
    ("Gel", ["e2f5ff", "8be9ed", "53aee6", "1d3d52"]),
    ("Capvespre", ["ffd2b0", "d9a6a0", "7d5f9a", "1f3566"]),
    ("Or", ["fff4cc", "ffd782", "e8b03a", "7a5410"]),
    ("Caramel", ["ffffff", "ffc2cb", "e34858", "8f1d2c"]),
    ("Llum i foc", ["fff7b0", "ffd24d", "ff6a2b", "8f1d2c"]),
    ("Pedra", ["f2f2f4", "a6a2a8", "594552", "1f1a24"]),
    ("Lila màgic", ["ecd9ff", "aa75e0", "6a3fa0", "2a1240"]),
    ("COLOR TRINEU", ["ff99ff", "ff00ff", "4d004d"]),
    ("ADORNS", ["b3ffe8", "00e5a0", "005c40"]),
]
EYES = ["Marró", "Blau", "Verd", "Fosc", "Content", "Mira a l'esquerra", "Mira a la dreta", "Adormit",
        "Ren", "Ullet", "Estrelles", "Espantat", "Tió", "Carbó", "Nas de ren", "Galtes"]

def rgb(h): return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))
def lerp(a, b, t): return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))

def gradient(stops, t):
    cols = [rgb(s) for s in stops]
    x = t * (len(cols) - 1); i = min(int(x), len(cols) - 2)
    return lerp(cols[i], cols[i + 1], x - i)

def eye(d, x, y, kind):
    s = 64; cx, cy = x + s / 2, y + s / 2 - 2
    dark = (32, 22, 18); white = (255, 255, 255)
    d.rectangle([x, y, x + s - 1, y + s - 1], fill=(28, 20, 18))
    def sclera(w=26, h=19): d.ellipse([cx - w, cy - h, cx + w, cy + h], fill=white)
    def iris(col, r=13, dx=0, dy=0, pupil=7):
        d.ellipse([cx - r + dx, cy - r + dy, cx + r + dx, cy + r + dy], fill=col)
        d.ellipse([cx - pupil + dx, cy - pupil + dy, cx + pupil + dx, cy + pupil + dy], fill=dark)
        d.ellipse([cx - pupil + dx - 2, cy - pupil + dy - 2, cx - pupil + dx + 5, cy - pupil + dy + 5], fill=white)
    if kind in ("Marró", "Blau", "Verd", "Fosc"):
        sclera(); iris({"Marró": (110, 62, 30), "Blau": (52, 92, 170), "Verd": (52, 130, 60), "Fosc": (40, 30, 26)}[kind])
    elif kind == "Content":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(255, 215, 187))
        d.arc([cx - 20, cy - 10, cx + 20, cy + 22], 200, 340, fill=dark, width=6)
    elif kind == "Mira a l'esquerra": sclera(); iris((110, 62, 30), dx=-11)
    elif kind == "Mira a la dreta": sclera(); iris((110, 62, 30), dx=11)
    elif kind == "Adormit":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(255, 215, 187))
        d.arc([cx - 20, cy - 18, cx + 20, cy + 8], 20, 160, fill=dark, width=6)
    elif kind == "Ren":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(155, 103, 76))
        d.ellipse([cx - 19, cy - 21, cx + 19, cy + 21], fill=(24, 16, 14))
        d.ellipse([cx - 11, cy - 15, cx - 1, cy - 5], fill=white); d.ellipse([cx + 5, cy + 6, cx + 10, cy + 11], fill=white)
    elif kind == "Ullet":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(255, 215, 187))
        d.line([cx - 20, cy, cx + 18, cy - 10], fill=dark, width=6); d.line([cx - 20, cy, cx + 18, cy + 10], fill=dark, width=6)
    elif kind == "Estrelles":
        sclera()
        pts = [(cx + math.cos(a) * (14 if k % 2 == 0 else 6), cy + math.sin(a) * (14 if k % 2 == 0 else 6))
               for k, a in enumerate([-math.pi / 2 + i * math.pi / 5 for i in range(10)])]
        d.polygon(pts, fill=(232, 176, 58))
    elif kind == "Espantat": sclera(27, 24); iris((110, 62, 30), r=6, pupil=4)
    elif kind == "Tió":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(201, 154, 98))
        d.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], fill=(33, 35, 58)); d.ellipse([cx - 6, cy - 6, cx - 1, cy - 1], fill=white)
    elif kind == "Carbó":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(238, 245, 255))
        d.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], fill=(30, 30, 36)); d.ellipse([cx - 8, cy - 8, cx - 3, cy - 3], fill=(90, 90, 100))
    elif kind == "Nas de ren":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(155, 103, 76))
        d.ellipse([cx - 22, cy - 20, cx + 22, cy + 22], fill=(227, 30, 50)); d.ellipse([cx - 13, cy - 13, cx - 2, cy - 4], fill=(255, 150, 160))
    elif kind == "Galtes":
        d.rectangle([x, y, x + s - 1, y + s - 1], fill=(255, 215, 187))
        d.ellipse([cx - 20, cy - 13, cx + 20, cy + 15], fill=(240, 143, 160))

def build(out):
    img = Image.new("RGB", (512, 512)); d = ImageDraw.Draw(img)
    for r, (_, cols) in enumerate(ROWS):
        for c, h in enumerate(cols): d.rectangle([c * 32, r * 32, c * 32 + 31, r * 32 + 31], fill=rgb(h))
    for i, kind in enumerate(EYES): eye(d, (i % 4) * 64, 256 + (i // 4) * 64, kind)
    for g, (_, stops) in enumerate(GRADIENTS):
        for x in range(256): d.line([256 + x, g * 32, 256 + x, g * 32 + 31], fill=gradient(stops, x / 255))
    img.save(os.path.join(out, "paleta-santa-drift.png"))
    return img

def guide(img, out, font_dir):
    W, H = 1214, 1180; g = Image.new("RGB", (W, H), (26, 26, 46)); d = ImageDraw.Draw(g)
    def font(size, bold=False):
        for name in (["DejaVuSans-Bold.ttf"] if bold else ["DejaVuSans.ttf"]):
            for base in [font_dir, "/usr/share/fonts/truetype/dejavu"]:
                p = os.path.join(base, name)
                if os.path.exists(p): return ImageFont.truetype(p, size)
        return ImageFont.load_default()
    d.text((20, 18), "Paleta Santa Drift · 512 × 512 px · textura obligatòria", fill=(244, 234, 214), font=font(26, True))
    big = img.resize((1024, 1024), Image.NEAREST)
    ox, oy = 150, 70
    g.paste(big.crop((0, 0, 512, 512)), (ox, oy))
    for r, (name, cols) in enumerate(ROWS):
        col = (255, 138, 42) if name == "COLOR TRINEU" else (244, 234, 214)
        d.text((20, oy + r * 64 + 22), name if len(name) < 13 else name.replace(" i ", "\ni "), fill=col, font=font(15, True))
        for c, h in enumerate(cols):
            v = rgb(h); txt = (0, 0, 0) if sum(v) > 380 else (255, 255, 255)
            d.text((ox + c * 64 + 4, oy + r * 64 + 3), f"{r},{c}", fill=txt, font=font(12))
            d.text((ox + c * 64 + 3, oy + r * 64 + 48), "#" + h.upper(), fill=txt, font=font(10))
    ey = oy + 512 + 26
    g.paste(big.crop((0, 512, 512, 1024)), (ox, ey))
    d.text((20, ey + 4), "Ulls", fill=(244, 234, 214), font=font(17, True))
    d.text((20, ey + 28), "caselles de\n64 px", fill=(170, 163, 187), font=font(12))
    for i, kind in enumerate(EYES):
        x, y = ox + (i % 4) * 128, ey + (i // 4) * 128
        d.rectangle([x, y + 108, x + 127, y + 127], fill=(26, 26, 46))
        d.text((x + 4, y + 110), kind, fill=(244, 234, 214), font=font(12))
    gx = ox + 512
    for i, (name, _) in enumerate(GRADIENTS):
        y = oy + i * 64 if i < 8 else ey + (i - 8) * 64
        g.paste(big.crop((512, i * 64, 1024, i * 64 + 64)), (gx, y))
        bright = sum(img.getpixel((280, i * 32 + 16))) > 380
        key = name in ("COLOR TRINEU", "ADORNS")
        col = (255, 255, 255) if key else ((0, 0, 0) if bright else (255, 255, 255))
        d.text((gx + 8, y + 22), "Degradat · " + name + ("  (es repinta al joc)" if key else ""), fill=col, font=font(15, key), stroke_width=2 if key else 0, stroke_fill=(26, 26, 46))
    d.text((20, H - 32), "Interpolació Closest a Blender · cada cara al centre d'una casella o dins d'una franja · COLOR TRINEU i ADORNS = colors que tria el jugador al garatge",
           fill=(170, 163, 187), font=font(12))
    g.save(os.path.join(out, "paleta-guia.png"))

if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    img = build(out); guide(img, out, out)
    json.dump({"rows": ROWS, "gradients": GRADIENTS, "eyes": EYES}, open(os.path.join(out, "paleta-santa-drift.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("ok")
