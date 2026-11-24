// Assets de l'alumnat: models 3D (GLB) que substitueixen els models fets per codi.
// Si una peça no té fitxer, el joc continua fent servir el model original.
using System.Collections.Generic;
using SantaDrift.Engine;
using U = UnityEngine;
namespace SantaDrift.Alumnat {

public static partial class Models
{
    static AlumnatCatalog _catalog; static bool _loaded;
    public static AlumnatCatalog Catalog
    {
        get { if (!_loaded) { _loaded = true; _catalog = U.Resources.Load<AlumnatCatalog>("AlumnatCatalog"); } return _catalog; }
    }
    // Per a les proves: permet tornar a llegir el catàleg.
    public static void Reload() { _loaded = false; Palette.Clear(); }
    // Les proves de Unity hi posen un catàleg fet a mida (null = torna al de Resources).
    public static void UseCatalog(AlumnatCatalog catalog) { _catalog = catalog; _loaded = catalog != null; Palette.Clear(); }

    public static U.GameObject Prefab(string slot) => Catalog ? Catalog.Model(slot) : null;
    public static bool Has(string slot) => Prefab(slot) != null;

    // Blender (davant -Y) -> glTF (davant +Z) -> Unity (davant +Z). El joc mira cap a -Z: es gira mitja volta.
    public const float FrontYaw = 180;

    // Posa el model de l'alumne dins de parent. Retorna el node creat, o null si la peça no té model.
    public static Node3D Spawn(string slot, Node3D parent, Vector3 at, float scale = 1, Color? paint = null, Color? trim = null, bool keepPalette = false)
    {
        var catalog = Catalog;
        var entry = catalog ? catalog.FindModel(slot) : null;
        return Spawn(entry, parent, at, scale, paint, trim, keepPalette);
    }

    internal static Node3D Spawn(AlumnatCatalog.ModelEntry entry, Node3D parent, Vector3 at, float scale = 1,
        Color? paint = null, Color? trim = null, bool keepPalette = false, bool applyPalette = true)
    {
        if (entry == null || !entry.model) return null;
        var node = new Node3D { Name = "Alumnat · " + entry.key, Position = at }; parent.AddChild(node);
        node.Scale = Vector3.One * scale;
        var holder = new U.GameObject("GLB");
        holder.transform.SetParent(node.Go.transform, false);
        holder.transform.localRotation = U.Quaternion.Euler(0, FrontYaw, 0);
        var instance = U.Object.Instantiate(entry.model, holder.transform, false);
        instance.name = entry.key;
        if (applyPalette) Palette.ApplyTo(instance, paint ?? Art.Red, trim ?? Art.Gold, keepPalette && !entry.useRaceColors);
        return node;
    }
    public static bool Place(string slot, Node3D parent, Vector3 at, float scale = 1, Color? paint = null, Color? trim = null, bool keepPalette = false)
        => Spawn(slot, parent, at, scale, paint, trim, keepPalette) != null;
}

// Paleta oficial (512x512). Les zones COLOR TRINEU i ADORNS es repinten amb els colors del jugador.
public static class Palette
{
    static readonly Dictionary<string, U.Material> _materials = new();
    public static void Clear() => _materials.Clear();

    public static U.Material Material(Color paint, Color trim, bool keepPalette = false)
    {
        string key = keepPalette ? "original" : $"{paint.R:F3},{paint.G:F3},{paint.B:F3}/{trim.R:F3},{trim.G:F3},{trim.B:F3}";
        if (_materials.TryGetValue(key, out var cached) && cached) return cached;
        var source = Models.Catalog ? Models.Catalog.palette : null;
        var shader = U.Shader.Find("Universal Render Pipeline/Simple Lit");
        var material = new U.Material(shader) { name = "Paleta Santa Drift " + key, enableInstancing = true };
        if (source)
        {
            var texture = keepPalette ? source : Tint(source, paint, trim);
            material.SetTexture("_BaseMap", texture); material.mainTexture = texture;
        }
        material.SetColor("_BaseColor", U.Color.white);
        material.SetFloat("_Smoothness", .12f);
        _materials[key] = material;
        return material;
    }

    // Unity numera les files de la textura des de baix: la fila 7 de colors (y 224-255 al PNG) és y 256-287.
    public static readonly U.RectInt PaintCells = new(0, 256, 256, 32), PaintBar = new(256, 32, 256, 32), TrimBar = new(256, 0, 256, 32);

    public static U.Texture2D Tint(U.Texture2D source, Color paint, Color trim)
    {
        var pixels = source.GetPixels32();
        int w = source.width, h = source.height;
        float sx = w / 512f, sy = h / 512f;
        void Repaint(U.RectInt r, bool isTrim)
        {
            var target = isTrim ? trim : paint;
            for (int y = (int)(r.y * sy); y < (int)((r.y + r.height) * sy); y++)
                for (int x = (int)(r.x * sx); x < (int)((r.x + r.width) * sx); x++)
                {
                    var p = pixels[y * w + x];
                    // Clau magenta (COLOR TRINEU): R = intensitat, G = aclarit.
                    // Clau verda (ADORNS): G = intensitat, R = aclarit.
                    float value = isTrim ? p.g / 229f : p.r / 255f, light = isTrim ? p.r / 255f : p.g / 255f;
                    value = U.Mathf.Clamp01(value);
                    var c = new U.Color(target.R * value, target.G * value, target.B * value);
                    c = U.Color.Lerp(c, U.Color.white, light * .85f);
                    pixels[y * w + x] = new U.Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255);
                }
        }
        Repaint(PaintCells, false); Repaint(PaintBar, false); Repaint(TrimBar, true);
        var copy = new U.Texture2D(w, h, U.TextureFormat.RGBA32, false) { name = "Paleta (trineu)", filterMode = U.FilterMode.Point, wrapMode = U.TextureWrapMode.Clamp };
        copy.SetPixels32(pixels); copy.Apply(false, true);
        return copy;
    }

    // Tots els materials del model passen a ser la paleta del joc (els colors surten dels UV).
    public static void ApplyTo(U.GameObject root, Color paint, Color trim, bool keepPalette = false)
    {
        var material = Material(paint, trim, keepPalette);
        foreach (var renderer in root.GetComponentsInChildren<U.Renderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = material;
            renderer.sharedMaterials = mats;
            renderer.shadowCastingMode = U.Rendering.ShadowCastingMode.On;
            // Fora de càmera no es recalcula l'esquelet. Els límits s'eixamplen 1 m perquè el moviment dels ossos no faci desaparèixer el model.
            if (renderer is U.SkinnedMeshRenderer skinned) { skinned.updateWhenOffscreen = false; var bounds = skinned.localBounds; bounds.Expand(1f); skinned.localBounds = bounds; }
        }
    }
}

// Rig mínim de l'alumnat: ossos amb nom fix que el joc fa girar.
public sealed class StudentRig
{
    readonly U.Transform _space;
    readonly List<(string name, U.Transform bone, U.Quaternion rest)> _bones = new();
    readonly Dictionary<string, U.Vector3> _pose = new();
    public StudentRig(Node3D space)
    {
        _space = space.Go.transform;
        var found = new Dictionary<string, U.Transform>();
        void Walk(U.Transform t) { if (!found.ContainsKey(t.gameObject.name)) found[t.gameObject.name] = t; for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i)); }
        Walk(_space);
        // Ordre de pares a fills: primer arrel, després cos, després la resta.
        foreach (var name in new[] { "arrel", "cos", "cap", "cua", "bras.L", "bras.R", "pota_davant.L", "pota_davant.R", "pota_darrere.L", "pota_darrere.R" })
            if (found.TryGetValue(name, out var bone)) _bones.Add((name, bone, bone.localRotation));
    }
    public int BoneCount => _bones.Count;
    public bool Has(string name) { foreach (var b in _bones) if (b.name == name) return true; return false; }
    // Angles en radians, als eixos del joc (X = cap amunt/avall, Y = gir, Z = inclinació).
    public void Set(string bone, float x, float y = 0, float z = 0) => _pose[bone] = new U.Vector3(x, y, z) * U.Mathf.Rad2Deg;
    public void Apply()
    {
        var space = _space.rotation;
        foreach (var (name, bone, rest) in _bones)
        {
            bone.localRotation = rest;
            if (!_pose.TryGetValue(name, out var e) || e.sqrMagnitude < 1e-6f) continue;
            var parent = bone.parent ? bone.parent.rotation : U.Quaternion.identity;
            var delta = space * U.Quaternion.Euler(e) * U.Quaternion.Inverse(space);
            bone.localRotation = U.Quaternion.Inverse(parent) * delta * parent * rest;
        }
    }
}
}

namespace SantaDrift.Alumnat {
// Rig del conductor associat a cada model de trineu.
public static class Rigs
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Node3D, StudentRig> _rigs = new();
    public static void Attach(Node3D model, StudentRig rig) => _rigs.AddOrUpdate(model, rig);
    public static StudentRig Get(Node3D model) => model != null && _rigs.TryGetValue(model, out var rig) ? rig : null;
}
}
