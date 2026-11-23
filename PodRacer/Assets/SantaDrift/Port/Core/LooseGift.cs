// Migrated from Scripts/LooseGift.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

public partial class LooseGift : Node3D
{
    // GroundPosition és el punt on sura el regal (ja inclou l'alçada sobre la pista).
    public Vector3 GroundPosition, SpawnOrigin;
    public const float LowHover = 1.6f, HighHover = 3.9f, DroppedHover = 1.4f;
    public static Vector3 Hover(Vector3 surface, float height) => surface + Vector3.Up * height;
    public bool Dropped;
    public int Amount = 1;
    public int NetworkId;
    public float TrackAngle;
    public float Age;
    private Node3D _visual;
    private bool _collected;
    public bool Available => !_collected && (!Dropped || Age >= .7f);
    public override void _Ready()
    {
        TrackAngle = SnowTrack.Nearest(GroundPosition);
        // El regal de l'alumnat té la base a terra (origen): es baixa la meitat de l'alçada perquè quedi centrat.
        _visual = Alumnat.Models.Spawn("regal", this, Vector3.Down * (Dropped ? .3f : .42f), Dropped ? .7f : 1)
               ?? Art.Present(this, Vector3.Zero, Dropped ? Art.Gold : Art.Ice, Dropped ? .6f : .85f);
        Position = SpawnOrigin;
        if (Amount > 1) AddChild(new Label3D { Text = $"+{Amount}", Position = new(0, .9f, 0), FontSize = 40, PixelSize = .008f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold });
    }
    public bool TryCollect(Sleigh sled, Race race)
    {
        if (!Available || sled.FinishTime >= 0 || !sled.Reaches(GroundPosition, 1.9f)) return false;
        _collected = true; sled.GiveGifts(Amount);
        race.NotifyDriver(sled,$"+{Amount} REGAL{(Amount == 1 ? "" : "S")}  ·  CÀRREGA {sled.Cargo}", .8f);
        return true;
    }
    public bool Tick(float dt, Race race,bool collect=true)
    {
        Age += dt;
        float flight = Dropped ? Mathf.Clamp(Age / .7f, 0, 1) : 1;
        Position = SpawnOrigin.Lerp(GroundPosition, flight) + Vector3.Up * (Dropped && flight < 1 ? Mathf.Sin(flight * Mathf.Pi) * 2 : Mathf.Sin(Age * 3 + TrackAngle) * .18f);
        _visual.RotateY(dt * 1.7f);
        if(collect)foreach (var sled in race.Racers) if (TryCollect(sled, race)) return false;
        return !Dropped || Age < 28;
    }
}

}
