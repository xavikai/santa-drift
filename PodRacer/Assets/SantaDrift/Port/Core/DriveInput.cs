// Migrated from Scripts/DriveInput.cs; Unity bridge in Port/.
using Godot;
namespace SantaDrift {

public readonly struct DriveInput { public readonly float Steer; public readonly bool Throttle,Brake,Drift; public DriveInput(float steer,bool throttle,bool brake,bool drift){Steer=steer;Throttle=throttle;Brake=brake;Drift=drift;}
    public static DriveInput Stopped=>new(0,false,true,false);
    // Unity's chase camera projects the migrated world with the opposite horizontal handedness.
    public static DriveInput FromButtons(bool left,bool right,bool throttle,bool brake,bool drift)=>new((right?1:0)-(left?1:0),throttle,brake,drift);
    // Tilt steering only applies while no steering key is held.
    public static DriveInput Keyboard(){var b=Buttons();return b.Steer==0&&Input.VirtualSteer!=0?new(Mathf.Clamp(Input.VirtualSteer,-1,1),b.Throttle,b.Brake,b.Drift):b;}
    private static DriveInput Buttons()=>FromButtons(
        Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left),Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right),
        Input.IsPhysicalKeyPressed(Key.W)||Input.IsPhysicalKeyPressed(Key.Up),Input.IsPhysicalKeyPressed(Key.S)||Input.IsPhysicalKeyPressed(Key.Down),Input.IsPhysicalKeyPressed(Key.Space));
}

}
