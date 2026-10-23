using Godot;
namespace SantaDrift;

public readonly record struct DriveInput(float Steer,bool Throttle,bool Brake,bool Drift)
{
    public static DriveInput Stopped=>new(0,false,true,false);
    public static DriveInput Keyboard()=>new(
        (Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left)?1:0)-(Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right)?1:0),
        Input.IsPhysicalKeyPressed(Key.W)||Input.IsPhysicalKeyPressed(Key.Up),Input.IsPhysicalKeyPressed(Key.S)||Input.IsPhysicalKeyPressed(Key.Down),Input.IsPhysicalKeyPressed(Key.Space));
}
