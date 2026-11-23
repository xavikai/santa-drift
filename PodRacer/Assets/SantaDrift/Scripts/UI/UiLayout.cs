using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SantaDrift.UnityDemo
{
    public sealed class UiLayout
    {
        public const string FileName = "distribucio-ui.json";

        [Serializable]
        sealed class Document
        {
            public List<Placement> buttons = new();
        }

        [Serializable]
        sealed class Placement
        {
            public string id;
            public bool touch;
            public Vector2 offset;
        }

        readonly VisualElement root;
        readonly Dictionary<string, VisualElement> controls = new();
        readonly Dictionary<(string, bool), Vector2> offsets = new();
        bool touch;

        public UiLayout(VisualElement root, TextAsset asset)
        {
            this.root = root;
            if (asset && TryRead(asset.text, out var document))
                foreach (var item in document.buttons)
                    offsets[(item.id, item.touch)] = item.offset;
            root.RegisterCallback<GeometryChangedEvent>(e => { if (e.target == root) Apply(); });
        }

        public static bool IsValid(string json) => TryRead(json, out _);

        static bool TryRead(string json, out Document document)
        {
            try { document = JsonUtility.FromJson<Document>(json); }
            catch (ArgumentException) { document = null; }
            if (document?.buttons == null) return false;
            var keys = new HashSet<(string, bool)>();
            foreach (var item in document.buttons)
                if (item == null || string.IsNullOrWhiteSpace(item.id) || !keys.Add((item.id, item.touch)) ||
                    !float.IsFinite(item.offset.x) || !float.IsFinite(item.offset.y) ||
                    Mathf.Abs(item.offset.x) > 1 || Mathf.Abs(item.offset.y) > 1)
                    return false;
            return true;
        }

        public void Register(string scope, VisualElement element)
        {
            if (!string.IsNullOrEmpty(element.name)) scope += "/" + element.name;
            if (element is Button || element.ClassListContains("tbtn") || element.ClassListContains("alt-slider"))
            {
                controls.Add(scope, element);
                return;
            }
            foreach (var child in element.Children()) Register(scope, child);
        }

        public void SetMode(bool value)
        {
            touch = value;
            Apply();
        }

        void Apply()
        {
            var size = root.layout.size;
            if (size.x <= 0 || size.y <= 0 || !float.IsFinite(size.x) || !float.IsFinite(size.y)) return;
            foreach (var pair in controls)
                Apply(pair.Value, offsets.TryGetValue((pair.Key, touch), out var offset) ? offset : Vector2.zero, size);
        }

        static void Apply(VisualElement element, Vector2 offset, Vector2 size)
        {
            element.style.translate = offset == Vector2.zero
                ? new StyleTranslate(StyleKeyword.Null)
                : new StyleTranslate(new Translate(offset.x * size.x, offset.y * size.y, 0));
        }

#if UNITY_EDITOR
        VisualElement overlay, outline;
        string selected;
        int pointer = -1;
        Vector2 pointerOrigin, offsetOrigin;
        Rect originalBounds;
        public bool Editing => overlay?.parent != null;
        public bool HasSelection => selected != null;

        public void Edit(bool enabled)
        {
            if (!enabled)
            {
                if (pointer >= 0 && overlay.HasPointerCapture(pointer)) overlay.ReleasePointer(pointer);
                pointer = -1;
                overlay?.RemoveFromHierarchy();
                selected = null;
                return;
            }
            if (Editing) return;
            overlay = new VisualElement { style = { position = Position.Absolute, top = 0, right = 0, bottom = 0, left = 0 } };
            outline = new VisualElement { pickingMode = PickingMode.Ignore };
            outline.style.position = Position.Absolute;
            outline.style.borderTopWidth = outline.style.borderRightWidth = outline.style.borderBottomWidth = outline.style.borderLeftWidth = 2;
            var color = new Color(.36f, .85f, 1f);
            outline.style.borderTopColor = outline.style.borderRightColor = outline.style.borderBottomColor = outline.style.borderLeftColor = color;
            outline.style.display = DisplayStyle.None;
            overlay.Add(outline);
            overlay.RegisterCallback<PointerDownEvent>(StartDrag);
            overlay.RegisterCallback<PointerMoveEvent>(MoveDrag);
            overlay.RegisterCallback<PointerUpEvent>(e => EndDrag(e.pointerId));
            overlay.RegisterCallback<PointerCancelEvent>(e => EndDrag(e.pointerId));
            overlay.RegisterCallback<PointerCaptureOutEvent>(e => { if (pointer == e.pointerId) pointer = -1; });
            root.Add(overlay);
        }

        void StartDrag(PointerDownEvent e)
        {
            if (e.button != 0 || pointer >= 0) return;
            selected = null;
            foreach (var (id, control) in controls)
                if (control.worldBound.Contains(e.position) && IsDisplayed(control)) selected = id;
            ShowOutline();
            if (!HasSelection) return;
            pointer = e.pointerId;
            pointerOrigin = e.position;
            offsets.TryGetValue((selected, touch), out offsetOrigin);
            originalBounds = controls[selected].worldBound;
            overlay.CapturePointer(pointer);
        }

        static bool IsDisplayed(VisualElement control)
        {
            for (var node = control; node != null; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None || !node.visible) return false;
            return true;
        }

        void MoveDrag(PointerMoveEvent e)
        {
            if (e.pointerId != pointer || !HasSelection) return;
            Rect bounds = root.worldBound;
            if (bounds.width <= 0 || bounds.height <= 0) return;
            Vector2 delta = (Vector2)e.position - pointerOrigin;
            delta.x = LimitMove(delta.x, bounds.xMin - originalBounds.xMin, bounds.xMax - originalBounds.xMax);
            delta.y = LimitMove(delta.y, bounds.yMin - originalBounds.yMin, bounds.yMax - originalBounds.yMax);
            var offset = offsetOrigin + new Vector2(delta.x / bounds.width, delta.y / bounds.height);
            offset = new Vector2(Mathf.Clamp(offset.x, -1, 1), Mathf.Clamp(offset.y, -1, 1));
            if (offset == Vector2.zero) offsets.Remove((selected, touch));
            else offsets[(selected, touch)] = offset;
            Apply(controls[selected], offset, root.layout.size);
            var origin = root.WorldToLocal(originalBounds.position);
            PositionOutline(new Rect(origin + delta, originalBounds.size));
        }

        static float LimitMove(float value, float min, float max) => min <= max ? Mathf.Clamp(value, min, max) : 0;

        void EndDrag(int id)
        {
            if (id != pointer) return;
            pointer = -1;
            if (overlay.HasPointerCapture(id)) overlay.ReleasePointer(id);
        }

        void ShowOutline()
        {
            outline.style.display = HasSelection ? DisplayStyle.Flex : DisplayStyle.None;
            if (HasSelection)
            {
                var bounds = controls[selected].worldBound;
                PositionOutline(new Rect(root.WorldToLocal(bounds.position), bounds.size));
            }
        }

        void PositionOutline(Rect bounds)
        {
            outline.style.left = bounds.x;
            outline.style.top = bounds.y;
            outline.style.width = bounds.width;
            outline.style.height = bounds.height;
        }

        public void ResetSelection()
        {
            if (!HasSelection) return;
            offsets.Remove((selected, touch));
            Apply();
            selected = null;
            ShowOutline();
        }

        public string Serialize()
        {
            var document = new Document();
            foreach (var pair in offsets)
                document.buttons.Add(new Placement { id = pair.Key.Item1, touch = pair.Key.Item2, offset = pair.Value });
            document.buttons.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.id, b.id);
                return order != 0 ? order : a.touch.CompareTo(b.touch);
            });
            return JsonUtility.ToJson(document, true);
        }
#endif
    }
}
