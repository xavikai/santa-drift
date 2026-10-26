// Migrated from Scripts/LooseGift.cs; Unity bridge in Port/.
using Godot;

namespace SantaDrift {

public partial class LooseGift : Node3D
{
    public Vector3 GroundPosition, SpawnOrigin;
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
        _visual = Art.Present(this, Vector3.Zero, Dropped ? Art.Gold : Art.Ice, Dropped ? .6f : .85f);
        Position = SpawnOrigin;
        if (Amount > 1) AddChild(new Label3D { Text = $"+{Amount}", Position = new(0, .9f, 0), FontSize = 40, PixelSize = .008f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold });
    }
    public bool TryCollect(Sleigh sled, Race race)
    {
        if (!Available || sled.FinishTime >= 0 || sled.Position.DistanceTo(GroundPosition) > 1.65f) return false;
        _collected = true; sled.GiveGifts(Amount);
        race.NotifyDriver(sled,$"+{Amount} CÈL·LUL{(Amount == 1 ? "A" : "ES")}  ·  CÀRREGA {sled.Cargo}", .8f);
        return true;
    }
    public bool Tick(float dt, Race race,bool collect=true)
    {
        Age += dt;
        float flight = Dropped ? Mathf.Clamp(Age / .7f, 0, 1) : 1;
        Position = SpawnOrigin.Lerp(GroundPosition + Vector3.Up * .72f, flight) + Vector3.Up * (Dropped && flight < 1 ? Mathf.Sin(flight * Mathf.Pi) * 2 : Mathf.Sin(Age * 3 + TrackAngle) * .12f);
        _visual.RotateY(dt * 1.7f);
        if(collect)foreach (var sled in race.Racers) if (TryCollect(sled, race)) return false;
        return !Dropped || Age < 28;
    }
}

}
