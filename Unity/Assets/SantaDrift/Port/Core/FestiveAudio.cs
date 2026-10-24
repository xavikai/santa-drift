// Migrated from Scripts/FestiveAudio.cs; Unity bridge in Port/.
using Godot;
using System;
using System.Collections.Generic;

namespace SantaDrift {

public partial class FestiveAudio : Node
{
    public float Volume {get;private set;}=.6f;
    public bool Muted {get;private set;}
    public bool MusicEnabled {get;private set;}=true;
    public int PlayedCues {get;private set;}
    public int LastTierCue {get;private set;}
    private AudioStreamPlayer _bells,_glide,_music;
    private readonly List<AudioStreamPlayer> _voices=new();
    private readonly Dictionary<string,double> _lastCue=new();
    private double _clock;
    private int _tier,_landings,_cargo,_hits,_count=-1;
    private bool _boost,_finished;
    public override void _Ready()
    {
        WinterSounds.Prepare();
        AudioStreamPlayer Loop(string key)
        {var p=new AudioStreamPlayer {Stream=WinterSounds.Clips[key],VolumeDb=-80};AddChild(p);p.Play();return p;}
        _bells=Loop("bells");_glide=Loop("glide");_music=Loop("music");
        for(int i=0;i<8;i++){var p=new AudioStreamPlayer();AddChild(p);_voices.Add(p);}
    }
    public override void _ExitTree()
    {
        foreach(var p in _voices){p.Stop();p.Stream=null;}
        foreach(var p in new[]{_bells,_glide,_music})if(p!=null){p.Stop();p.Stream=null;}
        foreach(var clip in WinterSounds.Clips.Values)clip.Dispose();WinterSounds.Clips.Clear();
    }
    public void Reset(Sleigh player)
    {
        foreach(var p in _voices)p.Stop();_lastCue.Clear();_tier=_landings=_hits=0;_count=-1;
        _cargo=player.Cargo;_boost=_finished=false;LastTierCue=0;
    }
    public void ToggleMute()=>Muted=!Muted;
    public void ToggleMusic()=>MusicEnabled=!MusicEnabled;
    public void ChangeVolume(float delta)=>Volume=Mathf.Clamp(Volume+delta,0,1);
    private float Db(float gain)=>gain<=.0001f||Muted||Volume<=0?-80:Mathf.LinearToDb(gain*Volume);
    public void Cue(string key)
    {
        if(!WinterSounds.Clips.TryGetValue(key,out var clip))return;
        double gap=key=="pickup"?.09:.14;
        if(_lastCue.TryGetValue(key,out double last)&&_clock-last<gap)return;
        _lastCue[key]=_clock;PlayedCues++;
        var voice=_voices.Find(p=>!p.Playing)??_voices[0];
        voice.Stream=clip;voice.VolumeDb=Db(.6f);voice.PitchScale=1;voice.Play();
        if(key.StartsWith("tier"))LastTierCue=int.Parse(key.Substring(4));
    }
    public void Tick(float dt,Race race)
    {
        _clock+=dt;var s=race.Player;
        foreach(var voice in _voices){voice.StreamPaused=race.Paused;if(voice.Playing)voice.VolumeDb=Db(.6f);}
        _bells.StreamPaused=_glide.StreamPaused=_music.StreamPaused=race.Paused;
        if(race.Paused)return;
        bool active=race.Started&&race.Countdown<=0&&!race.PlayerFinished;
        float speed=active?Mathf.Clamp(s.Speed/28,0,1):0;
        _bells.PitchScale=.85f+speed*.5f;_bells.VolumeDb=Db(speed*.28f*(s.Airborne?.25f:1));
        _glide.PitchScale=.85f+s.DriftTier*.14f;
        _glide.VolumeDb=Db(active&&!s.Airborne?speed*(s.Drifting?.38f:.1f):0);
        _music.VolumeDb=Db(MusicEnabled?(active?.18f:.12f):0);
        if(race.Started&&race.Countdown>0)
        {int count=Mathf.CeilToInt(race.Countdown);if(count!=_count&&count<=3)Cue("count");_count=count;}
        else if(race.Started&&_count>0){Cue("go");_count=0;}
        if(s.DriftTier>_tier){Cue("tier"+s.DriftTier);}_tier=s.DriftTier;
        if(s.Boost>0&&!_boost)Cue("boost");_boost=s.Boost>0;
        if(s.LandingCount>_landings)Cue("land");_landings=s.LandingCount;
        if(s.Cargo>_cargo)Cue("pickup");else if(s.Cargo<_cargo&&s.Stun>0)Cue("hit");_cargo=s.Cargo;
        if(race.Hits>_hits)Cue("pickup");_hits=race.Hits;
        if(race.PlayerFinished&&!_finished)Cue("finish");_finished=race.PlayerFinished;
    }
}

}
