using Godot;

namespace SantaDrift;

// Cosmetic choices share the same handling and collision envelope.
public sealed class GarageConfig
{
    public static readonly string[][] Options = {
        new[]{"Pare Noel", "Mare Noel", "Elf del bosc", "Ninot de neu", "Caganer", "Tió", "Rei Melcior"},
        new[]{"Vermell Nadal", "Verd avet", "Blau polar", "Lila màgic", "Daurat", "Rosa gebrat"},
        new[]{"Clàssic", "Esportiu", "Bastó de caramel"},
        new[]{"Or", "Plata", "Vermell cirera"},
        new[]{"Sense adorns", "Campanetes", "Estrelles", "Bastons de caramel"},
        new[]{"Parella de rens", "Parella de huskies"}
    };
    public static readonly Color[] Paints={Art.Red,new("269e73"),new("53aee6"),new("aa75e0"),new("eab44f"),new("f08fba")};
    public static readonly Color[] Trims={Art.Gold,new("d2e8f4"),new("bb304d")};
    public readonly int[] Values=new int[6];
    public void Cycle(int row,int direction) => Values[row]=Mathf.PosMod(Values[row]+direction,Options[row].Length);
    public void Apply(Sleigh sled)
    {
        sled.CharacterIndex=Values[0];sled.Paint=Paints[Values[1]];sled.StyleIndex=Values[2];
        sled.TrimIndex=Values[3];sled.DecorationIndex=Values[4];sled.UsesDogs=Values[5]==1;
        if(sled.IsPlayer)sled.DriverName=$"Tu · {Options[0][Values[0]]}";
        sled.RebuildAppearance();
    }
    public Error Save(string path="user://garage.cfg")
    {
        using var config=new ConfigFile();
        for(int i=0;i<Values.Length;i++)config.SetValue("appearance",$"choice{i}",Values[i]);
        return config.Save(path);
    }
    public void Load(string path="user://garage.cfg")
    {
        using var config=new ConfigFile();
        if(config.Load(path)!=Error.Ok)return;
        for(int i=0;i<Values.Length;i++)
        {
            var value=config.GetValue("appearance",$"choice{i}",0);
            Values[i]=value.VariantType==Variant.Type.Int?Mathf.Clamp(value.AsInt32(),0,Options[i].Length-1):0;
        }
    }
}
