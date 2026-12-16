// Migrated from Scripts/GarageConfig.cs; Unity bridge in Port/.
using System;
using System.Collections.Generic;
using SantaDrift.Alumnat;
using SantaDrift.Engine;
using PlayerPrefs = UnityEngine.PlayerPrefs;

namespace SantaDrift {

// Cosmetic choices share the same handling and collision envelope.
public sealed class GarageConfig
{
    public static readonly string[][] Options = {
        new[]{"Pare Noel", "Mare Noel", "Elf del bosc", "Ninot de neu", "Caganer", "Tió", "Rei Melcior", "Personatge 8", "Spider-Man elf", "Hatsune Miku"},
        new[]{"Vermell Nadal", "Verd avet", "Blau polar", "Lila màgic", "Daurat", "Rosa gebrat"},
        new[]{"Clàssic", "Esportiu", "Bastó de caramel"},
        new[]{"Or", "Plata", "Vermell cirera"},
        new[]{"Sense adorns", "Campanetes", "Estrelles", "Bastons de caramel"},
        new[]{"Parella de rens", "Parella de huskies", "Parella de camells"}
    };
    public static readonly Color[] Paints={Art.Red,new("269e73"),new("53aee6"),new("aa75e0"),new("eab44f"),new("f08fba")};
    public static readonly Color[] Trims={Art.Gold,new("d2e8f4"),new("bb304d")};
    public readonly int[] Values=new int[6];
    public const int KingCharacter=6,ClassCharacter=7,Camels=2;
    internal const int LegacyCharacterCount = 8;
    // Keep the six saved/network fields, including the old appearance fields.
    public const int CharacterField = 0, SleighField = 2, AnimalField = 5;
    public static readonly int[] SelectorFields = { CharacterField, SleighField, AnimalField };
    const string SavedAnimalKey = "SantaDrift.style.animal";

    static IReadOnlyList<AlumnatCatalog.ModelEntry> ExtraAnimals =>
        (IReadOnlyList<AlumnatCatalog.ModelEntry>)Models.Catalog?.extraAnimals ?? Array.Empty<AlumnatCatalog.ModelEntry>();

    internal static AlumnatCatalog.ModelEntry ExtraAnimal(int option)
    {
        int index = option - Options[AnimalField].Length;
        var animals = ExtraAnimals;
        return index >= 0 && index < animals.Count ? animals[index] : null;
    }

    internal int[] OnlineStyle(int characterCount)
    {
        var style = (int[])Values.Clone();
        if (style[CharacterField] >= characterCount) style[CharacterField] = 0;
        // El protocol de sala només comparteix els tres animals originals.
        if (style[AnimalField] >= Options[AnimalField].Length) style[AnimalField] = 0;
        return style;
    }

    public static string OptionName(int row, int option)
    {
        if (row == AnimalField)
        {
            var options = Options[row];
            if (option >= 0 && option < options.Length) return options[option];
            return ExtraAnimal(option)?.displayName ?? options[0];
        }
        if (row != CharacterField) return Options[row][option];
        var catalog = Alumnat.Models.Catalog;
        var displayName = catalog ? catalog.ModelName(Art.ConductorSlots[option]) : null;
        return string.IsNullOrEmpty(displayName) ? Options[row][option] : displayName;
    }

    public void Cycle(int row,int direction)
    {
        int count = Options[row].Length + (row == AnimalField ? ExtraAnimals.Count : 0);
        Values[row] = Mathf.PosMod(Values[row] + direction, count);
    }
    public void Apply(Sleigh sled)
    {
        sled.CharacterIndex=Values[0];sled.Paint=Paints[Values[1]];sled.StyleIndex=Values[2];
        sled.TrimIndex=Values[3];sled.AnimalKind=Values[5];
        if(sled.IsPlayer)sled.DriverName=$"Tu · {OptionName(0, Values[0])}";
        sled.RebuildAppearance();
    }
    public Error Save(string path="")
    {
        var animal = ExtraAnimal(Values[AnimalField]);
        for (int i = 0; i < Values.Length; i++)
            PlayerPrefs.SetInt("SantaDrift.style." + i, i == AnimalField && animal != null ? 0 : Values[i]);
        if (animal == null) PlayerPrefs.DeleteKey(SavedAnimalKey);
        else PlayerPrefs.SetString(SavedAnimalKey, animal.key);
        PlayerPrefs.Save();
        return Error.Ok;
    }

    public void Load(string path="")
    {
        for (int i = 0; i < Values.Length; i++)
            Values[i] = Mathf.Clamp(PlayerPrefs.GetInt("SantaDrift.style." + i, 0), 0, Options[i].Length - 1);
        Values[4] = 0;

        string savedAnimal = PlayerPrefs.GetString(SavedAnimalKey);
        if (savedAnimal.Length == 0) return;
        var animals = ExtraAnimals;
        for (int i = 0; i < animals.Count; i++)
            if (animals[i].key == savedAnimal)
            {
                Values[AnimalField] = Options[AnimalField].Length + i;
                break;
            }
    }
}
}
