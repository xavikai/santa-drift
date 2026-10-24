using Godot;
using System;
using System.Linq;

namespace SantaDrift;

public partial class Hud : Control
{
    public Race Race;
    private readonly Color _white = new("eff6ff"), _muted = new("a6bdce"), _ink = new("102434");
    private Font _font;
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; _font = ThemeDB.FallbackFont; }
    public override void _Process(double delta) => QueueRedraw();
    private void Text(string text, float x, float y, int size, Color? color = null)
        => DrawString(_font, new(x, y), text, HorizontalAlignment.Left, -1, size, color ?? _white);
    private void Center(string text, float y, int size, Color? color = null)
        => Text(text, 640 - _font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X / 2, y, size, color);
    private void Panel(float x, float y, float w, float h, float alpha = .88f)
    {
        var box = new StyleBoxFlat { BgColor = new(_ink, alpha), CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16, CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16, BorderColor = new Color("496378"), BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1 };
        DrawStyleBox(box, new(x, y, w, h));
    }
    private static string Clock(float seconds) { float value = Mathf.Abs(seconds); return $"{(seconds < 0 ? "−" : "")}{(int)value / 60:00}:{value % 60:00.00}"; }

    public override void _Draw()
    {
        if (Race?.Player == null || _font == null) return;
        if(Race.GarageOpen||Race.ModeScreen||Race.RoomOpen)return;
        var viewport = GetViewportRect().Size;
        float scale = Mathf.Min(viewport.X / 1280, viewport.Y / 720);
        DrawSetTransform((viewport - new Vector2(1280, 720) * scale) / 2, 0, Vector2.One * scale);
        Panel(26, 24, 248, 80);
        Text("SANTA DRIFT", 44, 57, 25, Art.Gold);
        Text(SnowTrack.CircuitName.ToUpper()+(Race.Online.Active?" · ONLINE":" · LOCAL"), 44, 82, 12, _muted);
        Panel(290, 24, 210, 80);
        Text("REGALS A BORD", 308, 51, 13, _muted);
        Text($"{Race.Player.Cargo}", 308, 87, 33, Art.Gold);
        Text($"−{Race.Player.Cargo} s a meta", 368, 83, 14, Art.Ice);
        Panel(522, 24, 236, 80);
        Text("VOLTA", 545, 54, 13, _muted);
        Text($"{Mathf.Min(Race.Player.CompletedLaps + 1, Race.Laps)} / {Race.Laps}", 545, 87, 29);
        Text("TEMPS", 640, 54, 13, _muted);
        Text(Clock(Race.Elapsed), 640, 83, 20);
        Panel(778,24,290,80);
        DrawCaganerBadge(800,40,Race.Player.FoundCaganer);
        Text("PESSEBRE",846,51,13,_muted);
        Text(Race.Player.FoundCaganer?$"CAGANER TROBAT! +{Race.CaganerReward}":"ON ÉS EL CAGANER?",846,76,17,Race.Player.FoundCaganer?Art.Gold:_white);
        Text(Race.Player.FoundCaganer?"Un cop per cursa":"Busca'l a la vora, prop del pessebre",846,94,11,_muted);
        Panel(1090, 24, 164, 80);
        Text($"{Race.Place}", 1110, 85, 46, Art.Gold);
        Text($"/ {Race.Racers.Count}", 1150, 82, 24);
        Text(Race.PlayerFinished ? "RESULTAT" : "EN PISTA", 1184, 54, 11, _muted);

        Panel(26, 566, 265, 128);
        Text($"{Mathf.RoundToInt(Race.Player.Speed * 3.6f)}", 46, 636, 56);
        Text("km/h", 165, 633, 17, _muted);
        int tier=Race.Player.DriftTier;
        string drift = Race.Player.Boost > 0 ? $"IMPULS {Math.Max(1,Race.Player.BoostTier)}!" : Race.Player.Drifting ? tier>0?$"NIVELL {tier} · DEIXA ANAR ESPAI":"CARREGANT DERRAPATGE" : "ESPAI  ·  DERRAPA";
        Text(drift,46,662,12,Race.Player.Drifting||Race.Player.Boost>0?Sleigh.TierColor(tier>0?tier:Math.Max(1,Race.Player.BoostTier)):_muted);
        float[] ends={0,Sleigh.TierOneTime,Sleigh.TierTwoTime,Sleigh.TierThreeTime};
        for(int i=0;i<3;i++)
        {
            float fill=Mathf.Clamp((Race.Player.DriftCharge-ends[i])/(ends[i+1]-ends[i]),0,1);
            DrawRect(new(46+i*76,675,69,5),new("304b5c"));
            DrawRect(new(46+i*76,675,69*fill,5),Sleigh.TierColor(i+1));
            Text((i+1).ToString(),76+i*76,691,10,fill>=1?Sleigh.TierColor(i+1):_muted);
        }
        if (Race.Player.Airborne || Race.Player.SurfaceName.Length > 0)
        { Panel(26, 519, 310, 36); Text(Race.Player.Airborne ? Race.Player.AirTrick ? "TRUC! · PREPARA L'ATERRATGE" : "EN L'AIRE · ESPAI PER FER UN TRUC" : Race.Player.SurfaceName, 43, 543, 14, Art.Gold); }

        // Franja inferior compacta: deixa lliure el centre de la pantalla, on hi ha el trineu.
        Panel(462, 626, 356, 68);
        DrawAbilityIcon(new(497, 660), Race.Player.Ability);
        Text(Race.Player.Ability==HolidayAbility.None?"CAIXA SORPRESA":"F · ACTIVA", 530, 648, 11, Art.Ice);
        Text(Sleigh.AbilityName(Race.Player.Ability), 530, 672, 19, Race.Player.Ability==HolidayAbility.None?_muted:Art.Gold);
        string active=string.Join(" · ",new[]{Race.Player.ShieldTime>0?$"Escut {Race.Player.ShieldTime:F1} s":"",Race.Player.CookieTime>0?$"Galetes {Race.Player.CookieTime:F1} s":""}.Where(s=>s.Length>0));
        Text(active.Length>0?active:"E · regal (−1)", 530, 688, 11, _muted);
        DrawRect(new(700, 640, 1, 42), new("365263"));
        DrawRect(new(716, 646, 26, 26), Race.Player.Cargo > 0 ? Art.Red : _muted);
        DrawRect(new(727, 646, 4, 26), Art.Gold); DrawRect(new(716, 657, 26, 4), Art.Gold);
        Text("E", 752, 666, 18, Art.Gold); Text("DISPARA", 716, 688, 10, _muted);

        Panel(1060, 486, 194, 208);
        Text(SnowTrack.CircuitName.ToUpper(), 1076, 512, 12, Art.Gold);
        Vector2 mapCenter = new(1157, 601);
        Vector2 Map(Vector3 p) => mapCenter + new Vector2(p.X, p.Z) * (.9f/SnowTrack.RouteScale);
        var points = Enumerable.Range(0, 121).Select(i => Map(SnowTrack.Point(i * Mathf.Tau / 120))).ToArray();
        DrawPolyline(points, new("54778e"), 9, true);
        DrawPolyline(points, new("a2d0df"), 2, true);
        foreach (var f in Race.Features)
            DrawCircle(Map(SnowTrack.Point(f.Angle) + SnowTrack.Side(f.Angle) * f.CurrentLane), 2.5f, f.Type == TrackFeature.Kind.Boost ? Art.Ice : Art.Gold);
        foreach (var jump in SnowTrack.Jumps) DrawCircle(Map(SnowTrack.Point(jump.Lip)), 4, Art.Red);
        foreach(var box in Race.MysteryBoxes)if(box.Available)DrawCircle(Map(box.Position),2,new("c889ff"));
        foreach(var tio in Race.Tions){DrawCircle(Map(tio.Position),4,tio.Awake?Art.Bark:new("4a3a30"));if(tio.Awake)DrawCircle(Map(tio.Position)+new Vector2(0,-2),1.6f,Art.Barretina);}
        foreach(var coal in Race.CoalTraps)DrawCircle(Map(coal.Position),2.6f,new("ff6a2b"));
        DrawStar(Map(SnowTrack.PessebreCenter),5,Art.Gold);
        foreach (var sled in Race.Racers.OrderBy(s => s.IsPlayer))
        {
            DrawCircle(Map(sled.Position), sled.IsPlayer ? 5.5f : 4, sled.Paint);
            if (sled.IsPlayer) DrawArc(Map(sled.Position), 7, 0, Mathf.Tau, 24, _white, 1.5f, true);
        }
        DrawRect(new(306, 698, 744, 22), new Color(_ink, .92f));
        Text($"WASD condueix · ESPAI derrapa/truc · E regal · F habilitat · R recupera · ESC pausa · M so {(Race.Sound.Muted?"no":$"{Mathf.RoundToInt(Race.Sound.Volume*100)}%")} · N música",315,714,11,_muted);
        if (Race.MessageTime > 0 && Race.Started && !Race.Finished)
        {
            Panel(390, 133, 500, 48, .8f);
            Center(Race.Message, 164, 20, Art.Gold);
        }
        if(!Race.Started&&Race.Online.InMatch)DrawModal("PREPARANT LA CURSA","Esperant els altres equips…",SnowTrack.CircuitName);
        else if (!Race.Started) DrawWelcome();
        else if (Race.Paused) DrawModal("PAUSA", "ESC per continuar", "El Nadal pot esperar un moment.");
        else if (Race.PlayerFinished) DrawResults();
        else if (Race.Countdown > -.7f)
        {
            string count = Race.Countdown <= 0 ? "SOM-HI!" : Mathf.CeilToInt(Race.Countdown).ToString();
            Center(count, 332, 88, Art.Gold);
            Center("PREPARA ELS REGALS", 379, 17);
        }
    }

    private void DrawWelcome()
    {
        DrawRect(new(0, 0, 1280, 720), new Color(.025f, .06f, .1f, .64f));
        Panel(333, 128, 614, 463, .96f);
        Center("BENVINGUT AL POL NORD", 176, 14, Art.Ice);
        Center("SANTA DRIFT", 243, 58, Art.Gold);
        Center("Corre, conserva la càrrega i roba regals!", 281, 21);
        DrawLine(new(385, 309), new(895, 309), new("365263"), 1);
        Text("01", 387, 345, 20, Art.Ice); Text("WASD condueix · ESPAI derrapa i impulsa", 432, 343, 16);
        Text("02", 387, 377, 20, Art.Ice); Text("Surts amb 20 regals · E en dispara un", 432, 375, 16);
        Text("03", 387, 409, 20, Art.Ice); Text("Topa amb el tió i caga 3 regals per a tothom", 432, 407, 16);
        Text("04", 387, 441, 20, Art.Ice); Text("Troba el caganer amagat prop del pessebre: +2", 432, 439, 16);
        Text("05", 387, 473, 20, Art.Ice); Text("Guanya el menor temps menys els regals", 432, 471, 16);
        DrawRect(new(385, 505, 510, 49), Art.Red);
        Center("ENTER  ·  COMENÇA LA CURSA", 537, 21);
        Center("Caixes: neu · escut · galetes · carbó · Regal dels Reis · F activa",577,14,_muted);
    }
    private void DrawStar(Vector2 c, float r, Color color)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++) { float a = i * Mathf.Tau / 10; float rr = i % 2 == 0 ? r : r * .45f; points[i] = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * rr; }
        DrawColoredPolygon(points, color);
    }
    // Icona de barretina: indica si ja has trobat el caganer.
    private void DrawCaganerBadge(float x, float y, bool found, float s = 1)
    {
        var c = new Vector2(x + 18 * s, y + 18 * s);
        DrawCircle(c, 18 * s, found ? new Color("3b2a1c") : new Color("1c3345"));
        DrawCircle(c + new Vector2(0, 5 * s), 8 * s, found ? new Color("ffd7bb") : new Color("49647a"));
        DrawColoredPolygon(new[] { c + new Vector2(-9, 0) * s, c + new Vector2(9, 0) * s, c + new Vector2(6, -13) * s, c + new Vector2(-3, -12) * s }, found ? Art.Barretina : new Color("49647a"));
        DrawCircle(c + new Vector2(8, -12) * s, 3.5f * s, found ? Art.Barretina : new Color("49647a"));
        if (!found) Text("?", c.X - 4 * s, c.Y + 10 * s, (int)(14 * s), Art.Gold);
    }
    private void DrawAbilityIcon(Vector2 c, HolidayAbility ability)
    {
        DrawCircle(c, 22, new("1c3345"));
        switch (ability)
        {
            case HolidayAbility.Snowball: DrawCircle(c, 13, Colors.White); DrawCircle(c + new Vector2(4, -4), 4, new("cfe3f1")); break;
            case HolidayAbility.Shield: DrawArc(c, 14, 0, Mathf.Tau, 28, Art.Ice, 4, true); DrawCircle(c, 9, new Color(Art.Ice, .35f)); break;
            case HolidayAbility.Cookies:
                DrawCircle(c, 14, new("d79a4e"));
                foreach (var d in new[] { new Vector2(-5, -4), new Vector2(5, -2), new Vector2(-1, 6) }) DrawCircle(c + d, 2.6f, new("5a3218"));
                break;
            case HolidayAbility.Coal:
                DrawCircle(c + new Vector2(-5, 3), 8, new("26262e")); DrawCircle(c + new Vector2(5, 2), 9, new("1d1d24")); DrawCircle(c + new Vector2(0, -5), 7, new("2f2f38"));
                DrawCircle(c + new Vector2(1, 0), 3, new("ff6a2b"));
                break;
            case HolidayAbility.ReisGift:
                DrawColoredPolygon(new[] { c + new Vector2(-14, 9), c + new Vector2(14, 9), c + new Vector2(14, -7), c + new Vector2(7, 1), c + new Vector2(0, -12), c + new Vector2(-7, 1), c + new Vector2(-14, -7) }, Art.Gold);
                DrawCircle(c + new Vector2(0, 4), 3, Art.Red);
                break;
            default: Text("?", c.X - 7, c.Y + 9, 26, new("c889ff")); break;
        }
    }
    private void DrawModal(string title, string action, string detail)
    {
        DrawRect(new(0, 0, 1280, 720), new Color(.025f, .06f, .1f, .7f));
        Panel(380, 238, 520, 245, .97f);
        Center(title, 315, 48, Art.Gold); Center(detail, 363, 19); Center(action, 434, 22, Art.Ice);
    }
    private void DrawResults()
    {
        DrawRect(new(0, 0, 1280, 720), new Color(.025f, .06f, .1f, .72f));
        Panel(235, 120, 810, 480, .98f);
        Center(Race.Provisional ? "HAS ENTREGAT ELS REGALS · RESULTATS PROVISIONALS" : "REPARTIMENT COMPLETAT", 165, 16, Art.Ice);
        Center(Race.Provisional ? "ESPERANT ELS ALTRES TRINEUS…" : Race.Place == 1 ? "BON NADAL, CAMPIÓ!" : $"POSICIÓ FINAL: {Race.Place}", 218, 32, Art.Gold);
        Center("Cada regal entregat resta 1 segon. Guanya el temps final més baix.", 253, 18);
        Text("CORREDOR", 280, 290, 13, _muted); Text("TEMPS", 540, 290, 13, _muted);
        Text("REGALS", 701, 290, 13, _muted); Text("FINAL", 855, 290, 13, Art.Ice);
        var order = Race.Standings;
        for (int i = 0; i < order.Length; i++)
        {
            var racer = order[i];
            float y = 320 + i * 29;
            if (racer == Race.Player) DrawRect(new(262, y - 22, 756, 28), new Color(Art.Gold, .12f));
            Text($"{i + 1}.  {racer.DriverName}", 280, y, 19, racer.Paint);
            if (racer.FoundCaganer) DrawCaganerBadge(500, y - 21, true, .62f);
            Text(racer.FinishTime >= 0 ? Clock(racer.FinishTime) : "En cursa", 540, y, 17, _muted);
            Text(racer.FinishTime >= 0 ? $"{racer.DeliveredGifts} (−{racer.DeliveredGifts} s)" : "—", 701, y, 16, Art.Gold);
            Text(racer.FinishTime >= 0 ? Clock(racer.AdjustedTime) : "—", 855, y, 19, Art.Ice);
        }
        Center(Race.Provisional ? "La classificació es confirmarà quan arribin tots." : Race.Online.Active?Race.Online.IsHost?"ENTER · TORNA A LA SALA":"ESPERANT L'AMFITRIÓ · ESC OPCIONS":"ENTER  ·  TORNA AL GARATGE", 559, 20, Art.Ice);
    }
}
