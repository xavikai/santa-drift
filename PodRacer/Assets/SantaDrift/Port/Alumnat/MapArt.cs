using System;
using System.Collections.Generic;
using SantaDrift.Engine;
using U = UnityEngine;

namespace SantaDrift.Alumnat
{
    public static class MapArt
    {
        static readonly Dictionary<U.Material, (U.Material instance, U.Color emission, int phase)> lights = new();

        [U.RuntimeInitializeOnLoadMethod(U.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearLights() => lights.Clear();

        // Els prefabs de mapa s'editen amb les coordenades i els materials de Unity.
        public static Node3D Add(Node3D parent, string key, Action<Node3D> fallback, Vector3 position = default)
        {
            var layer = new Node3D { Name = key, Position = position };
            parent.AddChild(layer);
            var prefab = Models.Catalog ? Models.Catalog.MapPrefab(key) : null;
            if (prefab)
            {
                var instance = U.Object.Instantiate(prefab, layer.Go.transform, false);
                BindLights(instance);
            }
            else fallback(layer);
            return layer;
        }

        static void BindLights(U.GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<U.MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    const string prefix = "llum-garlanda-";
                    if (!material || !material.name.StartsWith(prefix, StringComparison.Ordinal) ||
                        !int.TryParse(material.name.Substring(prefix.Length), out int phase) ||
                        !material.HasProperty("_EmissionColor")) continue;

                    if (!lights.TryGetValue(material, out var light) || !light.instance)
                    {
                        light = (new U.Material(material), material.GetColor("_EmissionColor"), phase);
                        lights[material] = light;
                    }
                    materials[i] = light.instance;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        public static void AnimateLights(float time)
        {
            foreach (var light in lights.Values)
                if (light.instance)
                    light.instance.SetColor("_EmissionColor", light.emission * (1.1f + 1.6f * Mathf.Max(0, Mathf.Sin(time * 2.1f + light.phase * 1.7f))) / 1.4f);
        }
    }
}
