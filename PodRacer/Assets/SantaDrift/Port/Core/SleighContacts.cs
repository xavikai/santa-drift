// Migrated from Scripts/SleighContacts.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System;

namespace SantaDrift {

// Arcade body contacts share the route-based controller, including the AI.
// Capsules cover the sleigh, traces and pulling animals; jumps respect height.
public static class SleighContacts
{
    public const float Radius = .9f;
    public const float HeightTolerance = 1.35f;

    public static bool Contact(Sleigh a, Sleigh b, out Vector3 normal, out float penetration)
    {
        var (a0,a1) = a.CollisionSegment; var (b0,b1) = b.CollisionSegment;
        Vector2 Flat(Vector3 p) => new(p.X, p.Z);
        var p = Flat(a0); var q = Flat(b0); var d = Flat(a1-a0); var e = Flat(b1-b0); var r = p-q;
        float aa = d.Dot(d), ee = e.Dot(e), de = d.Dot(e), dr = d.Dot(r), er = e.Dot(r);
        float denominator = aa * ee - de * de;
        float s = denominator > .00001f ? Mathf.Clamp((de*er-dr*ee)/denominator,0,1) : 0;
        float t = (de*s+er)/Mathf.Max(ee,.00001f);
        if(t<0) {t=0;s=Mathf.Clamp(-dr/Mathf.Max(aa,.00001f),0,1);}
        else if(t>1) {t=1;s=Mathf.Clamp((de-dr)/Mathf.Max(aa,.00001f),0,1);}
        float ay = Mathf.Lerp(a0.Y,a1.Y,s), by = Mathf.Lerp(b0.Y,b1.Y,t);
        var gap = (q+e*t)-(p+d*s);
        float distance = gap.Length();
        penetration = Radius*2-distance; normal = Vector3.Zero;
        if (penetration <= 0 || Mathf.Abs(ay-by) > HeightTolerance) return false;
        if(distance > .0001f) normal = new(gap.X/distance,0,gap.Y/distance);
        else
        {
            var centers = b.Position-a.Position; centers.Y=0;
            normal = centers.LengthSquared()>.0001f ? centers.Normalized() : SnowTrack.Side(a.TrackAngle);
        }
        return true;
    }

    public static int Resolve(System.Collections.Generic.IReadOnlyList<Sleigh> racers)
    {
        int contacts=0;
        // Iterate so correcting one pair cannot leave another pair interpenetrating.
        for(int pass=0;pass<10;pass++)
        {
            bool any=false;
            for(int i=0;i<racers.Count;i++) for(int j=i+1;j<racers.Count;j++)
            {
                var a=racers[i]; var b=racers[j];
                if(a.FinishTime>=0 || b.FinishTime>=0 || !Contact(a,b,out var normal,out float depth))continue;
                any=true; if(pass==0)contacts++;
                float closing=(a.PlanarVelocity-b.PlanarVelocity).Dot(normal);
                if(closing>0)
                {
                    float impulse=Mathf.Min(18,closing*.9f+2);
                    a.ApplyBodyImpulse(-normal*impulse); b.ApplyBodyImpulse(normal*impulse);
                }
                var correction=normal*(depth+.008f)*.5f;
                a.MoveForBodyContact(-correction); b.MoveForBodyContact(correction);
            }
            if(!any)break;
        }
        return contacts;
    }
}

}
