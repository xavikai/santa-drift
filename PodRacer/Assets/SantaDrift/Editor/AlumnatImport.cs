// Importació dels assets de l'alumnat (carpeta Assets/ALUMNAT).
// Cada cop que s'hi afegeix, es canvia o s'esborra un fitxer, Unity torna a fer el catàleg que llegeix el joc.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SantaDrift.Alumnat;
using SantaDrift.Circuits;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SantaDrift.UnityDemo.EditorTools {

public sealed class AlumnatImport : AssetPostprocessor
{
    public const string Root = "Assets/ALUMNAT";
    public const string UiFolder = Root + "/UI";
    const string ModelsFolder = Root + "/MODELS", AnimalsFolder = Root + "/ANIMALS";
    const string CharactersFolder = Root + "/PERSONATGES", ObjectsFolder = Root + "/OBJECTES";
    static readonly string[] ModelFolders = { AnimalsFolder, ModelsFolder, ObjectsFolder, CharactersFolder };
    const string CircuitAssetsFolder = "Assets/SantaDrift/Circuits";
    public const string CircuitsFolder = CircuitAssetsFolder + "/Tracats";
    const string CircuitModelsFolder = CircuitAssetsFolder + "/Peces", MapFolder = CircuitAssetsFolder + "/Mapa";
    public const string CatalogPath = "Assets/SantaDrift/Resources/AlumnatCatalog.asset";
    public const string PalettePath = ModelsFolder + "/paleta-santa-drift.png";
    const string OriginalPalettePath = "Assets/SantaDrift/Alumnat/paleta-santa-drift.png";
    public const string SleighsFolder = ModelsFolder + "/Trineus";

    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        if (assetPath == PalettePath || assetPath == OriginalPalettePath)
        {
            // La paleta es llegeix des del codi per repintar COLOR TRINEU i ADORNS.
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.sRGBTexture = true;
        }
        else if (assetPath.StartsWith(UiFolder + "/"))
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

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom, bool didDomainReload)
    {
        if (didDomainReload || imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(UsesCatalog))
        { EditorApplication.delayCall -= RebuildQuiet; EditorApplication.delayCall += RebuildQuiet; }
    }
    static bool UsesCatalog(string path) => path == Root || path == OriginalPalettePath || path == CircuitAssetsFolder ||
        (path.StartsWith(Root + "/", StringComparison.Ordinal) && path != Root + "/INFORME.txt") ||
        path.StartsWith(CircuitAssetsFolder + "/", StringComparison.Ordinal);

    static void RebuildQuiet() => Rebuild();

    // Nom de fitxer -> peça. Admet "avet.glb" o bé "3d-garcia-marta-avet.glb" (curs-cognom-nom-peça).
    public static Slot SlotForFile(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Trim();
        var slots = IsAnimalFile(path) ? Slot.All.Where(slot => slot.Rig == Rig.Animal) : Slot.All;
        return slots.Where(s => name == s.Key || name.EndsWith("-" + s.Key)).OrderByDescending(s => s.Key.Length).FirstOrDefault();
    }

    public static bool IsAnimalFile(string path) => path.StartsWith(AnimalsFolder + "/", StringComparison.Ordinal);

    public static string AnimalDisplayName(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        if (name.StartsWith("animal-", StringComparison.OrdinalIgnoreCase)) name = name.Substring("animal-".Length);
        name = name.Replace('-', ' ').Replace('_', ' ').Trim();
        return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : "Animal";
    }

    public static string ReadCharacterName(string modelPath, out string error)
    {
        error = null;
        string namePath = Path.ChangeExtension(modelPath, ".txt");
        if (!File.Exists(namePath)) return null;
        try
        {
            if (new FileInfo(namePath).Length <= 1024)
            {
                string title = File.ReadAllText(namePath).Trim();
                if (title.Length is > 0 and <= 32 &&
                    !title.Any(c => char.IsControl(c) || c is '<' or '>' or '\u2028' or '\u2029' ||
                                    char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
                    return title;
            }
            error = "Escriu el nom del personatge en una sola línia de text, amb un màxim de 32 caràcters i sense etiquetes.";
        }
        catch (IOException) { error = "No s'ha pogut llegir el fitxer del nom."; }
        catch (UnauthorizedAccessException) { error = "No s'ha pogut llegir el fitxer del nom."; }
        return null;
    }
    public static IEnumerable<string> Files(string folder, params string[] extensions)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return Enumerable.Empty<string>();
        return AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .Where(p => extensions.Contains(Path.GetExtension(p).ToLowerInvariant())).OrderBy(p => p, StringComparer.Ordinal);
    }

    public static IEnumerable<string> ModelFiles(params string[] extensions) =>
        ModelFolders.SelectMany(folder => Files(folder, extensions));

    [MenuItem("Santa Drift/Alumnat/Actualitza el catàleg")]
    public static AlumnatCatalog Rebuild()
    {
        foreach (var folder in ModelFolders.Append(UiFolder))
            if (!AssetDatabase.IsValidFolder(folder)) { Directory.CreateDirectory(folder); AssetDatabase.Refresh(); }
        var catalog = AssetDatabase.LoadAssetAtPath<AlumnatCatalog>(CatalogPath);
        if (!catalog)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            catalog = ScriptableObject.CreateInstance<AlumnatCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        catalog.palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
        if (!catalog.palette) catalog.palette = AssetDatabase.LoadAssetAtPath<Texture2D>(OriginalPalettePath);
        catalog.models.Clear();
        catalog.extraAnimals.Clear();
        catalog.mapPrefabs.Clear();
        catalog.images.Clear();
        catalog.circuits.Clear();
        catalog.uiStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/SantaDrift.uss");
        catalog.titleFont = Files(UiFolder, ".ttf", ".otf")
            .Where(p => Path.GetFileNameWithoutExtension(p) != "font-text")
            .OrderByDescending(p => Path.GetFileNameWithoutExtension(p) == "font-titols")
            .Select(AssetDatabase.LoadAssetAtPath<Font>).FirstOrDefault(f => f);
        catalog.bodyFont = Files(UiFolder, ".ttf", ".otf")
            .Where(p => Path.GetFileNameWithoutExtension(p) == "font-text")
            .Select(AssetDatabase.LoadAssetAtPath<Font>).FirstOrDefault(f => f);

        foreach (var path in Files(MapFolder, ".prefab"))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab) catalog.mapPrefabs.Add(new AlumnatCatalog.ModelEntry {
                key = Path.GetFileNameWithoutExtension(path), file = path, model = prefab
            });
        }
        // Un lliurament amb prefix té prioritat sobre el model de partida.
        // Si n'hi ha més d'un, es fa servir el més recent que Unity pot carregar.
        var modelFiles = ModelFiles(".glb", ".gltf").Select(path => (path, slot: SlotForFile(path))).ToArray();
        foreach (var group in modelFiles.Where(x => x.slot != null).GroupBy(x => x.slot.Key))
        {
            var newest = group
                .OrderBy(x => Path.GetFileNameWithoutExtension(x.path).Equals(group.Key, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(x => File.GetLastWriteTimeUtc(x.path))
                .Select(x => (x.path, x.slot, model: AssetDatabase.LoadAssetAtPath<GameObject>(x.path)))
                .FirstOrDefault(x => x.model);
            if (!newest.model) continue;
            catalog.models.Add(new AlumnatCatalog.ModelEntry {
                key = group.Key, file = newest.path, model = newest.model,
                displayName = newest.slot.Rig == Rig.Conductor ? ReadCharacterName(newest.path, out _) : null,
                // Les cel·les reservades dels trineus de partida donen un color propi a cada corredor.
                useRaceColors = newest.slot.Group == "Trineus" && newest.path == $"{SleighsFolder}/{group.Key}.glb"
            });
        }
        foreach (var (path, _) in modelFiles.Where(x => x.slot == null && IsAnimalFile(x.path)))
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!model || !model.GetComponentInChildren<Renderer>(true)) continue;
            catalog.extraAnimals.Add(new AlumnatCatalog.ModelEntry {
                key = AssetDatabase.AssetPathToGUID(path), file = path, model = model, displayName = AnimalDisplayName(path)
            });
        }
        // Els panells del circuit es carreguen exclusivament des dels recursos interns.
        foreach (var key in Kit.PieceSlots.OrderBy(key => key, StringComparer.Ordinal))
        {
            string path = $"{CircuitModelsFolder}/{key}.glb";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model) catalog.models.Add(new AlumnatCatalog.ModelEntry { key = key, file = path, model = model });
        }
        foreach (var path in Files(UiFolder, ".png", ".jpg", ".jpeg"))
        {
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (image) catalog.images.Add(new AlumnatCatalog.ImageEntry { key = Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), file = path, image = image });
        }
        catalog.uiLayout = AssetDatabase.LoadAssetAtPath<TextAsset>($"{UiFolder}/{UiLayout.FileName}");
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
