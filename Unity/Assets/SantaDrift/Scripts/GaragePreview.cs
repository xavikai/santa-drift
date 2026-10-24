using System;
using UnityEngine;

namespace SantaDrift.UnityDemo
{
    // A separate display camera keeps the entire team clear of the garage controls.
    public sealed class GaragePreview : IDisposable
    {
        const int DisplayLayer = 30;
        readonly GameObject stage;
        readonly Camera camera;
        readonly Transform turntable;
        readonly RenderTexture texture;
        GameObject model, animals;
        string appearance;
        float yaw;
        public Texture Texture => texture;

        public GaragePreview()
        {
            stage = new GameObject("Garage display");
            stage.transform.position = new Vector3(0, 1000, 0);
            var pivot = new GameObject("Turntable");
            pivot.transform.SetParent(stage.transform, false);
            pivot.transform.localPosition = new Vector3(0, 0, -1.4f);
            turntable = pivot.transform;
            var view = new GameObject("Garage camera");
            view.transform.SetParent(stage.transform, false);
            camera = view.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.075f, .15f, .23f);
            camera.cullingMask = 1 << DisplayLayer;
            camera.orthographic = true;
            camera.orthographicSize = 3.9f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 40;
            camera.transform.localPosition = new Vector3(8, 5, -8);
            camera.transform.LookAt(stage.transform.position + new Vector3(0, 1.1f, -1.4f));
            texture = new RenderTexture(960, 768, 24) { name = "Garage preview" };
            texture.Create();
            camera.targetTexture = texture;
            stage.SetActive(false);
        }

        public void Show(SantaDrift.Sleigh player, int[] values)
        {
            stage.SetActive(true);
            string key = string.Join(",", values);
            if (appearance == key) return;
            appearance = key;
            if (model) { model.SetActive(false); WinterArt.Kill(model); }
            if (animals) { animals.SetActive(false); WinterArt.Kill(animals); }
            model = Copy(player.Model.Go);
            animals = Copy(player.Team.Go);
        }

        GameObject Copy(GameObject source)
        {
            var copy = UnityEngine.Object.Instantiate(source, turntable, false);
            copy.transform.localPosition = new Vector3(0, 0, 1.4f);
            copy.transform.localRotation = Quaternion.identity;
            copy.SetActive(true);
            foreach (var child in copy.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = DisplayLayer;
            return copy;
        }

        public void Turn(float degrees) { yaw += degrees; turntable.localRotation = Quaternion.Euler(0, yaw, 0); }
        public void Hide() { if (stage) stage.SetActive(false); }
        public void Dispose()
        {
            if (camera) camera.targetTexture = null;
            texture.Release();
            WinterArt.Kill(texture);
            WinterArt.Kill(stage);
        }
    }
}
