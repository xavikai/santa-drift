// Importació dels assets de l'alumnat (carpeta Assets/ALUMNAT).
// Cada cop que s'hi afegeix, es canvia o s'esborra un fitxer, Unity torna a fer el catàleg que llegeix el joc.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SantaDrift.Alumnat;
using UnityEditor;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools {

public sealed class AlumnatImport : AssetPostprocessor
{
    public const string Root = "Assets/ALUMNAT";
    public const string ModelsFolder = Root + "/Models", UiFolder = Root + "/UI", CircuitsFolder = Root + "/Circuits";
    public const string CatalogPath = "Assets/SantaDrift/Resources/AlumnatCatalog.asset";
    public const string PalettePath = "Assets/SantaDrift/Alumnat/paleta-santa-drift.png";
    public const string DefaultUiFolder = "Assets/SantaDrift/Alumnat/UI-original";

    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        if (assetPath == PalettePath)
        {
            // La paleta es llegeix des del codi per repintar COLOR TRINEU i ADORNS.
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.sRGBTexture = true;
        }
        else if (assetPath.StartsWith(UiFolder + "/") || assetPath.StartsWith(DefaultUiFolder + "/"))
        {
            // Imatges de la interfície fetes amb Photoshop: sense mipmaps ni compressió, amb transparència.
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // El fons del menú és la imatge més gran: es carrega a 2048 px d'ample per estalviar memòria al mòbil.
            importer.maxTextureSize = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().StartsWith("fons-menu") ? 2048 : 4096;
        }
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(Root)))
        { EditorApplication.delayCall -= RebuildQuiet; EditorApplication.delayCall += RebuildQuiet; }
    }
    static void RebuildQuiet() => Rebuild();

    // Nom de fitxer -> peça. Admet "avet.glb" o bé "3d-garcia-marta-avet.glb" (curs-cognom-nom-peça).
    public static Slot SlotForFile(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Trim();
        return Slot.All.Where(s => name == s.Key || name.EndsWith("-" + s.Key)).OrderByDescending(s => s.Key.Length).FirstOrDefault();
    }
    public static IEnumerable<string> Files(string folder, params string[] extensions)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return Enumerable.Empty<string>();
        return AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .Where(p => extensions.Contains(Path.GetExtension(p).ToLowerInvariant()));
    }

    [MenuItem("Santa Drift/Alumnat/Actualitza el catàleg")]
    public static AlumnatCatalog Rebuild()
    {
        foreach (var folder in new[] { ModelsFolder, UiFolder, CircuitsFolder })
            if (!AssetDatabase.IsValidFolder(folder)) { Directory.CreateDirectory(folder); AssetDatabase.Refresh(); }
        var catalog = AssetDatabase.LoadAssetAtPath<AlumnatCatalog>(CatalogPath);
        if (!catalog)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            catalog = ScriptableObject.CreateInstance<AlumnatCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        catalog.palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
        catalog.models.Clear(); catalog.images.Clear(); catalog.circuits.Clear(); catalog.font = null;
        // Models: si dos fitxers són de la mateixa peça, mana el més nou.
        foreach (var group in Files(ModelsFolder, ".glb", ".gltf").Select(p => (path: p, slot: SlotForFile(p))).Where(x => x.slot != null).GroupBy(x => x.slot.Key))
        {
            var newest = group.OrderByDescending(x => File.GetLastWriteTimeUtc(x.path)).First();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(newest.path);
            if (model) catalog.models.Add(new AlumnatCatalog.ModelEntry { key = group.Key, file = newest.path, model = model });
        }
        foreach (var path in Files(UiFolder, ".png", ".jpg", ".jpeg"))
        {
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (image) catalog.images.Add(new AlumnatCatalog.ImageEntry { key = Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), file = path, image = image });
        }
        catalog.font = Files(UiFolder, ".ttf", ".otf").Select(AssetDatabase.LoadAssetAtPath<Font>).FirstOrDefault(f => f);
        foreach (var path in Files(CircuitsFolder, ".json"))
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (text) catalog.circuits.Add(new AlumnatCatalog.TextEntry { key = Path.GetFileNameWithoutExtension(path), file = path, text = text });
        }
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Models.Reload();
        return catalog;
    }
}
}
