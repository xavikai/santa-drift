// Comprovador dels assets de l'alumnat: mides, paleta, triangles, ossos i imatges de la interfície.
// Menú: Santa Drift > Alumnat > Comprova els assets. També escriu Assets/ALUMNAT/INFORME.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SantaDrift.Alumnat;
using UnityEditor;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools {

public sealed class AlumnatValidator : EditorWindow
{
    public enum Level { Ok, Avis, Error }
    public sealed class Line { public Level Level; public string File, Text; }

    Vector2 scroll; List<Line> lines = new();

    [MenuItem("Santa Drift/Alumnat/Comprova els assets")]
    public static void Open()
    {
        AlumnatImport.Rebuild();
        var w = GetWindow<AlumnatValidator>("Comprovació ALUMNAT");
        w.lines = Run(out _);
        w.Show();
    }

    void OnGUI()
    {
        if (GUILayout.Button("Torna a comprovar", GUILayout.Height(28))) { AlumnatImport.Rebuild(); lines = Run(out _); }
        int e = lines.Count(l => l.Level == Level.Error), a = lines.Count(l => l.Level == Level.Avis);
        EditorGUILayout.HelpBox(e > 0 ? $"{e} errors i {a} avisos. Els errors s'han de corregir." : a > 0 ? $"Cap error, {a} avisos." : "Tot correcte!", e > 0 ? MessageType.Error : a > 0 ? MessageType.Warning : MessageType.Info);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        string file = null;
        foreach (var l in lines)
        {
            if (l.File != file) { file = l.File; EditorGUILayout.Space(6); EditorGUILayout.LabelField(file, EditorStyles.boldLabel); }
            var style = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
            string color = l.Level == Level.Error ? "#ff6b6b" : l.Level == Level.Avis ? "#ffcc55" : "#7ddf8a";
            string mark = l.Level == Level.Error ? "✖" : l.Level == Level.Avis ? "!" : "✔";
            EditorGUILayout.LabelField($"<color={color}>{mark}</color>  {l.Text}", style);
        }
        EditorGUILayout.EndScrollView();
    }

    // ---------------------------------------------------------------------
    public static List<Line> Run(out string report)
    {
        var lines = new List<Line>();
        void Add(Level level, string file, string text) => lines.Add(new Line { Level = level, File = file, Text = text });

        var models = AlumnatImport.Files(AlumnatImport.ModelsFolder, ".glb", ".gltf", ".fbx", ".obj", ".blend").ToList();
        foreach (var path in models)
        {
            string file = Path.GetFileName(path);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".glb" && ext != ".gltf") { Add(Level.Error, file, "Format no admès: exporta en glTF Binary (.glb) des de Blender."); continue; }
            var slot = AlumnatImport.SlotForFile(path);
            if (slot == null) { Add(Level.Error, file, "El nom no correspon a cap peça. Ha d'acabar amb el nom de la peça, per exemple 3d-garcia-marta-avet.glb. Peces: " + string.Join(", ", Slot.All.Select(s => s.Key))); continue; }
            if (slot.Key.StartsWith("adorn-", StringComparison.Ordinal)) { Add(Level.Avis, file, "Exporta l'ornament com a part del GLB complet del trineu."); continue; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Add(Level.Error, file, "Unity no ha pogut importar el fitxer. Torna'l a exportar des de Blender (glTF Binary)."); continue; }
            CheckModel(slot, path, prefab, (lv, t) => Add(lv, file, t));
            if (slot.Rig == Rig.Conductor)
            {
                string name = AlumnatImport.ReadCharacterName(path, out string error);
                string nameFile = Path.ChangeExtension(file, ".txt");
                if (error != null) Add(Level.Error, nameFile, error);
                else if (name != null) Add(Level.Ok, nameFile, $"Nom al garatge: {name}.");
            }
        }
        var catalog = AssetDatabase.LoadAssetAtPath<AlumnatCatalog>(AlumnatImport.CatalogPath);
        foreach (var group in models.Select(p => (p, s: AlumnatImport.SlotForFile(p))).Where(x => x.s != null).GroupBy(x => x.s.Key).Where(g => g.Count() > 1))
        {
            string used = catalog ? catalog.models.FirstOrDefault(m => m.key == group.Key)?.file : null;
            if (group.Count(x => Path.GetFileNameWithoutExtension(x.p) != group.Key) > 1)
                Add(Level.Avis, Path.GetFileName(used ?? group.First().p), $"Més d'una entrega per a {group.Key}. El joc fa servir {Path.GetFileName(used ?? "")}.");
        }

        foreach (var path in AlumnatImport.Files(AlumnatImport.UiFolder, ".png", ".jpg", ".jpeg", ".psd", ".tif", ".tiff"))
        {
            string file = Path.GetFileName(path), key = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png") { Add(Level.Error, file, "Exporta les imatges de la interfície en PNG (amb transparència)."); continue; }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            int w = texture ? texture.width : 0, h = texture ? texture.height : 0;
            if (importer != null) importer.GetSourceTextureWidthAndHeight(out w, out h);
            CheckImage(key, w, h, (lv, t) => Add(lv, file, t));
        }
        foreach (var path in AlumnatImport.Files(AlumnatImport.CircuitsFolder, ".json"))
        {
            string file = Path.GetFileName(path);
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            var problems = text ? SantaDrift.Circuits.CircuitPlan.Check(text.text) : new List<string> { "No s'ha pogut llegir el fitxer." };
            if (problems.Count == 0) Add(Level.Ok, file, "Circuit correcte: es pot triar al menú.");
            foreach (var p in problems) Add(Level.Error, file, p);
        }
        var layout = catalog ? catalog.uiLayout : null;
        if (layout)
        {
            if (UiLayout.IsValid(layout.text)) Add(Level.Ok, UiLayout.FileName, "Distribució dels botons correcta.");
            else Add(Level.Error, UiLayout.FileName, "Torna a desar la distribució des de Proves de la interfície.");
        }
        if (lines.Count == 0) Add(Level.Ok, "ALUMNAT", "Encara no hi ha cap fitxer a Assets/ALUMNAT (Models, UI o Circuits).");

        var sb = new StringBuilder();
        sb.AppendLine($"Comprovació dels assets de l'alumnat · {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Errors: {lines.Count(l => l.Level == Level.Error)} · Avisos: {lines.Count(l => l.Level == Level.Avis)}");
        foreach (var g in lines.GroupBy(l => l.File))
        {
            sb.AppendLine(); sb.AppendLine(g.Key);
            foreach (var l in g) sb.AppendLine((l.Level == Level.Error ? "  ERROR  " : l.Level == Level.Avis ? "  AVÍS   " : "  OK     ") + l.Text);
        }
        report = sb.ToString();
        try { Directory.CreateDirectory(AlumnatImport.Root); File.WriteAllText(Path.Combine(AlumnatImport.Root, "INFORME.txt"), report); } catch { }
        return lines;
    }

    // ---------------------------------------------------------------------
    static void CheckModel(Slot slot, string path, GameObject prefab, Action<Level, string> add)
    {
        var instance = (GameObject)UnityEngine.Object.Instantiate(prefab);
        instance.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            add(Level.Ok, $"Peça: {slot.Name} ({slot.Key}).");
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            var meshes = new List<(Mesh mesh, Matrix4x4 matrix)>();
            foreach (var r in renderers)
            {
                if (r is SkinnedMeshRenderer sk && sk.sharedMesh) meshes.Add((sk.sharedMesh, sk.transform.localToWorldMatrix));
                else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh) meshes.Add((mf.sharedMesh, r.transform.localToWorldMatrix));
            }
            if (meshes.Count == 0) { add(Level.Error, "No hi ha cap malla dins del fitxer."); return; }
            var min = Vector3.positiveInfinity; var max = Vector3.negativeInfinity; int tris = 0; bool uvs = true;
            foreach (var (mesh, m) in meshes)
            {
                foreach (var v in mesh.vertices) { var w = m.MultiplyPoint3x4(v); min = Vector3.Min(min, w); max = Vector3.Max(max, w); }
                tris += mesh.triangles.Length / 3;
                if (mesh.uv == null || mesh.uv.Length == 0) uvs = false;
            }
            var size = max - min;
            if (slot.Height > 0)
            {
            // Alçada (a l'anella, el diàmetre).
            float height = size.y, expected = slot.Height, ratio = height / expected;
            string h = $"{height:0.00} m (referència {expected:0.00} m)";
            if (ratio < .7f || ratio > 1.3f) add(Level.Error, $"Alçada {h}. Revisa l'escala: 1 unitat de Blender = 1 metre i Unit Scale 1.000.");
            else if (ratio < .85f || ratio > 1.15f) add(Level.Avis, $"Alçada {h}. Una mica diferent de la referència.");
            else add(Level.Ok, $"Alçada {h}.");
            // Origen: base a terra i centrat (l'anella, al centre del forat).
            bool centered = slot.Key == "anella-vent";
            float baseY = centered ? (min.y + max.y) / 2 : min.y;
            if (Mathf.Abs(baseY) > Mathf.Max(.06f, expected * .06f))
                add(Level.Error, centered ? $"L'origen ha de ser al centre del forat (ara és a {baseY:0.00} m del centre)." : $"La base no és a terra: el punt més baix és a Z = {min.y:0.00} m. Posa l'origen al centre de la base (Z = 0).");
            var center = (min + max) / 2;
            if (Mathf.Abs(center.x) > Mathf.Max(.15f, size.x * .25f) || (!slot.Key.StartsWith("conductor-") && Mathf.Abs(center.z) > Mathf.Max(.2f, size.z * .3f)))
                add(Level.Avis, $"El model no està centrat sobre l'origen (desplaçat {center.x:0.00} m en X i {-center.z:0.00} m en Y de Blender).");
            }
            else add(Level.Ok, $"Panell de peça de circuit: {size.x:0} x {size.z:0} m, fins a {max.y:0.0} m d'alçada. Recorda deixar lliure la calçada.");
            if (slot.Key.StartsWith("trineu-") && (size.z < 2.4f || size.z > 3.6f)) add(Level.Avis, $"Llargada del trineu {size.z:0.00} m (referència 3,0 m, eix Y de Blender). Comprova que el davant mira cap a -Y.");
            // Triangles i pes.
            if (tris > slot.MaxTriangles) add(Level.Error, $"{tris} triangles: el màxim és {slot.MaxTriangles}. Simplifica el model (Decimate o menys segments).");
            else add(Level.Ok, $"{tris} triangles (màxim {slot.MaxTriangles}).");
            float kb = new FileInfo(path).Length / 1024f;
            if (kb > slot.MaxKB) add(Level.Avis, $"El fitxer pesa {kb:0} KB (màxim {slot.MaxKB} KB). Treu textures o materials que no facis servir.");
            // Paleta i UV.
            if (!uvs) add(Level.Error, "Hi ha peces sense UV: totes han d'estar desplegades sobre la paleta.");
            var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
            var textures = materials.SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t => t).Distinct().ToList();
            if (materials.Count > 1) add(Level.Avis, $"Té {materials.Count} materials: n'hi ha d'haver un de sol amb la paleta. (El joc hi posa la paleta igualment.)");
            if (textures.Count == 0) add(Level.Error, "El material no té cap textura: fes servir la paleta oficial (paleta-santa-drift.png) a Base Color.");
            else if (textures.Count > 1 || textures.Any(t => t.width != 512 || t.height != 512 || !t.name.ToLowerInvariant().Contains("paleta")))
                add(Level.Avis, "La textura no sembla la paleta oficial (512x512, paleta-santa-drift.png). El joc fa servir sempre la paleta oficial amb els teus UV.");
            else add(Level.Ok, "Material amb la paleta oficial.");
            // Rig.
            if (slot.Rig != Rig.None)
            {
                var skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var names = new HashSet<string>(instance.GetComponentsInChildren<Transform>(true).Select(t => t.name));
                if (skinned.Length == 0) add(Level.Error, "No té esquelet (rig). Fes servir la plantilla amb ossos i enganxa-hi la malla (Ctrl+P > With Automatic Weights).");
                var missing = slot.Bones.Where(b => !names.Contains(b)).ToList();
                var required = slot.Rig == Rig.Conductor ? new[] { "arrel", "cos", "cap" } : new[] { "arrel", "cos", "cap", "pota_davant.L", "pota_davant.R", "pota_darrere.L", "pota_darrere.R" };
                var missingRequired = missing.Where(required.Contains).ToList();
                if (missingRequired.Count > 0) add(Level.Error, "Falten ossos amb el nom exacte: " + string.Join(", ", missingRequired) + ". El joc mou els ossos pel nom.");
                var optional = missing.Except(missingRequired).ToList();
                if (optional.Count > 0) add(Level.Avis, "Ossos opcionals que no hi són (aquelles parts no es mouran): " + string.Join(", ", optional));
                int bones = skinned.SelectMany(s => s.bones).Where(b => b).Distinct().Count();
                if (bones > slot.MaxBones) add(Level.Avis, $"{bones} ossos: el màxim recomanat és {slot.MaxBones}.");
                if (missingRequired.Count == 0 && skinned.Length > 0) add(Level.Ok, $"Esquelet correcte ({bones} ossos).");
                // Orientació: el cap ha d'anar al davant (-Y a Blender, +Z al fitxer glTF).
                var cap = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "cap");
                var root = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "cos") ?? instance.transform;
                if (slot.Rig == Rig.Animal && cap && cap.position.z < root.position.z - .05f) add(Level.Error, "L'animal mira al revés: el cap ha d'anar cap a -Y a Blender.");
                var left = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "pota_davant.L" || t.name == "bras.L");
                if (left && left.position.x > .05f) add(Level.Avis, "Els ossos .L han d'anar al costat esquerre del personatge (+X a Blender).");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }

    public static void CheckImage(string key, int w, int h, Action<Level, string> add)
    {
        foreach (var piece in UnityDemo.UiSkin.Pieces)
        {
            string state = key == piece.File ? "" : piece.States.Select(s => piece.File + "-" + s).Contains(key) ? key.Substring(piece.File.Length + 1) : null;
            if (state == null) continue;
            Size(piece.Width, piece.Height, piece.Fit == UnityDemo.UiSkin.Fit.Contain);
            add(Level.Ok, $"{piece.Where}{(state.Length > 0 ? " · estat " + state : "")}.");
            return;
        }
        if (UnityDemo.UiSkin.Icons.Any(i => i.file == key)) { Size(96, 96, false); add(Level.Ok, "Icona: " + UnityDemo.UiSkin.Icons.First(i => i.file == key).where + "."); return; }
        if (UnityDemo.UiSkin.Countdown.Contains(key)) { Size(512, 384, true); add(Level.Ok, "Compte enrere."); return; }
        add(Level.Error, "Nom de peça desconegut: el joc no el farà servir. Mira els noms a mides-ui.csv (per exemple boto-principal-hover.png).");

        void Size(int ew, int eh, bool free)
        {
            if (w == ew && h == eh) { add(Level.Ok, $"Mida {w}x{h} px."); return; }
            float ratio = (float)w / Mathf.Max(1, h), expected = (float)ew / eh;
            if (free && w <= ew * 1.5f && h <= eh * 1.5f) { add(Level.Ok, $"Mida {w}x{h} px (màxim {ew}x{eh})."); return; }
            if (w > ew * 2 || h > eh * 2) add(Level.Error, $"Mida {w}x{h} px: massa gran. Ha de fer {ew}x{eh} px.");
            else add(Math.Abs(ratio - expected) > .1f ? Level.Error : Level.Avis, $"Mida {w}x{h} px: ha de fer {ew}x{eh} px (no canviïs la mida del llenç de la plantilla).");
        }
    }
}
}
