using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using G = SantaDrift.Engine;

namespace SantaDrift.UnityDemo
{
    // Combina només peces rígides del mateix material. Les articulacions conserven
    // el seu transform i continuen animant-se; no es modifica cap malla original.
    public sealed class RacerMeshBatch : MonoBehaviour
    {
        public static bool Enabled = true;
        readonly List<Mesh> meshes = new();
        readonly List<GameObject> batches = new();
        readonly List<MeshRenderer> sources = new();
        RacerMeshBatch owner;

        public static void Combine(G.Node3D root, params G.Node3D[] joints)
        {
            if (!Enabled || root == null || !root.Go) return;
            var existing = root.Go.GetComponent<RacerMeshBatch>();
            if (existing && existing.batches.Count > 0) return;
            var boundaries = new HashSet<Transform>(joints.Where(j => j != null).Select(j => j.Go.transform));
            var origin = root.Go.transform;
            Transform Anchor(Transform part)
            {
                for (var t = part; t && t != origin; t = t.parent)
                    if (boundaries.Contains(t)) return t;
                return origin;
            }
            var filters = root.Go.GetComponentsInChildren<MeshFilter>().Where(f =>
            {
                var r = f.GetComponent<MeshRenderer>();
                return r && r.enabled && f.sharedMesh && f.sharedMesh.isReadable
                    && f.sharedMesh.subMeshCount == 1 && r.sharedMaterials.Length == 1
                    && r.sharedMaterial && r.sharedMaterial.renderQueue < 3000;
            });
            foreach (var group in filters.GroupBy(f =>
            {
                var r = f.GetComponent<MeshRenderer>();
                return (anchor: Anchor(f.transform), material: r.sharedMaterial, shadows: r.shadowCastingMode,
                    receive: r.receiveShadows, layer: r.gameObject.layer);
            }).ToArray())
            {
                var parts = group.ToArray();
                if (parts.Length < 2) continue;
                if (!existing)
                {
                    existing = root.Go.AddComponent<RacerMeshBatch>();
                    existing.owner = existing;
                }
                var mesh = new Mesh { name = "Rigid racer parts", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(parts.Select(f => new CombineInstance
                {
                    mesh = f.sharedMesh,
                    transform = group.Key.anchor.worldToLocalMatrix * f.transform.localToWorldMatrix
                }).ToArray(), true, true);
                var batch = new GameObject("Racer batch") { layer = group.Key.layer };
                batch.transform.SetParent(group.Key.anchor, false);
                batch.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = batch.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = group.Key.material;
                renderer.shadowCastingMode = group.Key.shadows;
                renderer.receiveShadows = group.Key.receive;
                existing.meshes.Add(mesh); existing.batches.Add(batch);
                foreach (var part in parts)
                {
                    var source = part.GetComponent<MeshRenderer>();
                    source.enabled = false; existing.sources.Add(source);
                }
            }
        }

        public static void Clear(G.Node3D root)
        {
            if (root?.Go) root.Go.GetComponent<RacerMeshBatch>()?.Release(true);
        }
        public void Restore() => Release(true);
        static void Kill(Object value) { if (value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); } }
        void Release(bool restore)
        {
            // Les còpies del garatge comparteixen les malles, però no en són propietàries.
            if (owner != this) return;
            if (restore) foreach (var source in sources) if (source) source.enabled = true;
            foreach (var batch in batches) if (batch) { batch.SetActive(false); Kill(batch); }
            foreach (var mesh in meshes) Kill(mesh);
            sources.Clear(); batches.Clear(); meshes.Clear();
        }
        void OnDestroy() => Release(false);
    }
}
