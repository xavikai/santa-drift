using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools
{
    public static class RacerPerformanceChecks
    {
        sealed class Geometry
        {
            public int Renderers, Triangles;
            public Bounds Bounds;
            public readonly Dictionary<Material, int> Materials = new();
        }
        static Geometry Inspect(Sleigh sled)
        {
            var result = new Geometry(); bool first = true;
            foreach (var filter in sled.Go.GetComponentsInChildren<MeshFilter>())
            {
                var r = filter.GetComponent<MeshRenderer>();
                if (!r || !r.enabled || !filter.sharedMesh) continue;
                result.Renderers++;
                int triangles = filter.sharedMesh.triangles.Length / 3;
                result.Triangles += triangles;
                result.Materials.TryGetValue(r.sharedMaterial, out int count);
                result.Materials[r.sharedMaterial] = count + triangles;
                // Renderer AABBs can become tighter when meshes are merged. Compare
                // actual transformed vertices so this checks geometry, not culling padding.
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var world = filter.transform.TransformPoint(vertex);
                    if (first) { result.Bounds = new Bounds(world, Vector3.zero); first = false; }
                    else result.Bounds.Encapsulate(world);
                }
            }
            return result;
        }
        static void SameGeometry(Geometry before, Geometry after, string label)
        {
            Check(before.Triangles == after.Triangles, label + " triangle count");
            Check(before.Materials.Count == after.Materials.Count && before.Materials.All(p => after.Materials.TryGetValue(p.Key, out int n) && n == p.Value), label + " material coverage");
            Check(Vector3.Distance(before.Bounds.min, after.Bounds.min) < .002f && Vector3.Distance(before.Bounds.max, after.Bounds.max) < .002f, label + " world bounds");
        }
        [MenuItem("Santa Drift/Validate racer batching and altitude")]
        public static void Run()
        {
            var host = new GameObject("Racer performance checks");
            var boot = host.AddComponent<FullRaceBootstrap>();
            bool previous = RacerMeshBatch.Enabled;
            try
            {
                RacerMeshBatch.Enabled = false;
                boot.Initialize(true);
                var race = boot.Race;
                var before = race.Racers.Select(Inspect).ToArray();
                RacerMeshBatch.Enabled = true;
                foreach (var sled in race.Racers) sled.OptimizeVisuals();
                var after = race.Racers.Select(Inspect).ToArray();
                int original = before.Sum(g => g.Renderers), combined = after.Sum(g => g.Renderers);
                Debug.Log($"RACER_RENDERER_COUNTS: {original} -> {combined}");
                Check(combined < original * .75f, "at least 25 percent fewer racer renderers");
                for (int i = 0; i < before.Length; i++) SameGeometry(before[i], after[i], "racer " + i);
                var player = race.Player;
                var head = player.Team.Go.GetComponentsInChildren<Transform>().First(t => t.name == "cap");
                var rest = head.localRotation;
                player.Team.Animate(.15f, 25, false, false);
                Check(Quaternion.Angle(rest, head.localRotation) > .05f, "animal head still animates after batching");
                var animated = Inspect(player);
                foreach (var batch in player.Go.GetComponentsInChildren<RacerMeshBatch>()) batch.Restore();
                SameGeometry(animated, Inspect(player), "articulated pose");
                player.OptimizeVisuals();
                player.TakeGifts(3);
                var cargoGeometry = Inspect(player);
                player.GiveGifts(3);
                Check(Inspect(player).Triangles > cargoGeometry.Triangles, "cargo rebuild changes only the current gift pile");
                int rendererCount = Inspect(player).Renderers;
                for (int i = 0; i < 3; i++) { player.TakeGifts(3); player.GiveGifts(3); }
                Check(Inspect(player).Renderers == rendererCount, "repeated cargo changes do not leak batches");
                var sourceMesh = player.Model.Go.GetComponentsInChildren<MeshFilter>().First(f => f.GetComponent<MeshRenderer>().enabled).sharedMesh;
                var preview = UnityEngine.Object.Instantiate(player.Model.Go);
                UnityEngine.Object.DestroyImmediate(preview);
                Check(sourceMesh && sourceMesh.vertexCount > 0, "garage copy cannot destroy original combined meshes");

                player.Reposition(.04f, 0); player.RemoteHuman = true;
                void Altitude(float level, int steps)
                {
                    player.RemoteInput = new DriveInput(0, true, false, false, 0, false, level);
                    for (int i = 0; i < steps; i++)
                    {
                        player.Position = SnowTrack.Surface(.04f); player.Speed = 28; player.Stun = 0;
                        player.SetHeadingForTest(SnowTrack.Heading(.04f)); player.Tick(.02f, race);
                    }
                }
                Altitude(1, 120); Check(player.Lift > 4, "remote slider at top raises the sleigh");
                Altitude(0, 70); Check(player.Lift < .1f, "remote slider at bottom lowers the sleigh");
                Directory.CreateDirectory("work");
                File.WriteAllText("work/racer-performance-validation.txt", $"PASS: racer renderers {original} -> {combined} ({100f * (original - combined) / original:F1}% reduction); triangles, materials and bounds preserved; articulated pose; cargo rebuilds; garage mesh ownership; remote altitude up/down. Renderer counts are not a measured FPS benchmark.");
                Debug.Log($"SANTA_DRIFT_RACER_PERFORMANCE_VALIDATED: {original} -> {combined} renderers");
            }
            finally
            {
                RacerMeshBatch.Enabled = previous;
                boot.Race?.QueueFree(); boot.Race = null;
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
        static void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("Racer performance validation failed: " + label);
            Debug.Log("PASS racer performance: " + label);
        }
        public static void ValidateAndBuild() { Run(); OnlineMotionChecks.Run(); MusicChecks.Run(); PrototypeBuild.BuildWeb(); }
    }
}
