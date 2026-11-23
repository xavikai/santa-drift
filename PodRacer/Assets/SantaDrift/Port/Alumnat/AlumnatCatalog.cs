// Catàleg dels assets de l'alumnat (carpeta Assets/ALUMNAT). El genera Unity automàticament
// cada cop que s'hi afegeix o es canvia un fitxer: no cal editar-lo a mà.
using System;
using System.Collections.Generic;
using U = UnityEngine;
namespace SantaDrift.Alumnat {

public sealed class AlumnatCatalog : U.ScriptableObject
{
    [Serializable] public sealed class ModelEntry { public string key; public string file; public U.GameObject model; public string displayName; }
    [Serializable] public sealed class ImageEntry { public string key; public string file; public U.Texture2D image; }
    [Serializable] public sealed class TextEntry { public string key; public string file; public U.TextAsset text; }

    public U.Texture2D palette;
    public List<ModelEntry> models = new();
    public List<ImageEntry> images = new();
    public List<TextEntry> circuits = new();
    public U.Font font;
    public U.TextAsset uiLayout;

    public U.GameObject Model(string key) { foreach (var m in models) if (m.key == key && m.model) return m.model; return null; }
    public string ModelName(string key)
    {
        foreach (var entry in models)
            if (entry.key == key && entry.model) return entry.displayName;
        return null;
    }
    public U.Texture2D Image(string key) { foreach (var i in images) if (i.key == key && i.image) return i.image; return null; }
}
}
