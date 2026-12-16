// Proves automàtiques del sistema d'assets de l'alumnat (s'executen en compilar amb work/build-web.cmd).
// Fan servir els models de referència (Assets/SantaDrift/Referencies) com si fossin entregues de l'alumnat.
using System;
using System.IO;
using System.Linq;
using SantaDrift.Alumnat;
using UnityEditor;
using UnityEngine;
using G = SantaDrift.Engine;

namespace SantaDrift.UnityDemo.EditorTools {

public static class AlumnatChecks
{
    const string References = "Assets/SantaDrift/Referencies";
    static void Check(bool ok, string label) { if (!ok) throw new Exception("Alumnat validation failed: " + label); Debug.Log("PASS: " + label); }

    // Fitxers de prova que s'han d'esborrar de la carpeta de l'alumnat abans de compilar (un per línia).
    const string Cleanup = "work/neteja-alumnat.txt";

    public static void Run()
    {
        Directory.CreateDirectory("work");
        if (File.Exists(Cleanup))
        {
            foreach (var line in File.ReadAllLines(Cleanup))
                if (line.Trim().StartsWith(AlumnatImport.Root + "/") && !line.Contains("..")) AssetDatabase.DeleteAsset(line.Trim());
            File.Delete(Cleanup);
            AssetDatabase.Refresh();
        }
        var catalog = AlumnatImport.Rebuild();
        foreach (var key in Art.ConductorSlots.Concat(new[] { "animal-ren", "animal-husky", "animal-camell" }))
        {
            var entry = catalog.FindModel(key);
            Check(entry?.model != null, $"selectable {key} has a model");
            var skins = entry.model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var boneNames = skins.SelectMany(skin => skin.bones).Where(bone => bone).Select(bone => bone.name).ToHashSet();
            var bones = Slot.Find(key).Rig == Rig.Animal
                ? Slot.AnimalBones.Where(bone => bone != "cua")
                : Slot.ConductorBones.Take(3);
            Check(skins.Length > 0 && bones.All(boneNames.Contains), $"selectable {key} has the game rig");
        }
        Check(catalog && catalog.palette && catalog.palette.isReadable, "student catalog and readable palette");
        GameObject Ref(string key) => AssetDatabase.LoadAssetAtPath<GameObject>($"{References}/{key}.glb");
        var ren = Ref("animal-ren");
        Check(ren, "reference GLB imported with glTFast");
        var test = ScriptableObject.CreateInstance<AlumnatCatalog>();
        test.palette = catalog.palette;
        foreach (var key in new[] { "animal-ren", "conductor-pare-noel", "conductor-08", "trineu-classic", "regal", "anella-vent", "avet" })
            test.models.Add(new AlumnatCatalog.ModelEntry { key = key, model = Ref(key), file = key });
        Check(test.models.All(m => m.model), "reference models load as prefabs");
        test.extraAnimals.Add(new AlumnatCatalog.ModelEntry { key = "extra-animal", model = ren, displayName = "Animal de prova" });
        Models.UseCatalog(test);
        var world = new G.Node3D { Name = "Alumnat checks" }; world.Enter();
        try
        {
            // Orientació: el ren de referència ha de quedar igual que el ren fet per codi (cap a -Z, esquerra a +X).
            var node = Models.Spawn("animal-ren", world, G.Vector3.Zero);
            Check(node != null, "student model spawns");
            var bones = node.Go.GetComponentsInChildren<Transform>(true);
            var cap = bones.FirstOrDefault(t => t.name == "cap"); var left = bones.FirstOrDefault(t => t.name == "pota_davant.L"); var right = bones.FirstOrDefault(t => t.name == "pota_davant.R");
            Check(cap && left && right, "reference rig bones keep their names");
            Check(cap.position.z < -.15f, $"student animal faces forward (-Z), head z={cap.position.z:0.00}");
            Check(left.position.x > 0 && right.position.x < 0, $"no mirror: left leg at +X ({left.position.x:0.00}), right leg at -X ({right.position.x:0.00})");
            var renderer = node.Go.GetComponentInChildren<Renderer>();
            Check(renderer && renderer.sharedMaterial && renderer.sharedMaterial.name.StartsWith("Paleta"), "palette material applied to student model");
            // El rig es mou.
            var team = new SantaDrift.DraftTeam { Kind = 0, HarnessColor = SantaDrift.Art.Red }; world.AddChild(team);
            var leg = team.Go.GetComponentsInChildren<Transform>(true).First(t => t.name == "pota_davant.L");
            var rest = leg.localRotation;
            team.Animate(.25f, 20, false, false);
            Check(Quaternion.Angle(rest, leg.localRotation) > 2, "student reindeer legs are animated by the game");
            var appearance = new GarageConfig();
            appearance.Cycle(GarageConfig.AnimalField, -1);
            int animal = appearance.Values[GarageConfig.AnimalField];
            Check(animal == 3 && GarageConfig.OptionName(GarageConfig.AnimalField, animal) == "Animal de prova",
                "an imported animal is added to the garage selector");
            team.SetStyle(animal, Art.Red);
            var animals = team.Go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "extra-animal").ToArray();
            Check(animals.Length == 2 && animals.All(t => t.GetComponentInChildren<Renderer>().sharedMaterial ==
                  ren.GetComponentInChildren<Renderer>().sharedMaterial), "both custom animals use their original materials");
            appearance.Cycle(GarageConfig.AnimalField, 1);
            Check(appearance.Values[GarageConfig.AnimalField] == 0, "animal selector wraps to the original reindeer");
            // Conductor amb rig dins del trineu de l'alumnat.
            var sleigh = SantaDrift.Art.Sleigh(world, SantaDrift.Art.Red, 0, 0, 0);
            var rig = Rigs.Get(sleigh);
            Check(rig != null && rig.Has("cap") && rig.Has("bras.R"), "student driver rig attached to the sleigh");
            var eighth = Art.Sleigh(world, Art.Red, GarageConfig.ClassCharacter);
            Check(eighth.Go.GetComponentsInChildren<Transform>(true).Any(t => t.name == "conductor-08") &&
                  Rigs.Get(eighth)?.Has("cap") == true, "eighth student driver loads with its rig");
            var studentSleigh = sleigh.Go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "trineu-classic");
            Check(studentSleigh, "student sleigh replaces the coded one");
            Check(studentSleigh.GetComponentInChildren<Renderer>().sharedMaterial.mainTexture == catalog.palette, "student sleigh keeps its palette colours");
            Check(GarageConfig.OptionName(0, 0) == "Pare Noel", "driver without a name file keeps the original label");
            test.models.Single(m => m.key == "conductor-pare-noel").displayName = CheckCharacterNameFile();
            Check(GarageConfig.OptionName(0, 0) == "Llum d'Hivern", "student character name is displayed in the garage");
            var racer = new Sleigh { IsPlayer = true };
            world.AddChild(racer);
            new GarageConfig().Apply(racer);
            Check(racer.DriverName == "Tu · Llum d'Hivern", "student character name reaches the local race");
            // Paleta repintada amb el color del trineu.
            var tinted = Palette.Tint(catalog.palette, SantaDrift.Art.Red, SantaDrift.Art.Gold);
            Check(tinted && tinted.width == catalog.palette.width, "palette tint for sleigh colours");
        }
        finally
        {
            world.QueueFree();
            Models.UseCatalog(null); Models.Reload();
            UnityEngine.Object.DestroyImmediate(test);
        }
        Check(Circuits.Kit.PieceSlots.All(key => Slot.Find(key) == null && catalog.Model(key)),
            "circuit panels have internal models and are absent from the student list");
        Check(catalog.MapPrefab("bosc-dels-rens-calcada") && catalog.MapPrefab("poble-de-nadal-calcada") &&
              catalog.MapPrefab("viaducte-polar-calcada"), "the three original circuits load their road prefabs");
        // Traçats desats amb el constructor de circuits.
        SantaDrift.Circuits.CircuitPlan.Use(null);
        int custom = SantaDrift.Circuits.CircuitPlan.Loaded.Count;
        Check(custom >= 1, $"saved circuits loaded ({custom})");
        Check(SantaDrift.SnowTrack.CircuitCount == 3 + custom, "custom circuits listed after the three original ones");
        // Comprovador: el ren de referència ha de passar sense errors.
        var lines = AlumnatValidator.Run(out var report);
        File.WriteAllText("work/alumnat-validation.txt", report);
    }

    static string CheckCharacterNameFile()
    {
        string path = Path.Combine("work", Guid.NewGuid().ToString("N") + ".glb");
        string namePath = Path.ChangeExtension(path, ".txt");
        try
        {
            Check(AlumnatImport.ReadCharacterName(path, out string error) == null && error == null, "name file is optional");
            File.WriteAllText(namePath, "Llum d'Hivern\r\n");
            string name = AlumnatImport.ReadCharacterName(path, out error);
            Check(name == "Llum d'Hivern" && error == null, "single-line character name is read from its companion text file");
            File.WriteAllText(namePath, "Llum\nHivern");
            Check(AlumnatImport.ReadCharacterName(path, out error) == null && error != null, "multi-line character name is rejected");
            File.WriteAllText(namePath, new string('A', 33));
            Check(AlumnatImport.ReadCharacterName(path, out error) == null && error != null, "overlong character name is rejected");
            return name;
        }
        finally { File.Delete(namePath); }
    }
}
}
