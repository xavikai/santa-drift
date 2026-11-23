"""Genera els models de referència de Santa Drift (GLB) i l'escena d'inici de Blender.

Entrada: dump.json (geometria exacta dels models del joc, exportada amb la simulació del joc).
Sortida:
  models-referencia/<peça>.glb   un model per peça, mapat a la paleta i amb rig si cal
  santa-drift-inici.blend        totes les referències en fila + material de paleta preparat
  mides-models.json              mides i triangles de cada referència
Ús: python genera-referencies.py dump.json paleta-santa-drift.png paleta-santa-drift.json sortida/
"""
import sys, os, json, math
import bpy, bmesh
from mathutils import Vector

dump_path, palette_png, palette_json, out = sys.argv[1:5]
os.makedirs(os.path.join(out, "models-referencia"), exist_ok=True)
data = json.load(open(dump_path))
pal = json.load(open(palette_json, encoding="utf-8"))

# ---- Caselles de la paleta -------------------------------------------------
def rgb(h): return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))
cells = []
for r, (name, cols) in enumerate(pal["rows"]):
    if name == "COLOR TRINEU": continue
    for c, h in enumerate(cols): cells.append((rgb(h), (c * 32 + 16) / 512, 1 - (r * 32 + 16) / 512))
PAINT_UV = ((2 * 32 + 16) / 512, 1 - (7 * 32 + 16) / 512)          # COLOR TRINEU, casella 7,2 (#FF00FF)
TRIM_UV = ((256 + 128) / 512, 1 - (15 * 32 + 16) / 512)              # franja ADORNS
def uv_for(color):
    if abs(color[0] - 1) < .01 and color[1] < .01 and abs(color[2] - 1) < .01: return PAINT_UV
    if color[0] < .01 and abs(color[1] - .898) < .01 and abs(color[2] - .627) < .01: return TRIM_UV
    best = min(cells, key=lambda c: sum((c[0][i] - color[i]) ** 2 for i in range(3)))
    return best[1], best[2]

# ---- Peces: alçada, límits, rig ---------------------------------------------
CONDUCTOR = ["arrel", "cos", "cap", "bras.L", "bras.R"]
ANIMAL = ["arrel", "cos", "cap", "cua", "pota_davant.L", "pota_davant.R", "pota_darrere.L", "pota_darrere.R"]
LIMITS = {"conductor": 1500, "animal": 1200, "trineu": 1500, "regal": 300, "caixa-sorpresa": 400, "anella-vent": 800,
          "tio-pista": 800, "bola-de-neu": 300, "ninot-obstacle": 600, "avet": 300, "casa": 800, "fanal": 150,
          "caganer-amagat": 800, "arbre-gegant": 3000}
def limit(key):
    for k, v in LIMITS.items():
        if key.startswith(k): return v
    return 800
def rig_of(key): return CONDUCTOR if key.startswith("conductor-") else ANIMAL if key.startswith("animal-") else None

# ---- Escena ------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'; scene.unit_settings.scale_length = 1.0; scene.unit_settings.length_unit = 'METERS'

image = bpy.data.images.load(palette_png); image.name = "paleta-santa-drift.png"
mat = bpy.data.materials.new("Paleta Santa Drift")
mat.use_nodes = True
nt = mat.node_tree; bsdf = nt.nodes.get("Principled BSDF")
tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = image; tex.interpolation = 'Closest'; tex.location = (-400, 200)
nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = .85
if "Specular IOR Level" in bsdf.inputs: bsdf.inputs["Specular IOR Level"].default_value = .2

refs = bpy.data.collections.new("REFERÈNCIES"); scene.collection.children.link(refs)
mine = bpy.data.collections.new("EL MEU MODEL"); scene.collection.children.link(mine)

def to_blender(x, y, z):
    # Espai del joc a Unity (davant -Z, esquerra +X) -> Blender (davant -Y, esquerra +X, Z amunt).
    return Vector((x, z, y))

def build_mesh(key, parts):
    me = bpy.data.meshes.new(key)
    bm = bmesh.new(); uv_layer = bm.loops.layers.uv.new("UVMap")
    deform = bm.verts.layers.deform.verify()
    rig = rig_of(key) or []
    groups = {b: i for i, b in enumerate(rig)}
    for p in parts:
        flat = p["v"]; verts = []
        for i in range(0, len(flat), 3):
            v = bm.verts.new(to_blender(flat[i], flat[i + 1], flat[i + 2]))
            if rig: v[deform][groups.get(p["bone"], groups["cos"])] = 1.0
            verts.append(v)
        uv = uv_for(p["color"]); t = p["t"]
        for i in range(0, len(t), 3):
            tri = [verts[t[i]], verts[t[i + 1]], verts[t[i + 2]]]
            if len({id(v) for v in tri}) < 3: continue
            try: f = bm.faces.new(tri)
            except ValueError: continue
            for loop in f.loops: loop[uv_layer].uv = uv
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(key, me); refs.objects.link(ob)
    for b in rig: ob.vertex_groups.new(name=b)
    me.materials.append(mat)
    for poly in me.polygons: poly.use_smooth = False
    return ob

def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def decimate(ob, target):
    n = tri_count(ob)
    if n <= target: return
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    m = ob.modifiers.new("Decimate", 'DECIMATE'); m.ratio = target / n; m.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=m.name)
    ob.select_set(False)

def bounds(ob, names):
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices
          if any(ob.vertex_groups[g.group].name in names for g in v.groups if g.weight > .5)]
    if not vs: return None
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx

def add_rig(key, ob):
    rig = rig_of(key)
    arm = bpy.data.armatures.new(key + "-rig"); arm_ob = bpy.data.objects.new(key + "-rig", arm)
    refs.objects.link(arm_ob)
    bpy.context.view_layer.objects.active = arm_ob
    for o in bpy.context.selected_objects: o.select_set(False)
    arm_ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones
    def bone(name, head, tail, parent=None):
        b = eb.new(name); b.head = head; b.tail = tail
        if (b.tail - b.head).length < .02: b.tail = b.head + Vector((0, 0, .1))
        if parent: b.parent = eb[parent]
        return b
    body = bounds(ob, ["cos"]); head = bounds(ob, ["cap"])
    bone("arrel", Vector((0, 0, 0)), Vector((0, 0, .25)))
    if key.startswith("conductor-"):
        neck = head[0].z if head else body[1].z
        bone("cos", Vector((0, (body[0].y + body[1].y) / 2, max(.05, body[0].z))), Vector((0, (body[0].y + body[1].y) / 2, neck)), "arrel")
        if head: bone("cap", Vector((0, (head[0].y + head[1].y) / 2, neck)), Vector((0, (head[0].y + head[1].y) / 2, head[1].z)), "cos")
        for side in ("L", "R"):
            b = bounds(ob, ["bras." + side])
            if not b: continue
            cx, cz = (b[0].x + b[1].x) / 2, (b[0].z + b[1].z) / 2
            bone("bras." + side, Vector((cx, b[1].y, cz)), Vector((cx, b[0].y, cz)), "cos")
    else:
        cy, cz = (body[0].y + body[1].y) / 2, (body[0].z + body[1].z) / 2
        bone("cos", Vector((0, body[1].y * .7 + cy * .3, cz)), Vector((0, body[0].y * .7 + cy * .3, cz)), "arrel")
        if head: bone("cap", Vector((0, head[1].y, head[0].z)), Vector((0, head[0].y, head[1].z)), "cos")
        tail = bounds(ob, ["cua"])
        if tail: bone("cua", Vector((0, tail[0].y, (tail[0].z + tail[1].z) / 2)), Vector((0, tail[1].y + .15, (tail[0].z + tail[1].z) / 2)), "cos")
        for name in ANIMAL[4:]:
            b = bounds(ob, [name])
            if not b: continue
            cx, cy2 = (b[0].x + b[1].x) / 2, (b[0].y + b[1].y) / 2
            bone(name, Vector((cx, cy2, b[1].z)), Vector((cx, cy2, b[0].z)), "cos")
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.parent = arm_ob
    mod = ob.modifiers.new("Armature", 'ARMATURE'); mod.object = arm_ob
    return arm_ob

def export(objs, path):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True,
                              export_texcoords=True, export_normals=True, export_materials='EXPORT',
                              export_image_format='AUTO', export_skins=True, export_animations=False,
                              export_morph=False, export_apply=False, export_draco_mesh_compression_enable=False)

sizes = {}
x_cursor = 0.0
group_rows = {"conductor": 0, "trineu": 1, "animal": 2}
row_x = {}
for key, parts in data.items():
    ob = build_mesh(key, parts)
    lim = limit(key)
    decimate(ob, int(lim * .8))
    arm = add_rig(key, ob) if rig_of(key) else None
    objs = [arm, ob] if arm else [ob]
    path = os.path.join(out, "models-referencia", key + ".glb")
    export(objs, path)
    vs = [v.co for v in ob.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    sizes[key] = {"alcada_z": round(mx.z - mn.z, 3), "ample_x": round(mx.x - mn.x, 3), "fons_y": round(mx.y - mn.y, 3),
                  "base_z": round(mn.z, 3), "triangles": tri_count(ob), "limit_triangles": lim,
                  "ossos": len(rig_of(key) or []), "kb": round(os.path.getsize(path) / 1024, 1)}
    # Posició a l'escena d'inici: files per grups, separats per l'amplada.
    row = next((r for g, r in group_rows.items() if key.startswith(g)), 3 if mx.z - mn.z < 7 else 4)
    width = max(mx.x - mn.x, 1.0) + 1.2
    x = row_x.get(row, 0.0) + width / 2
    row_x[row] = row_x.get(row, 0.0) + width
    root = arm if arm else ob
    root.location = Vector((x, row * 7.0 + (14 if row == 4 else 0), 0))
    print(key, sizes[key])

json.dump(sizes, open(os.path.join(out, "mides-models.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
image.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(out, "santa-drift-inici.blend")), compress=True)
print("ok")
