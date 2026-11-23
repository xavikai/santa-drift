using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using G = SantaDrift.Engine;

namespace SantaDrift.UnityDemo.EditorTools
{
    public static class OnlineMotionChecks
    {
        [MenuItem("Santa Drift/Validate online motion")]
        public static void Run()
        {
            var host = new GameObject("Online motion checks");
            var boot = host.AddComponent<FullRaceBootstrap>();
            try
            {
                boot.Initialize(true);
                var sled = boot.Race.Player;
                G.Vector3 origin = sled.Position;
                RacerFrame Frame(float x, float yaw)
                {
                    var frame = sled.Capture();
                    frame.P = Wire.Pack(origin + new G.Vector3(x, 0, 0));
                    frame.R = new[] { 0f, yaw, 0f };
                    return frame;
                }
                void Receive(float x, float yaw, float time) => sled.RestoreReplica(Frame(x, yaw), time);
                void Render(int ticks, float dt) { for (int i = 0; i < ticks; i++) sled.TickReplica(dt, 0); }

                sled.ResetReplica(); Receive(0, 0, 1);
                Receive(1, .1f, 1.05f);
                Check(Mathf.Abs(sled.Rotation.Y) < .0001f, "packet arrival does not snap heading");
                Render(1, 1f / 60);
                Check(sled.Rotation.Y > .001f && sled.Rotation.Y < .1f, "heading turns progressively at render rate");
                Check(sled.Forward.DistanceTo(new G.Vector3(-G.Mathf.Sin(sled.Rotation.Y), 0, -G.Mathf.Cos(sled.Rotation.Y))) < .001f, "camera forward follows displayed heading");
                Render(20, 1f / 60);
                Check(sled.Position.X > origin.X + 1.5f, "replica continues moving between snapshots");
                Render(180, 1f / 60);
                var stopped = sled.Position;
                Render(180, 1f / 60);
                Check(sled.Position.DistanceTo(stopped) < .001f && sled.Position.X <= origin.X + 3.01f, "stalled connection stops bounded extrapolation");

                sled.ResetReplica(); Receive(0, 359 * Mathf.Deg2Rad, 2);
                Receive(0, 1 * Mathf.Deg2Rad, 2.05f); Render(1, 1f / 60);
                Check(Mathf.Abs(Mathf.DeltaAngle(359, sled.Rotation.Y * Mathf.Rad2Deg)) < 2, "359 to 1 degrees takes the short turn");
                Receive(100, 1.2f, 3);
                Check(sled.Position.DistanceTo(origin + new G.Vector3(100, 0, 0)) < .001f && Mathf.Abs(sled.Rotation.Y - 1.2f) < .001f, "recovery teleports snap without dragging across the track");
                sled.ResetReplica(); Receive(0, 0, 0); Render(30, 1f / 60);
                Check(sled.Position.DistanceTo(origin) < .001f, "new round clears prediction velocity");

                // Repeated 20 Hz snapshots with jitter must remain smooth at 30, 60 and 120 FPS.
                foreach (int fps in new[] { 30, 60, 120 })
                {
                    sled.ResetReplica(); Receive(0, 0, 10);
                    float time = 0, next = .05f, maxStep = 0;
                    for (int i = 0; i < fps * 2; i++)
                    {
                        time += 1f / fps;
                        if (time >= next)
                        {
                            Receive(time * 10, time * .6f, 10 + time);
                            next = time + (i % 2 == 0 ? .04f : .07f);
                        }
                        float before = sled.Rotation.Y;
                        Render(1, 1f / fps);
                        maxStep = Mathf.Max(maxStep, Mathf.Abs(G.Mathf.AngleDifference(before, sled.Rotation.Y)));
                    }
                    Check(maxStep < .06f, "jittered turns remain smooth at " + fps + " FPS");
                }
                Directory.CreateDirectory("work");
                File.WriteAllText("work/online-motion-validation.txt", "PASS: no packet heading snaps; camera follows interpolated heading; movement between snapshots; bounded prediction on stalls; angle wrap; teleports; round reset; jitter at 30/60/120 FPS.");
                Debug.Log("SANTA_DRIFT_ONLINE_MOTION_VALIDATED");
            }
            finally
            {
                boot.Race?.QueueFree(); boot.Race = null;
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
        static void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("Online motion validation failed: " + label);
            Debug.Log("PASS online motion: " + label);
        }
        public static void ValidateAndBuild() { Run(); MusicChecks.Run(); PrototypeBuild.BuildWeb(); }
    }
}
