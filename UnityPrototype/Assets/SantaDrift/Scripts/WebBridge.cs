using UnityEngine;
using System.Runtime.InteropServices;

namespace SantaDrift.UnityDemo
{
    public static class WebBridge
    {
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
