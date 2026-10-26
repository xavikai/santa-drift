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
        public static readonly Color Gold = Hex("ffc46b"), Ice = Hex("7fe3ff"), Red = Hex("e8603c"), White = Hex("fff6ea"), Muted = Hex("c9b49c"),
            Panel = Hex("2e2018"), Line = Hex("7a5a42"), Road = Hex("f0c89a"), Purple = Hex("c889ff"), Coal = Hex("ff3b2b"), Bark = Hex("ffb13b"),
            Barretina = Hex("7fe3ff"), Skin = Hex("ffd7bb"), Dim = Hex("6b5646");
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public static Color Of(Godot.Color c) => new Color(c.R, c.G, c.B, c.A);
        public static Color Alpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    // Icones vectorials dibuixades amb Painter2D: no cal cap imatge externa.
    public sealed class UiIcon : VisualElement
    {
        public enum Kind { Ability, Gift, Caganer, Star, Left, Right, Pause, Recover, Snowflake }
        Kind kind;
        Game.HolidayAbility ability;
        bool on = true;
        public UiIcon(Kind kind)
        {
            this.kind = kind;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            generateVisualContent += Draw;
        }
        public void Set(Game.HolidayAbility value) { if (ability == value) return; ability = value; MarkDirtyRepaint(); }
        public void Set(bool value) { if (on == value) return; on = value; MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext ctx)
        {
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
                        case Game.HolidayAbility.Snowball: // pols iònic
                            Circle(c, 12, UiColors.Ice); Ring(c, 17, 2.5f, UiColors.Ice.Alpha(.6f)); Circle(P(-3, -3), 4, Color.white); break;
                        case Game.HolidayAbility.Shield: Circle(c, 10, UiColors.Ice.Alpha(.35f)); Ring(c, 14, 4, UiColors.Ice); break;
                        case Game.HolidayAbility.Cookies: // postcombustió
                            Poly(UiColors.Hex("ff8a3d"), P(0, -17), P(10, 2), P(6, 14), P(-6, 14), P(-10, 2));
                            Poly(UiColors.Gold, P(0, -6), P(5, 5), P(3, 12), P(-3, 12), P(-5, 5));
                            break;
                        case Game.HolidayAbility.Coal: // mina
                            Circle(c, 13, UiColors.Hex("2a2c35"));
                            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Circle(P(Mathf.Cos(a) * 14, Mathf.Sin(a) * 14), 3, UiColors.Hex("ff6a2b")); }
                            Circle(c, 4, UiColors.Coal);
                            break;
                        case Game.HolidayAbility.ReisGift: // paquet de cèl·lules
                            foreach (float x in new[] { -8f, 0f, 8f }) { Poly(UiColors.Ice, P(x - 3.5f, -10), P(x + 3.5f, -10), P(x + 3.5f, 10), P(x - 3.5f, 10)); Poly(UiColors.Hex("2a2c35"), P(x - 4.5f, -13), P(x + 4.5f, -13), P(x + 4.5f, -9), P(x - 4.5f, -9)); }
                            break;
                        default:
                            // Interrogant de la caixa sorpresa.
                            p.strokeColor = UiColors.Purple; p.lineWidth = 4.5f * s; p.lineCap = LineCap.Round;
                            p.BeginPath(); p.Arc(P(0, -5), 7 * s, Angle.Degrees(180), Angle.Degrees(400)); p.LineTo(P(0, 5)); p.Stroke();
                            Circle(P(0, 12), 2.6f, UiColors.Purple);
                            break;
                    }
                    break;
                case Kind.Gift: // cèl·lula d'energia
                    {
                        var core = on ? UiColors.Ice : UiColors.Dim;
                        Poly(UiColors.Hex("2a2c35"), P(-11, -18), P(11, -18), P(11, -12), P(-11, -12));
                        Poly(core, P(-8, -12), P(8, -12), P(8, 12), P(-8, 12));
                        Poly(UiColors.Hex("2a2c35"), P(-11, 12), P(11, 12), P(11, 18), P(-11, 18));
                        Poly(UiColors.Hex("4b4f5c"), P(-1.5f, -12), P(1.5f, -12), P(1.5f, 12), P(-1.5f, 12));
                        break;
                    }
                case Kind.Caganer: // relíquia
                    Circle(c, 22, on ? UiColors.Hex("123447") : UiColors.Panel);
                    Poly(on ? UiColors.Ice : UiColors.Dim, P(0, -16), P(9, -2), P(0, 14), P(-9, -2));
                    Poly(on ? Color.white.Alpha(.7f) : UiColors.Dim, P(0, -16), P(4, -2), P(0, 14), P(-2, -2));
                    if (!on) { p.strokeColor = UiColors.Gold; p.lineWidth = 3 * s; p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(P(13, -9), 4.5f * s, Angle.Degrees(190), Angle.Degrees(400)); p.LineTo(P(13, -1)); p.Stroke(); Circle(P(13, 4), 1.8f, UiColors.Gold); }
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

    // Minimapa del circuit amb tots els elements del mapa de Godot.
    public sealed class MiniMap : VisualElement
    {
        public Game.Race Race;
        int circuit = -1;
        Vector2[] track = Array.Empty<Vector2>();
        Rect bounds;
        float clock;
        public MiniMap() { pickingMode = PickingMode.Ignore; AddToClassList("minimap"); generateVisualContent += Draw; }
        public void Tick(float dt) { clock += dt; if (clock < .066f) return; clock = 0; MarkDirtyRepaint(); }
        static Vector2 Flat(Godot.Vector3 p) => new Vector2(p.X, -p.Z);
        void Rebuild()
        {
            circuit = Game.SnowTrack.Circuit;
            track = Enumerable.Range(0, 121).Select(i => Flat(Game.SnowTrack.Point(i * Godot.Mathf.Tau / 120))).ToArray();
            var pts = track.Concat(new[] { Flat(Game.SnowTrack.PessebreCenter) }).ToArray();
            float minX = pts.Min(v => v.x), maxX = pts.Max(v => v.x), minY = pts.Min(v => v.y), maxY = pts.Max(v => v.y);
            bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
        void Draw(MeshGenerationContext ctx)
        {
            if (Race?.Player == null) return;
            if (circuit != Game.SnowTrack.Circuit || track.Length == 0) Rebuild();
            var r = contentRect;
            if (r.width < 10) return;
            float pad = 10, scale = Mathf.Min((r.width - pad * 2) / Mathf.Max(bounds.width, 1), (r.height - pad * 2) / Mathf.Max(bounds.height, 1));
            Vector2 offset = r.center - bounds.center * scale;
            Vector2 M(Godot.Vector3 v) => Flat(v) * scale + offset;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            void Path(float width, Color color) { p.strokeColor = color; p.lineWidth = width; p.BeginPath(); p.MoveTo(track[0] * scale + offset); for (int i = 1; i < track.Length; i++) p.LineTo(track[i] * scale + offset); p.ClosePath(); p.Stroke(); }
            void Dot(Vector2 at, float radius, Color color) { p.fillColor = color; p.BeginPath(); p.Arc(at, radius, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Fill(); }
            Path(9, UiColors.Line); Path(2, UiColors.Road);
            foreach (var f in Race.Features)
                Dot(M(Game.SnowTrack.Point(f.Angle) + Game.SnowTrack.Side(f.Angle) * f.CurrentLane), 2.4f, f.Type == Game.TrackFeature.Kind.Boost ? UiColors.Ice : UiColors.Gold);
            foreach (var jump in Game.SnowTrack.Jumps) Dot(M(Game.SnowTrack.Point(jump.Lip)), 3.6f, UiColors.Red);
            foreach (var box in Race.MysteryBoxes) if (box.Available) Dot(M(box.Position), 2.2f, UiColors.Purple);
            foreach (var tio in Race.Tions) { Dot(M(tio.Position), 4, tio.Awake ? UiColors.Bark : UiColors.Hex("4a3a30")); if (tio.Awake) Dot(M(tio.Position) + new Vector2(0, -2), 1.6f, UiColors.Barretina); }
            foreach (var coal in Race.CoalTraps) Dot(M(coal.Position), 2.6f, UiColors.Coal);
            // Estrella del pessebre.
            var star = M(Game.SnowTrack.PessebreCenter);
            p.fillColor = UiColors.Gold; p.BeginPath();
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * 2 / 10; float rr = i % 2 == 0 ? 5.5f : 2.4f; var pt = star + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * rr; if (i == 0) p.MoveTo(pt); else p.LineTo(pt); }
            p.ClosePath(); p.Fill();
            foreach (var sled in Race.Racers.OrderBy(s => s == Race.Player))
            {
                var at = M(sled.Position);
                bool me = sled == Race.Player;
                Dot(at, me ? 5.5f : 4, UiColors.Of(sled.Paint));
                if (me) { p.strokeColor = Color.white; p.lineWidth = 1.6f; p.BeginPath(); p.Arc(at, 7.5f, Angle.Degrees(0), Angle.Degrees(360)); p.ClosePath(); p.Stroke(); }
            }
        }
    }

    // Barra de càrrega del derrapatge amb tres nivells.
    public sealed class DriftBar : VisualElement
    {
        public float Charge;
        static readonly float[] Ends = { 0, Game.Sleigh.TierOneTime, Game.Sleigh.TierTwoTime, Game.Sleigh.TierThreeTime };
        public DriftBar() { pickingMode = PickingMode.Ignore; AddToClassList("drift-bar"); generateVisualContent += Draw; }
        public void Set(float charge) { if (Mathf.Abs(charge - Charge) < .005f) return; Charge = charge; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect; var p = ctx.painter2D;
            float gap = 6, w = (r.width - gap * 2) / 3, h = r.height;
            for (int i = 0; i < 3; i++)
            {
                float fill = Mathf.Clamp01((Charge - Ends[i]) / (Ends[i + 1] - Ends[i]));
                float x = r.x + i * (w + gap);
                Rect(p, x, r.y, w, h, UiColors.Hex("4a3526"));
                if (fill > 0) Rect(p, x, r.y, w * fill, h, UiColors.Of(Game.Sleigh.TierColor(i + 1)));
            }
        }
        static void Rect(Painter2D p, float x, float y, float w, float h, Color c)
        {
            float rad = Mathf.Min(h / 2, w / 2);
            p.fillColor = c; p.BeginPath();
            p.MoveTo(new Vector2(x + rad, y)); p.LineTo(new Vector2(x + w - rad, y)); p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + rad), rad);
            p.LineTo(new Vector2(x + w, y + h - rad)); p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - rad, y + h), rad);
            p.LineTo(new Vector2(x + rad, y + h)); p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - rad), rad);
            p.LineTo(new Vector2(x, y + rad)); p.ArcTo(new Vector2(x, y), new Vector2(x + rad, y), rad);
            p.ClosePath(); p.Fill();
        }
    }
}
