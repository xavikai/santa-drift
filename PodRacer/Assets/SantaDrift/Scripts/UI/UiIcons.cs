using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Game = SantaDrift;

namespace SantaDrift.UnityDemo
{
    public static class UiColors
    {
        public static readonly Color Gold = Hex("ffd782"), Ice = Hex("8be9ed"), Red = Hex("e34858"), White = Hex("eff6ff"), Muted = Hex("a6bdce"),
            Panel = Hex("1c3345"), Line = Hex("54778e"), Road = Hex("a2d0df"), Purple = Hex("c889ff"), Coal = Hex("ff6a2b"), Bark = Hex("7a4a2a"),
            Barretina = Hex("c8283b"), Skin = Hex("ffd7bb"), Dim = Hex("49647a");
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public static Color Of(SantaDrift.Engine.Color c) => new Color(c.R, c.G, c.B, c.A);
        public static Color Alpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    // Icones vectorials dibuixades amb Painter2D: no cal cap imatge externa.
    public sealed class UiIcon : VisualElement
    {
        public enum Kind { Ability, Gift, Caganer, Star, Left, Right, Pause, Recover, Snowflake, Up, Down }
        Kind kind;
        Game.HolidayAbility ability;
        bool on = true;
        bool hasImage;
        public UiIcon(Kind kind)
        {
            this.kind = kind;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            generateVisualContent += Draw;
            RefreshImage();
        }
        public void Set(Game.HolidayAbility value) { if (ability == value) return; ability = value; RefreshImage(); MarkDirtyRepaint(); }
        public void Set(bool value) { if (on == value) return; on = value; RefreshImage(); MarkDirtyRepaint(); }
        // Icona feta per l'alumnat (Assets/ALUMNAT/UI/icona-*.png): si n'hi ha, substitueix el dibuix.
        void RefreshImage()
        {
            var image = UiSkin.Icon(kind, ability);
            hasImage = image != null;
            style.backgroundImage = hasImage ? new StyleBackground(image) : new StyleBackground(StyleKeyword.Null);
            style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            style.unityBackgroundImageTintColor = on ? Color.white : new Color(1, 1, 1, .4f);
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (hasImage) return;
            var r = contentRect;
            if (r.width < 2 || r.height < 2) return;
            float s = Mathf.Min(r.width, r.height) / 48f;
            var c = r.center;
            var p = ctx.painter2D;
            Vector2 P(float x, float y) => c + new Vector2(x, y) * s;
            void Circle(Vector2 at, float radius, Color color) { p.fillColor = color; p.BeginPath(); p.Arc(at, radius * s, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Fill(); }
            void Poly(Color color, params Vector2[] pts) { p.fillColor = color; p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.ClosePath(); p.Fill(); }
            void Ring(Vector2 at, float radius, float width, Color color) { p.strokeColor = color; p.lineWidth = width * s; p.BeginPath(); p.Arc(at, radius * s, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Stroke(); }

            switch (kind)
            {
                case Kind.Ability:
                    Circle(c, 22, UiColors.Panel);
                    switch (ability)
                    {
                        case Game.HolidayAbility.Snowball: Circle(c, 13, Color.white); Circle(P(4, -4), 4, UiColors.Hex("cfe3f1")); break;
                        case Game.HolidayAbility.Shield: Circle(c, 10, UiColors.Ice.Alpha(.35f)); Ring(c, 14, 4, UiColors.Ice); break;
                        case Game.HolidayAbility.Cookies:
                            Circle(c, 14, UiColors.Hex("d79a4e"));
                            foreach (var d in new[] { new Vector2(-5, -4), new Vector2(5, -2), new Vector2(-1, 6) }) Circle(P(d.x, d.y), 2.6f, UiColors.Hex("5a3218"));
                            break;
                        case Game.HolidayAbility.Coal:
                            Circle(P(-5, 3), 8, UiColors.Hex("26262e")); Circle(P(5, 2), 9, UiColors.Hex("1d1d24")); Circle(P(0, -5), 7, UiColors.Hex("2f2f38")); Circle(P(1, 0), 3, UiColors.Coal);
                            break;
                        case Game.HolidayAbility.ReisGift:
                            Poly(UiColors.Gold, P(-14, 9), P(14, 9), P(14, -7), P(7, 1), P(0, -12), P(-7, 1), P(-14, -7));
                            Circle(P(0, 4), 3, UiColors.Red);
                            break;
                        default:
                            // Interrogant de la caixa sorpresa.
                            p.strokeColor = UiColors.Purple; p.lineWidth = 4.5f * s; p.lineCap = LineCap.Round;
                            p.BeginPath(); p.Arc(P(0, -5), 7 * s, Angle.Degrees(180), Angle.Degrees(400)); p.LineTo(P(0, 5)); p.Stroke();
                            Circle(P(0, 12), 2.6f, UiColors.Purple);
                            break;
                    }
                    break;
                case Kind.Gift:
                    {
                        var box = on ? UiColors.Red : UiColors.Dim;
                        Poly(box, P(-15, -9), P(15, -9), P(15, 16), P(-15, 16));
                        Poly(on ? UiColors.Hex("f46571") : UiColors.Dim, P(-17, -15), P(17, -15), P(17, -7), P(-17, -7));
                        Poly(UiColors.Gold, P(-3, -15), P(3, -15), P(3, 16), P(-3, 16));
                        Circle(P(-6, -18), 5, UiColors.Gold); Circle(P(6, -18), 5, UiColors.Gold);
                        break;
                    }
                case Kind.Caganer:
                    Circle(c, 22, on ? UiColors.Hex("3b2a1c") : UiColors.Panel);
                    Circle(P(0, 6), 9, on ? UiColors.Skin : UiColors.Dim);
                    Poly(on ? UiColors.Barretina : UiColors.Dim, P(-10, 0), P(10, 0), P(7, -14), P(-3, -13));
                    Circle(P(9, -13), 4, on ? UiColors.Barretina : UiColors.Dim);
                    if (!on) { p.strokeColor = UiColors.Gold; p.lineWidth = 3 * s; p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(P(0, 3), 4.5f * s, Angle.Degrees(190), Angle.Degrees(400)); p.LineTo(P(0, 11)); p.Stroke(); Circle(P(0, 16), 1.8f, UiColors.Gold); }
                    break;
                case Kind.Star:
                    {
                        var pts = new Vector2[10];
                        for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * 2 / 10; float rr = i % 2 == 0 ? 20 : 9; pts[i] = P(Mathf.Sin(a) * rr, -Mathf.Cos(a) * rr); }
                        Poly(UiColors.Gold, pts);
                        break;
                    }
                case Kind.Left: Poly(Color.white, P(10, -15), P(10, 15), P(-13, 0)); break;
                case Kind.Right: Poly(Color.white, P(-10, -15), P(-10, 15), P(13, 0)); break;
                case Kind.Up: Poly(Color.white, P(-15, 10), P(15, 10), P(0, -13)); break;
                case Kind.Down: Poly(Color.white, P(-15, -10), P(15, -10), P(0, 13)); break;
                case Kind.Pause: Poly(Color.white, P(-11, -13), P(-3, -13), P(-3, 13), P(-11, 13)); Poly(Color.white, P(3, -13), P(11, -13), P(11, 13), P(3, 13)); break;
                case Kind.Recover:
                    p.strokeColor = Color.white; p.lineWidth = 4.5f * s; p.lineCap = LineCap.Round;
                    p.BeginPath(); p.Arc(c, 13 * s, Angle.Degrees(-60), Angle.Degrees(220)); p.Stroke();
                    Poly(Color.white, P(4, -19), P(13, -8), P(1, -6));
                    break;
                case Kind.Snowflake:
                    p.strokeColor = UiColors.Ice; p.lineWidth = 3 * s; p.lineCap = LineCap.Round;
                    for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 16; p.BeginPath(); p.MoveTo(P(-d.x, -d.y)); p.LineTo(P(d.x, d.y)); p.Stroke(); }
                    break;
            }
        }
    }

    // Minimapa del circuit amb tots els elements del mapa.
    public sealed class MiniMap : VisualElement
    {
        public Game.Race Race;
        int circuit = -1;
        Vector2[] track = Array.Empty<Vector2>();
        Rect bounds;
        readonly UiIcon landmark;
        float clock;
        Color road = UiColors.Road, outline = UiColors.Line, ring = UiColors.Ice, obstacle = UiColors.Red,
            marker = UiColors.Gold, mystery = UiColors.Purple, coalColor = UiColors.Coal, playerOutline = Color.white;
        public MiniMap()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("minimap");
            if (UiSkin.Image("icona-estrella"))
            {
                landmark = new UiIcon(UiIcon.Kind.Star);
                landmark.AddToClassList("minimap-landmark");
                Add(landmark);
            }
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                Read(e, "--minimapa-calcada", ref road);
                Read(e, "--minimapa-contorn", ref outline);
                Read(e, "--minimapa-anella", ref ring);
                Read(e, "--minimapa-obstacle", ref obstacle);
                Read(e, "--minimapa-punt", ref marker);
                Read(e, "--minimapa-caixa", ref mystery);
                Read(e, "--minimapa-carbo", ref coalColor);
                Read(e, "--minimapa-jugador", ref playerOutline);
                MarkDirtyRepaint();
            });
        }

        static void Read(CustomStyleResolvedEvent e, string key, ref Color color)
        {
            if (e.customStyle.TryGetValue(new CustomStyleProperty<Color>(key), out var value)) color = value;
        }
        public void Tick(float dt)
        {
            clock += dt;
            if (clock < .066f || Race?.Player == null || contentRect.width < 10) return;
            clock = 0;
            if (circuit != Game.SnowTrack.Circuit || track.Length == 0) Rebuild();
            if (landmark != null)
            {
                var at = MapPoint(Flat(Game.SnowTrack.PessebreCenter));
                landmark.style.left = at.x;
                landmark.style.top = at.y;
            }
            MarkDirtyRepaint();
        }
        static Vector2 Flat(SantaDrift.Engine.Vector3 p) => new Vector2(p.X, -p.Z);
        void Rebuild()
        {
            circuit = Game.SnowTrack.Circuit;
            track = Enumerable.Range(0, 121).Select(i => Flat(Game.SnowTrack.Point(i * SantaDrift.Engine.Mathf.Tau / 120))).ToArray();
            var pts = track.Concat(new[] { Flat(Game.SnowTrack.PessebreCenter) }).ToArray();
            float minX = pts.Min(v => v.x), maxX = pts.Max(v => v.x), minY = pts.Min(v => v.y), maxY = pts.Max(v => v.y);
            bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
        float MapScale
        {
            get
            {
                const float padding = 20;
                var rect = contentRect;
                return Mathf.Min((rect.width - padding) / Mathf.Max(bounds.width, 1), (rect.height - padding) / Mathf.Max(bounds.height, 1));
            }
        }
        Vector2 MapPoint(Vector2 point) => contentRect.center + (point - bounds.center) * MapScale;

        void Draw(MeshGenerationContext ctx)
        {
            if (Race?.Player == null || contentRect.width < 10) return;
            if (circuit != Game.SnowTrack.Circuit || track.Length == 0) Rebuild();
            float scale = MapScale;
            Vector2 offset = contentRect.center - bounds.center * scale;
            Vector2 M(SantaDrift.Engine.Vector3 v) => Flat(v) * scale + offset;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            void Path(float width, Color color) { p.strokeColor = color; p.lineWidth = width; p.BeginPath(); p.MoveTo(track[0] * scale + offset); for (int i = 1; i < track.Length; i++) p.LineTo(track[i] * scale + offset); p.ClosePath(); p.Stroke(); }
            void Dot(Vector2 at, float radius, Color color) { p.fillColor = color; p.BeginPath(); p.Arc(at, radius, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Fill(); }
            Path(9, outline); Path(2, road);
            foreach (var f in Race.Features)
                Dot(M(Game.SnowTrack.Point(f.Angle) + Game.SnowTrack.Side(f.Angle) * f.CurrentLane), 2.4f, f.Type == Game.TrackFeature.Kind.Ring ? ring : marker);
            foreach (var jump in Game.SnowTrack.Jumps) Dot(M(Game.SnowTrack.Point(jump.Lip)), 3.6f, obstacle);
            foreach (var box in Race.MysteryBoxes) if (box.Available) Dot(M(box.Position), 2.2f, mystery);
            foreach (var tio in Race.Tions) { Dot(M(tio.Position), 4, tio.Awake ? UiColors.Bark : UiColors.Hex("4a3a30")); if (tio.Awake) Dot(M(tio.Position) + new Vector2(0, -2), 1.6f, UiColors.Barretina); }
            foreach (var coal in Race.CoalTraps) Dot(M(coal.Position), 2.6f, coalColor);
            if (landmark == null)
            {
                var star = M(Game.SnowTrack.PessebreCenter);
                p.fillColor = marker; p.BeginPath();
                for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * 2 / 10; float rr = i % 2 == 0 ? 5.5f : 2.4f; var pt = star + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * rr; if (i == 0) p.MoveTo(pt); else p.LineTo(pt); }
                p.ClosePath(); p.Fill();
            }
            foreach (var sled in Race.Racers.OrderBy(s => s == Race.Player))
            {
                var at = M(sled.Position);
                bool me = sled == Race.Player;
                Dot(at, me ? 5.5f : 4, UiColors.Of(sled.Paint));
                if (me) { p.strokeColor = playerOutline; p.lineWidth = 1.6f; p.BeginPath(); p.Arc(at, 7.5f, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Stroke(); }
            }
        }
    }

    // Barra de càrrega del derrapatge amb tres nivells.
    public sealed class DriftBar : VisualElement
    {
        public float Charge;
        static readonly float[] Ends = { 0, Game.Sleigh.TierOneTime, Game.Sleigh.TierTwoTime, Game.Sleigh.TierThreeTime };
        readonly VisualElement[] fills = new VisualElement[3];
        public DriftBar()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("drift-bar");
            for (int i = 0; i < fills.Length; i++)
            {
                var segment = new VisualElement { pickingMode = PickingMode.Ignore };
                segment.AddToClassList("drift-segment");
                if (i < fills.Length - 1) segment.AddToClassList("drift-segment--gap");
                Add(segment);
                fills[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                fills[i].AddToClassList("drift-fill");
                fills[i].AddToClassList("drift-fill--" + (i + 1));
                fills[i].style.width = Length.Percent(0);
                segment.Add(fills[i]);
            }
        }

        public void Set(float charge)
        {
            if (Mathf.Abs(charge - Charge) < .005f) return;
            Charge = charge;
            for (int i = 0; i < fills.Length; i++)
                fills[i].style.width = Length.Percent(100 * Mathf.Clamp01((charge - Ends[i]) / (Ends[i + 1] - Ends[i])));
        }
    }
}
