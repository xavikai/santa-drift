// Constructor de circuits: encadena peces de mida fixa i desa el traçat a la carpeta interna de circuits.
// Menú: Santa Drift > Constructor de circuits.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SantaDrift.Circuits;
using UnityEditor;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools {

public sealed class CircuitBuilderWindow : EditorWindow
{
    string circuitName = "El meu circuit", author = "";
    readonly List<string> pieces = new() { "sortida" };
    CircuitPlan plan;
    Vector2 listScroll;
    int selected = -1;

    [MenuItem("Santa Drift/Constructor de circuits")]
    public static void Open() { var w = GetWindow<CircuitBuilderWindow>("Constructor de circuits"); w.minSize = new Vector2(900, 560); w.Rebuild(); }

    void Rebuild() => plan = CircuitPlan.Build(new CircuitFile { nom = circuitName, autor = author, peces = pieces.ToArray() });

    void OnGUI()
    {
        if (plan == null) Rebuild();
        EditorGUILayout.BeginHorizontal();
        // ---- Columna esquerra: dades i peces --------------------------------
        EditorGUILayout.BeginVertical(GUILayout.Width(330));
        EditorGUI.BeginChangeCheck();
        circuitName = EditorGUILayout.TextField("Nom del circuit", circuitName);
        author = EditorGUILayout.TextField("Autor/a", author);
        if (EditorGUI.EndChangeCheck()) Rebuild();
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField(selected >= 0 ? $"Afegeix després de la peça {selected + 1}" : "Afegeix una peça al final", EditorStyles.boldLabel);
        var kit = Kit.All;
        for (int i = 0; i < kit.Length; i += 2)
        {
            EditorGUILayout.BeginHorizontal();
            for (int k = i; k < Mathf.Min(i + 2, kit.Length); k++)
                if (GUILayout.Button(kit[k].Name, GUILayout.Height(26))) Insert(kit[k].Key);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Peces del circuit (clica'n una per seleccionar-la)", EditorStyles.boldLabel);
        listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.ExpandHeight(true));
        for (int i = 0; i < pieces.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            var type = Kit.Find(pieces[i]);
            var style = new GUIStyle(EditorStyles.miniButtonLeft) { alignment = TextAnchor.MiddleLeft, fontStyle = i == selected ? FontStyle.Bold : FontStyle.Normal };
            if (GUILayout.Button($"{i + 1}. {(type != null ? type.Name : pieces[i])}", style)) selected = selected == i ? -1 : i;
            GUI.enabled = i > 0;
            if (GUILayout.Button("▲", EditorStyles.miniButtonMid, GUILayout.Width(24))) { (pieces[i - 1], pieces[i]) = (pieces[i], pieces[i - 1]); Rebuild(); }
            GUI.enabled = i < pieces.Count - 1;
            if (GUILayout.Button("▼", EditorStyles.miniButtonMid, GUILayout.Width(24))) { (pieces[i + 1], pieces[i]) = (pieces[i], pieces[i + 1]); Rebuild(); }
            GUI.enabled = true;
            if (GUILayout.Button("✕", EditorStyles.miniButtonRight, GUILayout.Width(24))) { pieces.RemoveAt(i); selected = -1; Rebuild(); GUIUtility.ExitGUI(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Obre…", GUILayout.Height(28))) Load();
        if (GUILayout.Button("Buida", GUILayout.Height(28)) && EditorUtility.DisplayDialog("Buidar el circuit", "Vols treure totes les peces?", "Sí", "No")) { pieces.Clear(); pieces.Add("sortida"); selected = -1; Rebuild(); }
        GUI.enabled = plan.Valid;
        if (GUILayout.Button("Desa el circuit", GUILayout.Height(28))) Save();
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // ---- Columna dreta: vista des de dalt i estat ----------------------
        EditorGUILayout.BeginVertical();
        var rect = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawMap(rect);
        if (plan.Valid) EditorGUILayout.HelpBox($"Circuit tancat i correcte · {plan.Length:0} m per volta. Desa'l i el trobaràs al menú del joc (selector de circuit).", MessageType.Info);
        else EditorGUILayout.HelpBox(string.Join("\n", plan.Problems), MessageType.Warning);
        EditorGUILayout.LabelField($"Llargada {plan.Length:0} m · falta per tancar: {new Vector2(plan.Gap.X, plan.Gap.Z).magnitude:0.0} m, {-plan.HeadingGap:0}° · {pieces.Count} peces", EditorStyles.miniLabel);
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndHorizontal();
    }

    void Insert(string key)
    {
        int at = selected >= 0 ? selected + 1 : pieces.Count;
        pieces.Insert(at, key);
        if (selected >= 0) selected = at;
        Rebuild();
    }

    void DrawMap(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(.09f, .14f, .2f));
        if (plan.Samples.Length < 2) return;
        // Vista com la de dalt de Unity: X a la dreta, Z amunt. Escala fixa: el cercle és el límit del mapa.
        float scale = Mathf.Min(rect.width, rect.height) / (CircuitPlan.MaxRadius * 2.2f);
        Vector2 center = rect.center;
        Vector3 P(SantaDrift.Engine.Vector3 v) => new(center.x + v.X * scale, center.y - v.Z * scale, 0);
        Handles.color = new Color(1, 1, 1, .12f);
        Handles.DrawWireDisc(new Vector3(center.x, center.y, 0), Vector3.forward, CircuitPlan.MaxRadius * scale);
        // Peces de colors alterns i la seleccionada destacada. Es dibuixa des de l'inici (sense tancar) per veure on falla.
        foreach (var piece in plan.Pieces)
        {
            var pts = new List<Vector3>();
            float s = piece.S0, end = piece.S1;
            var gapPerMeter = plan.Gap / Mathf.Max(plan.Length, 1);
            for (; s <= end + .01f; s += 2)
                pts.Add(P(PointAt(s)));
            var color = piece.Index == selected ? new Color(1, .84f, .45f) : piece.Type.Fork ? new Color(.55f, .8f, 1) : piece.Type.Jump ? new Color(1, .45f, .5f) : piece.Type.Rise != 0 ? new Color(.7f, .6f, 1) : piece.Index % 2 == 0 ? new Color(.62f, .82f, .9f) : new Color(.48f, .68f, .78f);
            Handles.color = color;
            Handles.DrawAAPolyLine(Mathf.Max(3, 40 * scale), pts.ToArray());
        }
        var start = plan.Pieces[0];
        Handles.color = new Color(.9f, .3f, .35f);
        Handles.DrawSolidDisc(P(start.Start), Vector3.forward, 6);
        var last = plan.Pieces[plan.Pieces.Count - 1];
        Handles.color = plan.Valid ? Color.clear : new Color(1, .8f, .2f);
        if (!plan.Valid) Handles.DrawSolidDisc(P(PointAt(last.S1)), Vector3.forward, 5);
        GUI.Label(new Rect(rect.x + 8, rect.y + 6, 400, 20), "Vista des de dalt · vermell: sortida · groc: final de l'última peça", EditorStyles.whiteMiniLabel);
    }

    // Punt de l'eix a una distància recorreguda (sense tancar el circuit), per dibuixar.
    SantaDrift.Engine.Vector3 PointAt(float s)
    {
        var piece = plan.Pieces.LastOrDefault(p => p.S0 <= s) ?? plan.Pieces[0];
        float d = Mathf.Clamp(s - piece.S0, 0, piece.Type.Length), turn = -piece.Type.Turn * Mathf.Deg2Rad;
        SantaDrift.Engine.Vector3 p = piece.Start; float h = piece.Heading;
        // Recorre la peça en passos curts (com CircuitPlan.Build).
        int steps = Mathf.Max(1, Mathf.CeilToInt(d / .5f));
        for (int k = 1; k <= steps; k++)
        {
            float u = (k - .5f) / steps * d / piece.Type.Length;
            float a = h + turn * u;
            p += new SantaDrift.Engine.Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)) * (d / steps);
        }
        return p;
    }

    void Save()
    {
        Directory.CreateDirectory(AlumnatImport.CircuitsFolder);
        string slug = new string(circuitName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        string path = EditorUtility.SaveFilePanelInProject("Desa el circuit", string.IsNullOrEmpty(slug) ? "circuit" : slug, "json", $"Desa'l a {AlumnatImport.CircuitsFolder}", AlumnatImport.CircuitsFolder);
        if (string.IsNullOrEmpty(path)) return;
        if (!path.StartsWith(AlumnatImport.CircuitsFolder + "/", System.StringComparison.Ordinal))
        {
            EditorUtility.DisplayDialog("Constructor de circuits", $"Desa el traçat a {AlumnatImport.CircuitsFolder}.", "D'acord");
            return;
        }
        File.WriteAllText(path, JsonUtility.ToJson(new CircuitFile { nom = circuitName, autor = author, peces = pieces.ToArray() }, true));
        AssetDatabase.ImportAsset(path);
        AlumnatImport.Rebuild();
        ShowNotification(new GUIContent("Circuit desat! Prem Play i tria'l al menú."));
    }

    void Load()
    {
        string path = EditorUtility.OpenFilePanel("Obre un circuit", AlumnatImport.CircuitsFolder, "json");
        if (string.IsNullOrEmpty(path)) return;
        var file = CircuitPlan.Parse(File.ReadAllText(path));
        if (file == null) { EditorUtility.DisplayDialog("Constructor de circuits", "No s'ha pogut llegir el fitxer.", "D'acord"); return; }
        circuitName = file.nom; author = file.autor; pieces.Clear(); pieces.AddRange(file.peces ?? new string[0]); selected = -1; Rebuild();
    }
}
}
