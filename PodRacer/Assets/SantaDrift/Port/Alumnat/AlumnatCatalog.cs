// Catàleg dels assets de l'alumnat (carpeta Assets/ALUMNAT). El genera Unity automàticament
// cada cop que s'hi afegeix o es canvia un fitxer: no cal editar-lo a mà.
using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using U = UnityEngine;
namespace SantaDrift.Alumnat {

public sealed class AlumnatCatalog : U.ScriptableObject
{
    [Serializable]
    public sealed class ModelEntry
    {
        public string key, file, displayName;
        public U.GameObject model;
        public bool useRaceColors;
    }
    [Serializable] public sealed class ImageEntry { public string key; public string file; public U.Texture2D image; }
    [Serializable] public sealed class TextEntry { public string key; public string file; public U.TextAsset text; }

    public U.Texture2D palette;
    public List<ModelEntry> models = new();
    public List<ModelEntry> extraAnimals = new();
    public List<ModelEntry> mapPrefabs = new();
    public List<ImageEntry> images = new();
    public List<TextEntry> circuits = new();
    public StyleSheet uiStyle;
    public U.Font titleFont, bodyFont;
    public U.TextAsset uiLayout;

    public U.GameObject MapPrefab(string key)
    {
        foreach (var entry in mapPrefabs)
            if (entry.key == key && entry.model) return entry.model;
        return null;
    }

    public ModelEntry FindModel(string key)
    {
        foreach (var entry in models)
            if (entry.key == key && entry.model) return entry;
        return null;
    }

    public U.GameObject Model(string key) => FindModel(key)?.model;
    public string ModelName(string key) => FindModel(key)?.displayName;
    public U.Texture2D Image(string key) { foreach (var i in images) if (i.key == key && i.image) return i.image; return null; }
}
}
