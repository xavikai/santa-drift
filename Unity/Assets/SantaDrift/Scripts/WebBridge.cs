using UnityEngine;
using System.Runtime.InteropServices;

namespace SantaDrift.UnityDemo
{
    public static class WebBridge
    {
        [System.Serializable] private sealed class FullState { public string engine="Unity · URP",phase,circuit,ability,room;public int racers,cargo,lap,driftLevel,character,animals,players,received;public float speed,time,charge,boost;public bool airborne,paused,online;}
        public static void PublishFull(FullRaceBootstrap entry)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var r=entry.Race;var p=r.Player;
            SantaDriftStatus(JsonUtility.ToJson(new FullState{phase=r.ModeScreen?"menu":r.RoomOpen?"room":r.GarageOpen?"garage":r.Countdown>0?"countdown":r.Finished?"finished":"racing",circuit=SantaDrift.SnowTrack.CircuitName,ability=SantaDrift.Sleigh.AbilityName(p.Ability),room=r.Online.Code,players=r.Online.Players.Count,received=r.Online.ReceivedFrames,racers=r.Racers.Count,cargo=p.Cargo,lap=p.CompletedLaps,driftLevel=p.DriftTier,character=p.CharacterIndex,animals=p.UsesDogs?1:0,speed=p.Speed,time=r.Elapsed,charge=p.DriftCharge,boost=p.Boost,airborne=p.Airborne,paused=r.Paused,online=r.Online.InMatch}));
#endif
        }
        [System.Serializable] private sealed class State
        {
            public string engine="Unity · URP",phase;public float speed,charge,boost,time,progress,trackLength;
            public int cargo,shots,hits,driftLevel,lap;public bool paused;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void SantaDriftStatus(string json);
#endif
        public static void Publish(DemoRace race)
        {
            if(!Application.absoluteURL.Contains("qa=1"))return;
            var p=race.Player;var state=new State {phase=!race.Started?"menu":race.Countdown>0?"countdown":race.Finished?"finished":"racing",speed=p.Speed,charge=p.Charge,boost=p.Boost,time=race.Elapsed,progress=p.Progress,trackLength=race.Track.Length,cargo=p.Cargo,shots=p.Shots,hits=p.Hits,driftLevel=p.DriftLevel,lap=p.Laps,paused=race.Paused};
#if UNITY_WEBGL && !UNITY_EDITOR
            SantaDriftStatus(JsonUtility.ToJson(state));
#endif
        }
    }
}
