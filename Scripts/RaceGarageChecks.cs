using Godot;
using System.Linq;

namespace SantaDrift;

public partial class Race
{
    private bool _garageTest,_garagePreview;
    private void RunGarageChecks()
    {
        if(_garagePreview)
        {
            if(_testTime<.15f)return;
            if(_testStep==0){SetGarageExample(0);_testStep=1;}
            if(_testStep>=1&&_testStep<=GarageConfig.Options[0].Length&&_testTime>.8f*_testStep)
            {
                int character=_testStep-1;
                string file=_capturePath.Replace(".png",$"-{character}.png");
                GetViewport().GetTexture().GetImage().SavePng(file);
                GD.Print($"GARAGE VISUAL {character}: {file}");
                _testStep++;
                if(_testStep==GarageConfig.Options[0].Length+1){GetTree().Quit();return;}
                SetGarageExample(_testStep-1);
            }
            return;
        }
        if(_testStep==0)
        {
            Check(GarageOpen&&!Started&&Elapsed==0,"race opens in garage without running the clock");
            var before=Player.Position;
            for(int row=0;row<6;row++)
            {
                Garage.Change(row,1);
                Check(Appearance.Values[row]==1,$"garage control changes choice {row}");
            }
            Check(Player.CharacterIndex==1&&Player.StyleIndex==1&&Player.TrimIndex==1&&Player.DecorationIndex==1&&Player.UsesDogs,"all cosmetic options apply to race sleigh");
            Check(Garage.Preview.CharacterIndex==Player.CharacterIndex&&Garage.Preview.Paint==Player.Paint&&Garage.Preview.Team.Dogs==Player.Team.Dogs,"live 3D preview matches actual player");
            Check(Player.Cargo==20&&Player.Position==before&&Player.NextGate==1,"customization preserves cargo, position and checkpoints");
            for(int character=0;character<GarageConfig.Options[0].Length;character++)
            {
                Appearance.Values[0]=character;Appearance.Apply(Player);
                Check(Player.Model.GetNodeOrNull<Node3D>("Character")!=null,$"character {character} has an actual 3D model");
            }
            Garage.Change(0,1);Check(Appearance.Values[0]==0,"character selection wraps forward");
            Garage.Change(0,-1);Check(Appearance.Values[0]==GarageConfig.Options[0].Length-1,"character selection wraps backward");
            using(var key=new InputEventKey {PhysicalKeycode=Key.Down,Pressed=true})_UnhandledInput(key);
            Check(Garage.SelectedRow==1,"keyboard moves between customization rows");
            using(var key=new InputEventKey {PhysicalKeycode=Key.Right,Pressed=true})_UnhandledInput(key);
            Check(Appearance.Values[1]==2,"keyboard changes selected option");
            const string path="res://.local/garage-test.cfg";
            Check(Appearance.Save(path)==Error.Ok,"appearance saves locally");
            var loaded=new GarageConfig();loaded.Load(path);
            Check(loaded.Values.SequenceEqual(Appearance.Values),"saved appearance loads with all six choices");
            using(var invalid=new ConfigFile())
            {
                invalid.SetValue("appearance","choice0",999);invalid.SetValue("appearance","choice1",-4);invalid.SetValue("appearance","choice2","invalid");invalid.Save(path);
            }
            loaded.Load(path);Check(loaded.Values[0]==GarageConfig.Options[0].Length-1&&loaded.Values[1]==0&&loaded.Values[2]==0,"invalid saved values fall back to valid options");
            loaded.Load("res://.local/missing-garage-test.cfg");
            int[] selected=Appearance.Values.ToArray();
            BeginConfiguredRace();
            Check(Started&&!GarageOpen&&Countdown>3,"confirm leaves garage and starts countdown");
            Check(Player.CharacterIndex==selected[0]&&Player.StyleIndex==selected[2],"selected character and sleigh enter race");
            Reset();Garage.Refresh();
            Check(GarageOpen&&Appearance.Values.SequenceEqual(selected)&&Player.Cargo==20,"new race preserves style and resets delivery cargo");
            BeginConfiguredRace();
            foreach(var racer in Racers)racer.Finish(10);Finished=true;
            using(var key=new InputEventKey {PhysicalKeycode=Key.Enter,Pressed=true})_UnhandledInput(key);
            Check(GarageOpen&&!Finished&&Player.FinishTime<0,"results return to garage for a new selection");
            _testStep=1;
        }
        if(_testStep==1&&_testTime>.3f)
        {
            GarageClick(new(446,199));_testStep=2;
        }
        if(_testStep==2&&_testTime>.4f)
        {
            GD.Print($"GARAGE INPUT: viewport={GetViewport().GetVisibleRect().Size}, root={Garage.Size}, character={Appearance.Values[0]}");
            Check(Appearance.Values[0]==0,"mouse arrow button changes character");
            GarageClick(new(1040,663));_testStep=3;
        }
        if(_testStep==3&&_testTime>.5f)
        {
            Check(Started&&!GarageOpen,"mouse start button confirms customization");
            GD.Print(_testFailed?"GARAGE FAIL":"GARAGE PASS");GetTree().Quit(_testFailed?4:0);_testStep=4;
        }
    }
    private void GarageClick(Vector2 at)
    {
        GetViewport().PushInput(new InputEventMouseMotion {Position=at,GlobalPosition=at},true);
        GetViewport().PushInput(new InputEventMouseButton {Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=true},true);
        GetViewport().PushInput(new InputEventMouseButton {Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=false},true);
    }
    private void SetGarageExample(int character)
    {
        Appearance.Values[0]=character;Appearance.Values[1]=new[]{0,5,1,2,1,0,3}[character];
        Appearance.Values[2]=character%3;Appearance.Values[3]=character%3;
        Appearance.Values[4]=new[]{1,2,3,2,1,2,2}[character];Appearance.Values[5]=character%2;
        Appearance.Apply(Player);Garage.Refresh();
    }
}
