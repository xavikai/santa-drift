// Migrated from Scripts/GarageConfig.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

// Cosmetic choices share the same handling and collision envelope.
public sealed class GarageConfig
{
    public static readonly string[][] Options = {
        new[]{"Pare Noel", "Mare Noel", "Elf del bosc", "Ninot de neu", "Caganer", "Tió", "Rei Melcior", "Personatge 8"},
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
    // Keep the six saved/network fields, including the old appearance fields.
    public const int CharacterField = 0, SleighField = 2, AnimalField = 5;
    public static readonly int[] SelectorFields = { CharacterField, SleighField, AnimalField };

    public static string OptionName(int row, int option)
    {
        if (row != 0) return Options[row][option];
        var catalog = Alumnat.Models.Catalog;
        var displayName = catalog ? catalog.ModelName(Art.ConductorSlots[option]) : null;
        return string.IsNullOrEmpty(displayName) ? Options[row][option] : displayName;
    }

    public void Cycle(int row,int direction)
    {
        Values[row]=Mathf.PosMod(Values[row]+direction,Options[row].Length);
    }
    public void Apply(Sleigh sled)
    {
        sled.CharacterIndex=Values[0];sled.Paint=Paints[Values[1]];sled.StyleIndex=Values[2];
        sled.TrimIndex=Values[3];sled.AnimalKind=Values[5];
        if(sled.IsPlayer)sled.DriverName=$"Tu · {OptionName(0, Values[0])}";
        sled.RebuildAppearance();
    }
    public Error Save(string path="") {for(int i=0;i<Values.Length;i++)UnityEngine.PlayerPrefs.SetInt("SantaDrift.style."+i,Values[i]);UnityEngine.PlayerPrefs.Save();return Error.Ok;}
    public void Load(string path="")
    {
        for(int i=0;i<Values.Length;i++)Values[i]=Mathf.Clamp(UnityEngine.PlayerPrefs.GetInt("SantaDrift.style."+i,0),0,Options[i].Length-1);
        Values[4] = 0;
    }
}
}
