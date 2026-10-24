using Godot;
using System;
using System.Linq;

namespace SantaDrift;

public partial class Race
{
    private bool _feedbackTest,_driftPreview;
    private int _feedbackStage,_feedbackRound;
    private float _roundStarted,_releasedAt;
    private int _fxBefore;
    private readonly float[] _holdTimes={.3f,1.03f,1.84f,2.8f,1.84f};
    private void BeginFeedbackRound()
    {
        Player.Reset(4.35f,0);Player.Speed=22;_roundStarted=_testTime;
        Sound.Reset(Player);_fxBefore=Snow.SpawnedCount;
        TestKey(Key.W,true);TestKey(Key.Space,true);TestKey(Key.A,true);TestKey(Key.D,false);_feedbackStage=1;
    }
    private void RunFeedbackChecks()
    {
        if(_testTime>35){Check(false,"feedback test timeout");return;}
        if(_feedbackStage==0)
        {
            foreach(var r in Racers.Skip(1))r.Finish(1);
            Check(WinterSounds.Clips.Count>=12,"original audio samples generated");
            bool clean=true;
            foreach(var clip in WinterSounds.Clips.Values)
            {
                var bytes=clip.Data;long energy=0;int peak=0;
                for(int i=0;i<bytes.Length;i+=2){int value=(short)(bytes[i]|bytes[i+1]<<8);peak=Math.Max(peak,Math.Abs(value));energy+=(long)value*value;}
                clean&=clip.MixRate==WinterSounds.Rate&&bytes.Length>1000&&peak<32767&&Math.Sqrt((double)energy/(bytes.Length/2))>100;
            }
            Check(clean,"PCM samples contain audible signal without clipping");
            Check(WinterSounds.Clips["music"].LoopMode==AudioStreamWav.LoopModeEnum.Forward,"winter melody loops");
            if(!_driftPreview)WinterSounds.Clips["music"].SaveToWav("res://PreviewWinterMusic.wav");
            BeginFeedbackRound();
        }
        if(_feedbackStage==1)
        {
            float heading=Mathf.Atan2(-Player.Forward.X,-Player.Forward.Z);
            bool left=Mathf.AngleDifference(heading,SnowTrack.Heading(Player.TrackAngle+.06f))>.01f;
            TestKey(Key.A,left);TestKey(Key.D,!left);
            if(_testTime-_roundStarted<_holdTimes[_feedbackRound])return;
            int expected=_feedbackRound==4?2:_feedbackRound;
            GD.Print($"DRIFT SNAPSHOT: round={_feedbackRound}, tier={Player.DriftTier}, charge={Player.DriftCharge:F2}, speed={Player.Speed:F1}");
            Check(Player.Drifting&&Player.DriftTier==expected,$"held drift reaches tier {expected}");
            if(expected>0)
            {
                Check(Sound.LastTierCue==expected,$"tier {expected} plays matching charge chime");
                Check(Snow.SpawnedCount>_fxBefore&&Snow.ActiveCount>0,"snow and spark pool emits during moving drift");
            }
            if(_driftPreview&&_feedbackRound==3)
            {
                if(_capturePath.Length>0)GetViewport().GetTexture().GetImage().SavePng(_capturePath);
                GD.Print("DRIFT VISUAL PASS");GetTree().Quit(_testFailed?4:0);_feedbackStage=9;return;
            }
            if(_feedbackRound==4)Check(Player.Hit(),"impact interrupts a charged drift");
            else TestKey(Key.Space,false);
            TestKey(Key.A,false);TestKey(Key.D,false);_releasedAt=_testTime;_feedbackStage=2;return;
        }
        if(_feedbackStage==2)
        {
            if(_testTime-_releasedAt<.08f)return;
            GD.Print($"RELEASE SNAPSHOT: tier={Player.BoostTier}, boost={Player.Boost:F2}, drifting={Player.Drifting}, charge={Player.DriftCharge:F2}, stun={Player.Stun:F2}, air={Player.Airborne}");
            if(_feedbackRound==0)Check(Player.Boost<=0,"early release awards no boost");
            else if(_feedbackRound==4)Check(Player.Boost<=0&&Player.DriftCharge==0,"interruption cannot award a free boost");
            else
            {
                Check(Player.BoostTier==_feedbackRound&&Player.LastReleasedTier==_feedbackRound,$"release activates tier {_feedbackRound}");
                Check(Mathf.Abs(Player.Boost-Sleigh.TierDuration(_feedbackRound))<.16f,$"tier {_feedbackRound} boost has correct duration");
            }
            _feedbackRound++;
            if(_feedbackRound<5){BeginFeedbackRound();return;}
            TestKey(Key.Space,false);TestKey(Key.W,false);Player.ObstacleHit();
            bool muted=Sound.Muted;_UnhandledInput(new InputEventKey{PhysicalKeycode=Key.M,Pressed=true});
            Check(Sound.Muted!=muted,"M toggles sound mute");
            _UnhandledInput(new InputEventKey{PhysicalKeycode=Key.M,Pressed=true});
            bool music=Sound.MusicEnabled;_UnhandledInput(new InputEventKey{PhysicalKeycode=Key.N,Pressed=true});
            Check(Sound.MusicEnabled!=music,"N toggles winter music");
            _UnhandledInput(new InputEventKey{PhysicalKeycode=Key.N,Pressed=true});
            for(int i=0;i<15;i++)_UnhandledInput(new InputEventKey{PhysicalKeycode=Key.Plus,Pressed=true});
            Check(Sound.Volume==1,"volume clamps at 100 percent");
            for(int i=0;i<15;i++)_UnhandledInput(new InputEventKey{PhysicalKeycode=Key.Minus,Pressed=true});
            Check(Sound.Volume==0,"volume clamps at zero");Sound.ChangeVolume(.6f);
            _roundStarted=_testTime;_feedbackStage=3;
        }
        if(_feedbackStage==3&&_testTime-_roundStarted>.9f)
        {
            Check(Snow.ActiveCount==0,"snow pool settles after sleigh stops");
            Paused=true;Sound.Tick(.01f,this);Paused=false;Sound.Tick(.01f,this);
            Check(Sound.PlayedCues>0,"audio event pipeline played gameplay cues");
            Reset();Check(Snow.ActiveCount==0&&Player.DriftTier==0&&Player.BoostTier==0,"restart clears snow and charged drift state");
            GD.Print(_testFailed?"FEEDBACK FAIL":"FEEDBACK PASS");GetTree().Quit(_testFailed?4:0);_feedbackStage=9;
        }
    }
}
