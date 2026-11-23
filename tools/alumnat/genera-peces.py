"""Genera les referències de les peces de circuit (GLB) i l'escena santa-drift-peces.blend.

Cada peça comença a l'origen i avança cap a -Y (el davant). Les corbes giren a l'esquerra (+X);
el joc fa servir el mateix model en mirall per a les corbes a la dreta.
Mostra: la calçada (40 m, la posa el joc), els marges de neu, els plans de tall dels extrems (vermell)
i els punts de connexió a 25 m del centre (groc), on han d'acabar tanques i parets.
Ús: python genera-peces.py paleta-santa-drift.png sortida/
"""
import sys, os, math, json
import bpy, bmesh
from mathutils import Vector

palette_png, out = sys.argv[1:3]
os.makedirs(os.path.join(out, "models-referencia"), exist_ok=True)
R = 55.0
def arc(deg): return R * math.radians(deg)
PIECES = [
    ("pista-sortida", 40, 0, 0, None), ("pista-recta", 40, 0, 0, None), ("pista-recta-llarga", 80, 0, 0, None),
    ("pista-corba-30", arc(30), 30, 0, None), ("pista-corba-45", arc(45), 45, 0, None), ("pista-corba-90", arc(90), 90, 0, None),
    ("pista-pujada", 60, 0, 6, None), ("pista-baixada", 60, 0, -6, "baixada"), ("pista-salt", 60, 0, 0, "salt"),
    ("pista-bifurcacio", 130, 0, 0, "fork"), ("pista-bifurcacio-gorja", 130, 0, 0, "gorge"),
]
HALF, BERM_OUT, CONNECT = 20.0, 24.4, 25.0

def cell(r, c): return ((c * 32 + 16) / 512, 1 - (r * 32 + 16) / 512)
UV_ROAD, UV_SNOW, UV_RED, UV_GOLD, UV_ROCK, UV_LINE = cell(4, 4), cell(4, 1), cell(2, 0), cell(5, 0), cell(6, 3), cell(4, 0)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'; scene.unit_settings.scale_length = 1.0
image = bpy.data.images.load(palette_png); image.name = "paleta-santa-drift.png"
mat = bpy.data.materials.new("Paleta Santa Drift"); mat.use_nodes = True
tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = image; tex.interpolation = 'Closest'
mat.node_tree.links.new(tex.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
refs = bpy.data.collections.new("REFERÈNCIES"); scene.collection.children.link(refs)
mine = bpy.data.collections.new("EL MEU PANELL"); scene.collection.children.link(mine)

def smooth(u): return u * u * (3 - 2 * u)
def window(u, a, b, c, d):
    def ss(e0, e1, x): x = min(max((x - e0) / (e1 - e0), 0), 1); return x * x * (3 - 2 * x)
    return ss(a, b, u) * (1 - ss(c, d, u))

def frame(length, turn, s):
    """Posició i direcció de l'eix a la distància s (Blender: davant -Y, esquerra +X)."""
    if turn == 0: return Vector((0, -s, 0)), Vector((0, -1, 0)), Vector((1, 0, 0))
    a = math.radians(turn) * s / length
    # Gir a l'esquerra: el centre del cercle és a +X.
    p = Vector((R - R * math.cos(a), -R * math.sin(a), 0))
    d = Vector((math.sin(a), -math.cos(a), 0)); left = Vector((math.cos(a), math.sin(a), 0))
    return p, d, left

def height(kind, rise, length, s, lane):
    u = s / length; h = rise * smooth(u) if kind != "baixada" else 6 - 6 * smooth(u)
    if kind == "salt" and 10 <= s < 35: h += 2.6 * ((s - 10) / 25) ** 2
    if kind in ("fork", "gorge") and lane > 0:  # camí alt a l'esquerra (pot quedar a qualsevol costat)
        h += 6.5 * window(u, .22, .42, .72, .726)
    return h

def build(name, length, turn, rise, kind):
    me = bpy.data.meshes.new(name); bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")
    def quad(a, b, c, d, u):
        try:
            f = bm.faces.new([bm.verts.new(a), bm.verts.new(b), bm.verts.new(c), bm.verts.new(d)])
            for l in f.loops: l[uv].uv = u
        except ValueError: pass
    def box(center, size, u, d=None, l=None):
        d = d or Vector((0, -1, 0)); l = l or Vector((1, 0, 0)); up = Vector((0, 0, 1))
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        c = [center + l * x * hx + d * y * hy + up * z * hz for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
        for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            quad(*(c[i] for i in f), u)
    steps = max(4, int(length / 2))
    open_w = lambda u: 10 * window(u, 0, .15, .85, 1) if kind in ("fork", "gorge") else 0
    for i in range(steps):
        s0, s1 = length * i / steps, length * (i + 1) / steps
        p0, _, l0 = frame(length, turn, s0); p1, _, l1 = frame(length, turn, s1)
        w0, w1 = HALF + open_w(s0 / length), HALF + open_w(s1 / length)
        for side in (-1, 1):
            z0 = lambda x, s: Vector((0, 0, height(kind, rise, length, s, x)))
            a = p0 + l0 * 0 + z0(side, s0); b = p0 + l0 * side * w0 + z0(side, s0)
            c = p1 + l1 * side * w1 + z0(side, s1); d = p1 + l1 * 0 + z0(side, s1)
            quad(a, b, c, d, UV_ROAD)
            # Marge de neu (el fa el joc).
            b2 = p0 + l0 * side * (w0 + 4.4) + z0(side, s0) + Vector((0, 0, .6)); c2 = p1 + l1 * side * (w1 + 4.4) + z0(side, s1) + Vector((0, 0, .6))
            quad(b, b2, c2, c, UV_SNOW)
        # Línia del mig (direcció de la marxa).
        if i % 3 == 0:
            p, d, l = frame(length, turn, (s0 + s1) / 2)
            box(p + Vector((0, 0, height(kind, rise, length, (s0 + s1) / 2, 0) + .05)), (.5, 2.2, .1), UV_LINE, d, l)
    if kind in ("fork", "gorge"):
        for i in range(steps):
            s = length * (i + .5) / steps; u = s / length; dv = 4.5 * window(u, .05, .2, .8, .95)
            if dv > .3:
                p, d, l = frame(length, turn, s)
                box(p + Vector((0, 0, 1 + 3.5 * window(u, .1, .3, .75, .92))), (dv * 2, length / steps, 2 + 7 * window(u, .1, .3, .75, .92)), UV_ROCK, d, l)
    # Extrems: plans de tall (vermell, la zona de 48 x 8 m ha de quedar lliure) i connexions (groc, a 25 m).
    for s in (0.0, length):
        p, d, l = frame(length, turn, s); z = Vector((0, 0, height(kind, rise, length, s, 0)))
        for side in (-1, 1):
            box(p + z + l * side * 24 + Vector((0, 0, 4)), (.3, .3, 8), UV_RED, d, l)
            box(p + z + l * side * CONNECT + Vector((0, 0, 1.5)), (.6, .6, 3), UV_GOLD, d, l)
        box(p + z + Vector((0, 0, 8)), (48.3, .3, .3), UV_RED, d, l)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); refs.objects.link(ob); me.materials.append(mat)
    return ob

sizes = {}
x = 0.0
for name, length, turn, rise, kind in PIECES:
    kind = kind or ("pujada" if rise > 0 else None)
    ob = build(name, length, turn, rise if kind != "baixada" else 0, kind)
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    path = os.path.join(out, "models-referencia", name + ".glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_materials='EXPORT', export_animations=False)
    end, _, _ = frame(length, turn, length)
    sizes[name] = {"llargada_m": round(length, 2), "gir_graus": turn, "final_x": round(end.x, 2), "final_y": round(end.y, 2), "kb": round(os.path.getsize(path) / 1024, 1)}
    ob.location = Vector((x, 0, 0)); x += 90 if turn == 0 else 120
json.dump(sizes, open(os.path.join(out, "mides-peces.json"), "w"), indent=1)
image.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(out, "santa-drift-peces.blend")), compress=True)
print(json.dumps(sizes, indent=1))
