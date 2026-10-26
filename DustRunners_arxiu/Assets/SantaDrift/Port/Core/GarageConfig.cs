// Migrated from Scripts/GarageConfig.cs; Unity bridge in Port/.
using Godot;

namespace SantaDrift {

// Cosmetic choices share the same handling and collision envelope.
public sealed class GarageConfig
{
    public static readonly string[][] Options = {
        new[]{"Rex Corva", "Nia Sol", "Bram Tokk", "Unitat K-7", "Zix Ollo", "Mara Vent", "Gorran"},
        new[]{"Vermell coet", "Verd cactus", "Blau nit", "Lila nebulosa", "Daurat duna", "Rosa plasma"},
        new[]{"Interceptor", "Ariet", "Agulla"},
        new[]{"Daurat", "Crom", "Coure"},
        new[]{"Sense accessoris", "Aleró", "Franges", "Llums de neó"},
        new[]{"Turbines bessones", "Reactors de plasma"}
    };
    public static readonly Color[] Paints={Art.Red,new("269e73"),new("53aee6"),new("aa75e0"),new("eab44f"),new("f08fba")};
    public static readonly Color[] Trims={Art.Gold,new("d2e8f4"),new("c8743a")};
    public readonly int[] Values=new int[6];
    public void Cycle(int row,int direction) => Values[row]=Mathf.PosMod(Values[row]+direction,Options[row].Length);
    public void Apply(Sleigh sled)
    {
        sled.CharacterIndex=Values[0];sled.Paint=Paints[Values[1]];sled.StyleIndex=Values[2];
        sled.TrimIndex=Values[3];sled.DecorationIndex=Values[4];sled.UsesDogs=Values[5]==1;
        if(sled.IsPlayer)sled.DriverName=$"Tu · {Options[0][Values[0]]}";
        sled.RebuildAppearance();
    }
    public Error Save(string path="") {for(int i=0;i<Values.Length;i++)UnityEngine.PlayerPrefs.SetInt("DustRunners.style."+i,Values[i]);UnityEngine.PlayerPrefs.Save();return Error.Ok;}
    public void Load(string path="") {for(int i=0;i<Values.Length;i++)Values[i]=Mathf.Clamp(UnityEngine.PlayerPrefs.GetInt("DustRunners.style."+i,0),0,Options[i].Length-1);}
}
}
