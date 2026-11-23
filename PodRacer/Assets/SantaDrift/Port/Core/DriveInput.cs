// Migrated from Scripts/DriveInput.cs; Unity bridge in Port/.
// Teclat: A/D o ←/→ giren, W/S o ↑/↓ pugen i baixen el trineu quan vola.
// Gas: Espai o K · Fre: Q o J · Derrapar/truc: Shift o L.
// Mòbil: s'inclina per girar i la barra d'alçada (Level, 0..1) diu a quina alçada vola el trineu.
using SantaDrift.Engine;
namespace SantaDrift {

public readonly struct DriveInput { public readonly float Steer,Climb,Level; public readonly bool Throttle,Brake,Drift,AutoAltitude;
    public DriveInput(float steer,bool throttle,bool brake,bool drift,float climb=0,bool autoAltitude=true,float level=-1){Steer=steer;Throttle=throttle;Brake=brake;Drift=drift;Climb=climb;AutoAltitude=autoAltitude;Level=level;}
    public static DriveInput Stopped=>new(0,false,true,false);
    // Unity's chase camera projects the migrated world with the opposite horizontal handedness.
    public static DriveInput FromButtons(bool left,bool right,bool throttle,bool brake,bool drift,bool up=false,bool down=false,bool autoAltitude=true,float level=-1)=>
        new((right?1:0)-(left?1:0),throttle,brake,drift,(up?1:0)-(down?1:0),autoAltitude,level);
    // Tilt steering only applies while no steering key is held.
    public static DriveInput Keyboard(){var b=Buttons();return b.Steer==0&&Input.VirtualSteer!=0?new(Mathf.Clamp(Input.VirtualSteer,-1,1),b.Throttle,b.Brake,b.Drift,b.Climb,b.AutoAltitude,b.Level):b;}
    static bool Any(Key a,Key b)=>Input.IsPhysicalKeyPressed(a)||Input.IsPhysicalKeyPressed(b);
    private static DriveInput Buttons()=>FromButtons(
        Any(Key.A,Key.Left),Any(Key.D,Key.Right),
        Any(Key.Space,Key.K),Any(Key.Q,Key.J),Any(Key.Shift,Key.L),
        Any(Key.W,Key.Up),Any(Key.S,Key.Down),false,
        // Les tecles W/S manen sobre la barra mentre es premen.
        Any(Key.W,Key.Up)||Any(Key.S,Key.Down)?-1:Input.VirtualAltitude);
}

}
