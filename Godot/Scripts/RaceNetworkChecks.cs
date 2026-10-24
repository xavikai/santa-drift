using Godot;
using System;
using System.Linq;

namespace SantaDrift;

public partial class Race
{
    private bool _networkHostTest,_networkClientTest,_circuitsTest,_sessionPreview,_roomPreview,_networkReadySent;
    private int _networkPort=24675,_networkReport,_testCircuit;
    private float _networkLeaveAt;
    private bool _networkStyleSent;
    private Vector3 _remoteStart;
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void NetworkTestReport(int phase)
    {
        if(_networkHostTest&&Online.IsHost&&Online.Players.Any(p=>p.Peer==Multiplayer.GetRemoteSenderId()))_networkReport=phase;
    }
    private void RunNetworkChecks()
    {
        if(_testTime>35){Check(false,"network integration completes within timeout");return;}
        if(_networkHostTest)
        {
            if(_testStep==0&&Online.Players.Count==2)
            {
                Check(!Online.CanStart,"host cannot start until everyone is ready");
                Online.ToggleReady();_testStep=1;
            }
            if(_testStep==1&&Online.CanStart)
            {
                Check(Online.Players[1].Style[0]==3&&Online.Players[1].Style[1]==2&&Online.Players[1].Style[4]==2,"client customization and lobby edits arrive before readiness");
                Online.StartRoomRace();
                foreach(var bot in Racers.Skip(2))bot.Stun=100;
                _remoteStart=Racers[1].Position;_testStep=2;
            }
            if(_testStep==2&&Elapsed>2.1f)
            {
                var remote=Racers[1];
                GD.Print($"ONLINE CONTROL: inputs={Online.AcceptedInputs}, distance={remote.Position.DistanceTo(_remoteStart):F2}, speed={remote.Speed:F2}");
                Check(Online.AcceptedInputs>0&&remote.Position.DistanceTo(_remoteStart)>5,"real client controls move authoritative remote sleigh");
                Check(remote.Cargo==19,"remote gift shot consumes exactly one authoritative delivery gift");
                Check(remote.CharacterIndex==3&&remote.Team.Dogs,"remote driver and animals are synchronized");
                remote.StoreAbility(HolidayAbility.Shield);_testStep=3;
            }
            if(_testStep==3&&Elapsed>3.3f)
            {
                var remote=Racers[1];
                Check(remote.ShieldTime>0&&remote.Ability==HolidayAbility.None,"client activates shield through host");
                Check(!GiftImpact(remote,Player)&&remote.Cargo==19,"remote shield blocks host projectile without gift loss");
                Check(GiftImpact(remote,Player)&&remote.Cargo==16&&Pickups.Count(p=>p.Dropped)==3,"host combat creates shared dropped gifts");_testStep=4;
            }
            if(_testStep==4&&Elapsed>4.4f)
            {
                for(int i=0;i<Racers.Count;i++){Racers[i].CompletedLaps=Laps;Racers[i].Finish(90+i*4);}
                _testStep=5;
            }
            if(_testStep==5&&_networkReport==1)
            {
                Check(Finished,"host publishes completed race");Online.ReturnToRoom();_testStep=6;
            }
            if(_testStep==6&&_networkReport==2)
            {
                Check(RoomOpen&&Online.Players.All(p=>!p.Ready),"rematch returns both players to room and clears readiness");
                Online.Leave();_networkLeaveAt=_testTime;_testStep=7;
            }
            if(_testStep==7&&_testTime-_networkLeaveAt>.7f){GD.Print("ONLINE HOST PASS");GetTree().Quit();_testStep=8;}
        }
        else
        {
            if(Online.Players.Count==2&&!Online.InMatch&&!_networkReadySent)
            {
                if(!_networkStyleSent){Appearance.Values[4]=2;Online.UpdateLocalStyle();_networkStyleSent=true;return;}
                if(Online.StylePending||Online.Players.First(p=>p.Slot==Online.LocalSlot).Style[4]!=2)return;
                Check(SnowTrack.Circuit==Online.Circuit&&Player==Racers[1],"client uses host random circuit and assigned player slot");
                Online.ToggleReady();_networkReadySent=true;
            }
            if(Online.InMatch&&Countdown<=0)
            {
                NetworkTestInput=Elapsed<1.3f?new DriveInput(0,true,false,false):DriveInput.Stopped;
                if(_testStep==0&&Elapsed>.3f){Online.SendAction(1);_testStep=1;}
                if(_testStep==1&&Player.Ability==HolidayAbility.Shield){Online.SendAction(2);_testStep=2;}
                if(_testStep==2&&Player.Cargo==16)
                {
                    Check(Pickups.Count(p=>p.Dropped)==3,"client receives shared dropped gifts and authoritative cargo");_testStep=3;
                }
            }
            if(_testStep==3&&Finished)
            {
                Check(Online.ReceivedFrames>2&&Player.DeliveredGifts==16,"client receives snapshots and frozen delivered inventory");
                Check(Standings.Zip(Standings.Skip(1),(a,b)=>a.AdjustedTime<=b.AdjustedTime).All(x=>x),"online results match time minus delivered gifts");
                RpcId(1,MethodName.NetworkTestReport,1);_testStep=4;
            }
            if(_testStep==4&&RoomOpen&&!Online.InMatch)
            {
                Check(Online.Players.All(p=>!p.Ready)&&Player.Cargo==20&&SnowTrack.Circuit==Online.Circuit,"client resets for rematch with new shared circuit");
                RpcId(1,MethodName.NetworkTestReport,2);_testStep=5;
            }
            if(_testStep==5&&!Online.Active)
            {
                Check(ModeScreen&&Player==Racers[0],"host departure returns client to mode selection safely");
                GD.Print("ONLINE CLIENT PASS");GetTree().Quit();_testStep=6;
            }
        }
    }
    private void RunCircuitChecks()
    {
        if(_testStep++>0)return;
        var landmarks=new Vector3[3];
        for(int circuit=0;circuit<3;circuit++)
        {
            ChangeCircuit(circuit);Reset();landmarks[circuit]=SnowTrack.Point(1.2f);
            float length=0,minRadius=10000,maxError=0;
            for(int i=0;i<480;i++)
            {
                float t=i*Mathf.Tau/480,step=Mathf.Tau/480;
                var p=SnowTrack.Point(t);var before=SnowTrack.Point(t-step);var after=SnowTrack.Point(t+step);
                length+=p.DistanceTo(after);
                var a=p-before;var b=after-p;a.Y=b.Y=0;
                float angle=Mathf.Abs(Mathf.Atan2(a.X*b.Z-a.Z*b.X,a.Dot(b)));
                if(angle>.0001f)minRadius=Mathf.Min(minRadius,(a.Length()+b.Length())*.5f/angle);
                float found=SnowTrack.Nearest(p);maxError=Mathf.Max(maxError,Mathf.Abs(Mathf.AngleDifference(t,found)));
            }
            GD.Print($"CIRCUIT {circuit}: length={length:F1}, minRadius={minRadius:F1}, lookupError={maxError:F4}");
            Check(length>650&&minRadius>SnowTrack.HalfWidth&&maxError<.01f,$"circuit {circuit} has continuous drivable geometry");
            Check(MysteryBoxes.Count==15&&Pickups.Count==39&&Features.Count==15,$"circuit {circuit} rebuilds pickups, boxes and hazards");
        }
        Check(landmarks.Distinct().Count()==3,"random pool contains three different track layouts");
        Check(!OnlineSession.ValidStyle(new[]{99,0,0,0,0,0})&&!OnlineSession.ValidStyle(new[]{0,0}),"room rejects invalid customization data");
        ChooseLocal(1);Check(GarageOpen&&!Online.Active&&SnowTrack.Circuit==1,"local mode opens garage with selected circuit");
        GD.Print(_testFailed?"CIRCUITS FAIL":"CIRCUITS PASS");GetTree().Quit(_testFailed?4:0);
    }
}
