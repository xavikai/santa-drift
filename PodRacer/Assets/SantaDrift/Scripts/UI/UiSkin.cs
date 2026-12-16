// Interfície personalitzable amb imatges fetes amb Photoshop (carpeta Assets/ALUMNAT/UI).
// Cada peça és un PNG amb un nom fix. Si una peça no hi és, es manté l'aspecte original.
// Els botons poden tenir estats: -hover (ratolí a sobre), -premut i -desactivat.
using System;
using System.Collections.Generic;
using System.Linq;
using SantaDrift.Alumnat;
using UnityEngine;
using UnityEngine.UIElements;
using Game = SantaDrift;

namespace SantaDrift.UnityDemo
{
    public static class UiSkin
    {
        public enum Fit { Slice, Stretch, Cover, Contain }
        public sealed class Piece
        {
            public string File, Where, Group, Note;
            public int Width, Height, Slice;
            public string[] States = new string[0];
            public Fit Fit = Fit.Slice;
            public bool HideContent;                    // amaga el text o la icona de dins (la imatge ja el porta)
            public Func<VisualElement, bool> Match;
            public Func<VisualElement, string> Variant; // estat segons les classes que posa el joc (seleccionat, actiu...)
        }

        static bool Has(VisualElement e, string c) => e.ClassListContains(c);
        static bool IsBtn(VisualElement e) => e is Button && Has(e, "btn");
        static string Text(VisualElement e) => (e as TextElement)?.text ?? "";
        static readonly string[] ButtonStates = { "hover", "premut", "desactivat" };

        // Mides en píxels de la imatge (el doble de la mida a pantalla de referència, perquè es vegi nítid).
        public static readonly Piece[] Pieces = {
            new() { File = "fons-menu", Group = "Menús", Where = "Fons de les pantalles de menú, garatge i sala", Width = 2560, Height = 1440, Fit = Fit.Cover, Match = e => Has(e, "screen") },
            new() { File = "logo", Group = "Menús", Where = "Títol SANTA DRIFT del menú principal", Width = 1400, Height = 360, Fit = Fit.Contain, HideContent = true, Match = e => Has(e, "title--hero"), Note = "Mida màxima; es manté la proporció" },
            new() { File = "panell-resultats", Group = "Pantalla final", Where = "Finestra de resultats del final de la cursa", Width = 512, Height = 384, Slice = 48, Match = e => Has(e, "results"), Note = "Si no hi és, es fa servir panell.png" },
            new() { File = "fila-resultat", Group = "Pantalla final", Where = "Fila de cada corredor a la taula de resultats", Width = 400, Height = 62, Slice = 18, States = new[] { "jo" }, Match = e => Has(e, "res-row") && !Has(e, "res-head"), Variant = e => Has(e, "res-row--me") ? "jo" : null, Note = "fila-resultat-jo.png és la fila del jugador" },
            new() { File = "panell-pausa", Group = "Menús", Where = "Finestra de pausa", Width = 512, Height = 384, Slice = 48, Match = e => Has(e, "modal--pause") },
            new() { File = "panell", Group = "Menús", Where = "Targetes del menú, finestres de pausa i resultats", Width = 512, Height = 384, Slice = 48, Match = e => Has(e, "card") || Has(e, "modal") },
            new() { File = "boto-principal", Group = "Botons", Where = "Botons importants (JUGAR, A LA GRAELLA!...)", Width = 360, Height = 108, Slice = 36, States = ButtonStates, Match = e => IsBtn(e) && Has(e, "btn--primary") },
            new() { File = "boto-secundari", Group = "Botons", Where = "Botons secundaris (MENÚ, SURT...)", Width = 360, Height = 108, Slice = 36, States = ButtonStates, Match = e => IsBtn(e) && Has(e, "btn--ghost") },
            new() { File = "boto-fletxa-esquerra", Group = "Botons", Where = "Fletxa ‹ dels selectors", Width = 96, Height = 92, Fit = Fit.Stretch, HideContent = true, States = ButtonStates, Match = e => IsBtn(e) && Has(e, "btn--arrow") && Text(e) == "‹" },
            new() { File = "boto-fletxa-dreta", Group = "Botons", Where = "Fletxa › dels selectors", Width = 96, Height = 92, Fit = Fit.Stretch, HideContent = true, States = ButtonStates, Match = e => IsBtn(e) && Has(e, "btn--arrow") && Text(e) == "›" },
            new() { File = "boto", Group = "Botons", Where = "La resta de botons", Width = 360, Height = 108, Slice = 36, States = ButtonStates, Match = e => IsBtn(e) && !Has(e, "btn--arrow") },
            new() { File = "boto-rodo", Group = "Botons", Where = "Botó rodó de pausa (cantonada)", Width = 112, Height = 112, Fit = Fit.Stretch, HideContent = true, States = ButtonStates, Match = e => e is Button && Has(e, "round") },
            new() { File = "xip", Group = "Botons", Where = "Interruptors petits del menú (SO, CONTROLS...)", Width = 240, Height = 80, Slice = 38, States = new[] { "hover", "actiu" }, Match = e => e is Button && Has(e, "chip"), Variant = e => Has(e, "chip--on") ? "actiu" : null },
            new() { File = "opcio", Group = "Garatge", Where = "Files d'opcions del garatge", Width = 640, Height = 112, Slice = 32, States = new[] { "seleccionada" }, Match = e => Has(e, "option"), Variant = e => Has(e, "option--selected") ? "seleccionada" : null },
            new() { File = "placa", Group = "Sala online", Where = "Places dels jugadors a la sala online", Width = 600, Height = 112, Slice = 32, States = new[] { "jo" }, Match = e => Has(e, "slot"), Variant = e => Has(e, "slot--me") ? "jo" : null },
            new() { File = "panell-hud", Group = "HUD", Where = "Requadres del HUD durant la cursa", Width = 320, Height = 152, Slice = 34, Match = e => Has(e, "hud-card") },
            new() { File = "resistencia-vol-fons", Group = "HUD", Where = "Fons de la barra de resistència de vol", Width = 448, Height = 12, Fit = Fit.Stretch, Match = e => Has(e, "flight-bar"), Note = "Dissenya un carril que es distingeixi de la càrrega i del fons del marcador." },
            new() { File = "resistencia-vol-carrega", Group = "HUD", Where = "Càrrega de la barra de resistència de vol", Width = 448, Height = 12, Fit = Fit.Stretch, States = new[] { "recarregant" }, Match = e => Has(e, "flight-fill"), Variant = e => Has(e, "flight-fill--exhausted") ? "recarregant" : null, Note = "El joc n’ajusta l’amplada segons la càrrega. Fes-la llegible a 5 px d’alçada i sense text. El sufix -recarregant és l’estat després d’esgotar-la." },
            new() { File = "logo-hud", Group = "HUD", Where = "Nom del joc a dalt a l'esquerra del HUD", Width = 360, Height = 80, Fit = Fit.Contain, HideContent = true, Match = e => Has(e, "hud-brand") },
            new() { File = "avis", Group = "HUD", Where = "Fons del resum de puntuació al menú d’opcions", Width = 400, Height = 88, Slice = 30, Match = e => Has(e, "rules-summary") },
            new() { File = "tactil-gas", Group = "Controls tàctils", Where = "Botó GAS", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--gas"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-fre", Group = "Controls tàctils", Where = "Botó FRENA", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--brake"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-derrapa", Group = "Controls tàctils", Where = "Botó DERRAPA", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--drift"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-regal", Group = "Controls tàctils", Where = "Botó per llançar regals (el recompte es mostra damunt del PNG)", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--gift"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-habilitat", Group = "Controls tàctils", Where = "Botó d'habilitat (la icona de l'habilitat es manté)", Width = 256, Height = 256, Fit = Fit.Stretch, States = new[] { "premut" }, Match = e => Has(e, "tbtn--ability"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-recupera", Group = "Controls tàctils", Where = "Botó per tornar a la pista", Width = 128, Height = 128, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--recover"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-esquerra", Group = "Controls tàctils", Where = "Gir a l'esquerra (si no es juga inclinant el mòbil)", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--left"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-dreta", Group = "Controls tàctils", Where = "Gir a la dreta (si no es juga inclinant el mòbil)", Width = 256, Height = 256, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "tbtn--right"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
            new() { File = "tactil-alcada", Group = "Controls tàctils", Where = "Barra d'alçada del vol (el carril)", Width = 160, Height = 560, Fit = Fit.Stretch, Match = e => Has(e, "alt-slider"), Note = "Alt i estret: el joc l'estira a la mida de la barra" },
            new() { File = "tactil-alcada-boto", Group = "Controls tàctils", Where = "Mànec de la barra d'alçada (el que es llisca)", Width = 160, Height = 96, Fit = Fit.Stretch, HideContent = true, States = new[] { "premut" }, Match = e => Has(e, "alt-thumb"), Variant = e => Has(e, "tbtn--down") ? "premut" : null },
        };

        // Icones (substitueixen les icones dibuixades pel joc). 96x96 px.
        public static readonly (string file, string where)[] Icons = {
            ("icona-regal", "Regals (HUD i botó de llançar)"), ("icona-caganer", "Caganer trobat (resultats)"), ("icona-estrella", "Estrella dels resultats"),
            ("icona-pausa", "Botó de pausa"), ("icona-recupera", "Tornar a la pista"), ("icona-esquerra", "Fletxa de gir esquerra"), ("icona-dreta", "Fletxa de gir dreta"), ("icona-amunt", "Fletxa del mànec de la barra d'alçada"), ("icona-avall", "Fletxa avall"),
            ("icona-floc", "Floc de neu"), ("icona-habilitat-buida", "Sense habilitat"), ("icona-habilitat-bola", "Habilitat: bola de neu"),
            ("icona-habilitat-escut", "Habilitat: escut"), ("icona-habilitat-galetes", "Habilitat: galetes (turbo)"), ("icona-habilitat-carbo", "Habilitat: carbó"),
            ("icona-habilitat-reis", "Habilitat: regal dels Reis"),
        };
        public static readonly string[] Countdown = { "compte-3", "compte-2", "compte-1", "compte-som-hi" };

        public static Texture2D Image(string key) => Models.Catalog ? Models.Catalog.Image(key) : null;
        public static bool Any => Models.Catalog && Models.Catalog.images.Count > 0;

        sealed class Skinned
        {
            public VisualElement Element; public Piece Piece; public bool Hover, Pressed; public string Shown;
        }
        static readonly List<Skinned> skinned = new();
        static Label countdownLabel; static string countdownShown;

        public static void Apply(VisualElement root, Label countdown)
        {
            skinned.Clear(); countdownLabel = countdown; countdownShown = null;
            var font = Models.Catalog ? Models.Catalog.titleFont : null;
            if (font)
                foreach (var title in root.Query<Label>().ToList().Where(e => Has(e, "title") || Has(e, "hud-v") || Has(e, "mode-title")))
                    title.style.unityFontDefinition = FontDefinition.FromFont(font);
            if (!Any) return;
            var done = new HashSet<VisualElement>();
            var elements = root.Query<VisualElement>().ToList();
            foreach (var piece in Pieces)
            {
                if (!Image(piece.File)) continue;
                foreach (var e in elements)
                {
                    if (done.Contains(e) || !piece.Match(e)) continue;
                    done.Add(e);
                    var s = new Skinned { Element = e, Piece = piece };
                    Prepare(s);
                    skinned.Add(s);
                }
            }
        }

        static void Prepare(Skinned s)
        {
            var e = s.Element; var st = e.style; var p = s.Piece;
            st.backgroundColor = Color.clear;
            if (p.File == "tactil-derrapa")
                st.borderTopColor = st.borderBottomColor = st.borderLeftColor = st.borderRightColor = Color.clear;
            else
                st.borderTopWidth = st.borderBottomWidth = st.borderLeftWidth = st.borderRightWidth = 0;
            if (p.Fit == Fit.Slice)
            {
                st.unitySliceLeft = st.unitySliceRight = st.unitySliceTop = st.unitySliceBottom = p.Slice;
                st.unitySliceScale = .5f;
            }
            else if (p.Fit == Fit.Cover) st.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            else if (p.Fit == Fit.Contain) st.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            else st.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            if (p.File == "logo")
            {
                var img = Image("logo");
                st.width = 700; st.height = Mathf.Clamp(700f * img.height / Mathf.Max(1, img.width), 80, 360); st.alignSelf = Align.Center;
            }
            if (p.HideContent)
            {
                if (e is TextElement t) { st.color = Color.clear; t.style.textShadow = new TextShadow(); }
                foreach (var child in e.Children())
                    if (!child.ClassListContains("tbtn-count")) child.style.visibility = Visibility.Hidden;
            }
            e.RegisterCallback<PointerEnterEvent>(_ => s.Hover = true);
            e.RegisterCallback<PointerLeaveEvent>(_ => { s.Hover = false; s.Pressed = false; });
            e.RegisterCallback<PointerDownEvent>(_ => s.Pressed = true, TrickleDown.TrickleDown);
            e.RegisterCallback<PointerUpEvent>(_ => s.Pressed = false, TrickleDown.TrickleDown);
            e.RegisterCallback<PointerCancelEvent>(_ => s.Pressed = false, TrickleDown.TrickleDown);
            Refresh(s);
        }

        static string Pick(Skinned s)
        {
            var p = s.Piece; var e = s.Element;
            string state = p.Variant?.Invoke(e);
            if (state == null)
            {
                if (!e.enabledInHierarchy && p.States.Contains("desactivat")) state = "desactivat";
                else if (s.Pressed && p.States.Contains("premut")) state = "premut";
                else if (s.Hover && p.States.Contains("hover")) state = "hover";
            }
            // Si l'alumne no ha fet aquell estat, es fa servir la imatge normal.
            return state != null && Image(p.File + "-" + state) ? p.File + "-" + state : p.File;
        }

        static void Refresh(Skinned s)
        {
            string key = Pick(s);
            bool disabledLook = !s.Element.enabledInHierarchy && key == s.Piece.File && s.Piece.States.Contains("desactivat");
            string shown = key + (disabledLook ? "*" : "");
            if (shown == s.Shown) return;
            s.Shown = shown;
            s.Element.style.backgroundImage = new StyleBackground(Image(key));
            s.Element.style.unityBackgroundImageTintColor = disabledLook ? new Color(1, 1, 1, .45f) : Color.white;
        }

        // Cada fotograma: estats dels botons i números del compte enrere.
        public static void Tick()
        {
            foreach (var s in skinned) if (s.Element.panel != null) Refresh(s);
            if (countdownLabel == null || !Any) return;
            string text = countdownLabel.text, key = text == "3" ? Countdown[0] : text == "2" ? Countdown[1] : text == "1" ? Countdown[2] : Countdown[3];
            if (key == countdownShown) return;
            countdownShown = key;
            var img = Image(key);
            var st = countdownLabel.style;
            if (img)
            {
                st.backgroundImage = new StyleBackground(img); st.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                st.width = 360; st.height = 270; st.color = Color.clear; st.textShadow = new TextShadow();
            }
            else
            {
                st.backgroundImage = StyleKeyword.Null; st.width = StyleKeyword.Null; st.height = StyleKeyword.Null; st.color = StyleKeyword.Null; st.textShadow = StyleKeyword.Null;
            }
        }

        // Icona feta per l'alumnat per a una icona del joc (null si no n'hi ha).
        public static Texture2D Icon(UiIcon.Kind kind, Game.HolidayAbility ability)
        {
            if (!Any) return null;
            string key = kind switch
            {
                UiIcon.Kind.Gift => "icona-regal", UiIcon.Kind.Caganer => "icona-caganer", UiIcon.Kind.Star => "icona-estrella",
                UiIcon.Kind.Pause => "icona-pausa", UiIcon.Kind.Recover => "icona-recupera", UiIcon.Kind.Left => "icona-esquerra",
                UiIcon.Kind.Right => "icona-dreta", UiIcon.Kind.Snowflake => "icona-floc",
                UiIcon.Kind.Up => "icona-amunt", UiIcon.Kind.Down => "icona-avall",
                _ => ability switch
                {
                    Game.HolidayAbility.Snowball => "icona-habilitat-bola", Game.HolidayAbility.Shield => "icona-habilitat-escut",
                    Game.HolidayAbility.Cookies => "icona-habilitat-galetes", Game.HolidayAbility.Coal => "icona-habilitat-carbo",
                    Game.HolidayAbility.ReisGift => "icona-habilitat-reis", _ => "icona-habilitat-buida"
                }
            };
            return Image(key);
        }
    }
}
