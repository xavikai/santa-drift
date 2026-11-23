// Migrated from Scripts/Gift.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

public partial class Gift : Node3D
{
    public Sleigh Sender;
    public int NetworkId;
    public Vector3 Direction;
    public float TravelSpeed;
    public bool IsSnowball;
    private float _life = 3.2f;
    private Node3D _visual;
    public override void _Ready()
    {
        // El regal llançat fa servir el regal de l'alumnat (peça "regal"), més petit i amb el color del trineu que el llança.
        if (IsSnowball) _visual = Alumnat.MapArt.Add(this, "bola-projectil",
            layer => Art.Ball(layer, Vector3.Zero, .48f, Colors.White));
        else _visual = Alumnat.Models.Spawn("regal", this, Vector3.Down * .35f, .8f, Sender.Paint) ?? Art.Present(this, Vector3.Zero, Sender.Paint);
    }
    public void TickReplica(float dt){Position+=Direction*TravelSpeed*dt;_visual.RotateY(dt*5);}

    public bool Tick(float dt, Race race)
    {
        var before = Position;
        Position += Direction * TravelSpeed * dt;
        _visual.RotateY(dt * 5);
        _visual.RotateX(dt * 2);
        _life -= dt;
        foreach (var target in race.Racers)
        {
            if (target == Sender || target.FinishTime >= 0 || target.Invulnerability > 0) continue;
            // Swept segment test avoids skipping a sleigh at high projectile speeds.
            var point = target.Position + Vector3.Up * .8f;
            var segment = Position - before;
            float u = Mathf.Clamp((point - before).Dot(segment) / Mathf.Max(segment.LengthSquared(), .00001f), 0, 1);
            if ((before + segment * u).DistanceTo(point) < 1.4f)
            {
                if(IsSnowball)race.SnowballImpact(target, Sender);else race.GiftImpact(target, Sender);
                return false;
            }
        }
        return _life > 0;
    }
}

}
