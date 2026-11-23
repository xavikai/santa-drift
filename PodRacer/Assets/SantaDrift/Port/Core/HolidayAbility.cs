// Migrated from Scripts/HolidayAbility.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

public enum HolidayAbility { None, Snowball, Shield, Cookies, Coal, ReisGift }

public partial class MysteryBox : Node3D
{
    public float Angle, Lane;
    public float Cooldown { get; private set; }
    public bool Available => Cooldown <= 0;
    public void SetNetworkCooldown(float value)=>Cooldown=value;
    private Node3D _visual;
    public override void _Ready()
    {
        Position = SnowTrack.Surface(Angle, Lane);
        _visual = Alumnat.Models.Spawn("caixa-sorpresa", this, Vector3.Up * .45f);
        if (_visual != null) return;
        _visual = Art.Present(this, Vector3.Up * 1.1f, new("ac65ed"), 1.25f);
        _visual.AddChild(new Label3D { Text="?", Position=new(0,1.1f,0), FontSize=90, PixelSize=.012f,
            Billboard=BaseMaterial3D.BillboardModeEnum.Enabled, Modulate=Colors.White, OutlineSize=12 });
        Art.Ball(_visual, new(0,-.8f,0), .14f, Art.Ice);
    }
    public void Reset() { Cooldown=0; _visual.Visible=true; }
    public bool TryCollect(Sleigh sled, Race race)
    {
        if(!Available || sled.FinishTime>=0 || sled.Ability!=HolidayAbility.None || !sled.Reaches(Position+Vector3.Up*1.2f,2.3f)) return false;
        if(!sled.StoreAbility(race.RollAbility(sled))) return false;
        Cooldown=8; _visual.Visible=false;
        race.NotifyDriver(sled,$"{Sleigh.AbilityName(sled.Ability)} · F PER ACTIVAR",1.5f);
        if(sled.IsPlayer)race.Sound.Cue("pickup");
        return true;
    }
    public void Tick(float dt, Race race,bool collect=true)
    {
        Cooldown=Mathf.Max(0,Cooldown-dt); _visual.Visible=Available;
        if(!Available)return;
        _visual.Position=Vector3.Up*(_visual.Name.StartsWith("Alumnat")?.45f:1.1f)+Vector3.Up*Mathf.Sin(race.Elapsed*3+Angle)*.2f;
        _visual.Rotation= new(0,race.Elapsed*.8f,Mathf.Sin(race.Elapsed*2)*.12f);
        if(collect)foreach(var sled in race.Racers) if(TryCollect(sled,race)) break;
    }
}

}
