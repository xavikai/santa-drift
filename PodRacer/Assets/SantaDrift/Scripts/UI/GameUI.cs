using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Game = SantaDrift;
using Key = SantaDrift.Engine.Key;

namespace SantaDrift.UnityDemo
{
    // Tota la interfície del joc amb UI Toolkit: menú, sala online, garatge, HUD, pausa, resultats i controls tàctils.
    public sealed class GameUI : MonoBehaviour
    {
        static readonly Vector2Int DesktopReference = new Vector2Int(1280, 720), TouchReference = new Vector2Int(960, 540);
        static readonly string[] OptionTitles = { "PERSONATGE", "TRINEU", "ANIMAL" };
        static readonly Key[] KeyboardKeys = (Key[])Enum.GetValues(typeof(Key));

        FullRaceBootstrap boot;
        Game.Race R => boot.Race;
        PanelSettings settings;
        VisualElement root;
        Font titleFont;
        public bool TouchMode { get; private set; }
        bool forcedTouch, forcedKeyboard;

        VisualElement menu, options, room, garage, hud, pauseDim, onlineDim, resultsDim, touchLayer;
        UiLayout layout;

        // Menú
        bool optionsOpen;
        int localCircuit;
        Label localCircuitValue;
        readonly List<(Button button, Func<string> text, Func<bool> on)> chips = new();

        // Sala
        Label roomTitle, roomSub, connectStatus, lobbyStatus, shareFeedback;
        VisualElement connectView, lobbyView;
        TextField nameField, codeField;
        Button shareButton, createButton, joinButton, leaveButton, customizeButton, readyButton, startButton;
        readonly VisualElement[] slots = new VisualElement[Game.Race.MaxRacers];
        readonly Label[] slotNames = new Label[Game.Race.MaxRacers], slotDetails = new Label[Game.Race.MaxRacers];
        float shareFeedbackTime;

        // Garatge
        VisualElement preview;
        Label caption;
        Button garageStart, garageStartTop;
        readonly VisualElement[] optionRows = new VisualElement[OptionTitles.Length];
        readonly Label[] optionValues = new Label[OptionTitles.Length];
        bool dragging; int dragPointer = -1; float dragX;
        Texture previewTexture;

        // HUD
        Label circuitLabel, cargoValue, cargoSub, lapValue, timeValue, caganerText, caganerSub, placeValue, placeTotal, placeState;
        Label speedValue, driftText, surfaceLabel, abilityKicker, abilityName, abilityEffects, hintLabel, toastLabel, countdownLabel, countdownSub, mapTitle;
        VisualElement toast, countdown, flightFill;
        Label flightLabel;
        UiIcon caganerIcon, abilityIcon, giftIcon;
        MiniMap minimap;
        DriftBar driftBar;

        // Resultats
        Label resultsKicker, resultsTitle, resultsNote;
        readonly VisualElement[] resultRows = new VisualElement[Game.Race.MaxRacers];
        readonly Label[] resName = new Label[Game.Race.MaxRacers], resTime = new Label[Game.Race.MaxRacers], resGifts = new Label[Game.Race.MaxRacers], resFinal = new Label[Game.Race.MaxRacers];
        readonly UiIcon[] resBadge = new UiIcon[Game.Race.MaxRacers];
        Button resultsLeft, resultsRight;

        // Controls tàctils
        sealed class TouchButton
        {
            public VisualElement Element; public Key? Hold; public Action Press; public bool Down, WasDown;
        }
        readonly List<TouchButton> touchButtons = new();
        TouchButton brakeButton, driftButton, gasButton, leftButton, rightButton, giftButton, abilityButton, recoverButton;
        // Barra d'alçada: on deixes el mànec és l'alçada a què vola el trineu (es queda on la deixes).
        VisualElement altSlider, altFill, altThumb;
        float altitudeLevel; const float AltThumb = 44;
        Label giftCount, driftLabel, driftSub;
        UiIcon touchAbility, touchGift;
        VisualElement abilityTouch, tiltMeter, tiltKnob;

        // Volant per inclinació
        static readonly float[] TiltRange = { 30f, 22f, 15f };
        static readonly string[] TiltNames = { "BAIXA", "MITJANA", "ALTA" };
        const float TiltDeadZone = 2.5f;
        bool tiltControls = true, tiltFailed;
        int tiltSensitivity = 1;
        float tiltCenter, tiltWait, steerShown;

        public void Bind(FullRaceBootstrap owner)
        {
            boot = owner;
            var catalog = SantaDrift.Alumnat.Models.Catalog;
            titleFont = catalog && catalog.titleFont ? catalog.titleFont : Resources.Load<Font>("UI/Fonts/LilitaOne-Regular");
            var body = catalog && catalog.bodyFont ? catalog.bodyFont : Resources.Load<Font>("UI/Fonts/AtkinsonHyperlegible-Bold");
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Santa Drift UI";
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/SantaDriftTheme");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.screenMatchMode = PanelScreenMatchMode.Expand;
            settings.referenceResolution = DesktopReference;
            settings.clearColor = false;
            settings.sortingOrder = 10;
            var host = new GameObject("Santa Drift UI");
            host.SetActive(false);
            host.transform.SetParent(transform, false);
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;
            host.SetActive(true);
            root = document.rootVisualElement;
            root.AddToClassList("sd");
            var sheet = catalog && catalog.uiStyle ? catalog.uiStyle : Resources.Load<StyleSheet>("UI/SantaDrift");
            if (sheet) root.styleSheets.Add(sheet);
            if (body) root.style.unityFontDefinition = FontDefinition.FromFont(body);
            root.pickingMode = PickingMode.Ignore;

            BuildHud();
            BuildTouch();
            BuildMenu();
            BuildOptions();
            BuildRoom();
            BuildGarage();
            BuildModals();
            // Peces de la interfície dissenyades per l'alumnat (Assets/ALUMNAT/UI).
            UiSkin.Apply(root, countdownLabel);
            layout = new UiLayout(root, catalog ? catalog.uiLayout : null);
            layout.Register("menu", menu);
            layout.Register("options", options);
            layout.Register("room", room);
            layout.Register("garage", garage);
            layout.Register("hud", hud);
            layout.Register("pause", pauseDim);
            layout.Register("online", onlineDim);
            layout.Register("results", resultsDim);
            layout.Register("touch", touchLayer);

            forcedTouch = WebPlatform.UrlFlag("touch");
            forcedKeyboard = WebPlatform.UrlFlag("keyboard");
            tiltControls = PlayerPrefs.GetInt("sd.tilt", 1) == 1 && !WebPlatform.UrlFlag("buttons");
            tiltSensitivity = Mathf.Clamp(PlayerPrefs.GetInt("sd.tiltSensitivity", 1), 0, 2);
            tiltCenter = PlayerPrefs.GetFloat("sd.tiltCenter", 0);
            WebPlatform.InitMobile();
            SetTouch(WebPlatform.IsTouchDevice);
            ApplyTouchLayout();

            string invited = WebPlatform.UrlValue("sala").Trim().ToUpperInvariant();
            if (invited.Length > 0 && R.ModeScreen)
            {
                codeField.value = invited.Length > 6 ? invited.Substring(0, 6) : invited;
                R.ModeScreen = false; R.RoomOpen = true;
            }
        }

        void OnDestroy()
        {
            SantaDrift.Engine.Input.Virtual.Clear();
            SantaDrift.Engine.Input.VirtualSteer = 0;
            if (settings) Destroy(settings);
        }

        // ---------- Construcció ----------
        static T Add<T>(VisualElement parent, T element, string classes) where T : VisualElement
        {
            if (!string.IsNullOrEmpty(classes)) foreach (var c in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) element.AddToClassList(c);
            parent?.Add(element);
            return element;
        }
        static VisualElement Box(VisualElement parent, string classes) { var e = Add(parent, new VisualElement(), classes); e.pickingMode = PickingMode.Ignore; return e; }
        static Label Txt(VisualElement parent, string text, string classes) { var l = Add(parent, new Label(text), classes); l.pickingMode = PickingMode.Ignore; return l; }
        Label Title(VisualElement parent, string text, string classes = "title") { var l = Txt(parent, text, classes); if (titleFont) l.style.unityFontDefinition = FontDefinition.FromFont(titleFont); return l; }
        static Button Btn(VisualElement parent, string text, Action click, string classes = "btn")
        {
            var b = Add(parent, new Button(click) { text = text, name = text }, classes);
            b.focusable = false;
            return b;
        }
        Button Chip(VisualElement parent, string id, Func<string> text, Func<bool> on, Action click)
        {
            var b = Btn(parent, text(), click, "chip");
            b.name = id;
            chips.Add((b, text, on));
            return b;
        }
        TextField Field(VisualElement parent, string value, int max, string promptTitle)
        {
            var field = Add(parent, new TextField { maxLength = max, value = value }, "field");
            field.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!TouchMode || !WebPlatform.IsBrowser) return;
                string answer = WebPlatform.Prompt(promptTitle, field.value);
                if (answer == null) return;
                answer = answer.Trim();
                field.value = answer.Length > max ? answer.Substring(0, max) : answer;
                field.Blur();
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            return field;
        }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        static void Set(Label l, string text) { if (l.text != text) l.text = text; }
        static void Set(Button b, string text) { if (b.text != text) b.text = text; }
        static void Tint(Label l, Color c) { if (l.style.color != c) l.style.color = c; }
        static string Clock(float seconds) { float v = Mathf.Abs(seconds); return $"{(seconds < 0 ? "−" : "")}{(int)v / 60:00}:{v % 60:00.00}"; }
        void Press(Key key) => boot.Press(key);

        void BuildMenu()
        {
            menu = Box(root, "screen");
            var hero = Box(menu, "menu-hero");
            Txt(hero, "EDICIÓ RACER · ELS RENS VOLEN", "kicker center");
            Title(hero, "SANTA DRIFT", "title title--hero center");
            Txt(hero, "Agafa velocitat i puja amb W: els rens s'enlairen. Derrapatges, regals i tot el Nadal català.", "lead center");
            var actions = Box(menu, "menu-actions");
            OptionRow(actions, "CIRCUIT LOCAL", () => ChangeLocalCircuit(-1), () => ChangeLocalCircuit(1), out localCircuitValue)
                .AddToClassList("local-circuit");
            localCircuit = Game.SnowTrack.Circuit;
            Set(localCircuitValue, Game.SnowTrack.CircuitName);
            Btn(actions, "Partida Local", () => { R.ChooseLocal(localCircuit); boot.BatchWorld(); }, "btn btn--primary");
            Btn(actions, "Partida online", () => { R.ModeScreen = false; R.RoomOpen = true; }, "btn btn--primary");
            Btn(actions, "Opcions", () => optionsOpen = true, "btn");
        }

        void BuildOptions()
        {
            options = Box(root, "screen options-screen");
            var panel = Box(options, "modal");
            Title(panel, "OPCIONS", "title title--small");
            var footer = Box(panel, "menu-footer");
            AddSoundChips(footer);
            var controls = Box(panel, "menu-footer touch-only");
            controls.style.marginTop = 8;
            AddControlChips(controls, false);
            if (WebPlatform.CanToggleFullscreen) Chip(footer, "fullscreen", () => "PANTALLA COMPLETA", () => false, WebPlatform.ToggleFullscreen);
            else if (WebPlatform.IsBrowser && !WebPlatform.IsStandalone)
            {
                var tip = Txt(panel, "A l'iPhone, per jugar a pantalla completa: Comparteix › Afegeix a la pantalla d'inici.", "small muted center touch-only");
                tip.style.marginTop = 8;
            }
            Btn(panel, "TORNA AL MENÚ", () => optionsOpen = false, "btn btn--ghost");
        }

        void AddControlChips(VisualElement parent, bool racing)
        {
            Chip(parent, "control-mode", () => tiltControls ? "CONTROLS: INCLINA EL MÒBIL" : "CONTROLS: BOTONS", () => tiltControls, () => SetTiltControls(!tiltControls, true)).AddToClassList("touch-only");
            Chip(parent, "steering-sensitivity", () => $"SENSIBILITAT: {TiltNames[tiltSensitivity]}", () => false, () =>
            {
                tiltSensitivity = (tiltSensitivity + 1) % TiltNames.Length;
                PlayerPrefs.SetInt("sd.tiltSensitivity", tiltSensitivity); PlayerPrefs.Save();
            }).AddToClassList("touch-only");
            if (racing) Chip(parent, "center-steering", () => "CENTRA EL VOLANT", () => false, CenterTilt).AddToClassList("touch-only");
        }

        void SetTiltControls(bool on, bool save)
        {
            tiltControls = on;
            if (on) { tiltFailed = false; tiltWait = 0; }
            if (save) { PlayerPrefs.SetInt("sd.tilt", on ? 1 : 0); PlayerPrefs.Save(); }
            ApplyTouchLayout();
        }

        void CenterTilt()
        {
            var t = WebPlatform.Tilt;
            if (!t.HasValue) { R.Toast("ENCARA NO ES LLEGEIX LA INCLINACIÓ", 1.5f); return; }
            tiltCenter = t.Value;
            PlayerPrefs.SetFloat("sd.tiltCenter", tiltCenter); PlayerPrefs.Save();
            R.Toast("VOLANT CENTRAT", 1.2f);
        }

        void AddSoundChips(VisualElement parent)
        {
            Chip(parent, "sound", () => R.Sound.Muted ? "SO: NO" : $"SO: {Mathf.RoundToInt(R.Sound.Volume * 100)}%", () => !R.Sound.Muted, () => R.Sound.ToggleMute());
            Chip(parent, "music", () => R.Sound.MusicEnabled ? "MÚSICA: SÍ" : "MÚSICA: NO", () => R.Sound.MusicEnabled, () => R.Sound.ToggleMusic());
            Chip(parent, "volume-down", () => "VOLUM −", () => false, () => R.Sound.ChangeVolume(-.1f));
            Chip(parent, "volume-up", () => "VOLUM +", () => false, () => R.Sound.ChangeVolume(.1f));
        }

        void BuildRoom()
        {
            room = Box(root, "screen");
            var head = Box(room, "room-header");
            var titles = Box(head, "col grow");
            Txt(titles, "SANTA DRIFT · ONLINE", "kicker");
            roomTitle = Title(titles, "SALA ONLINE", "title title--small");
            roomSub = Txt(titles, "", "lead");
            var shareBox = Box(head, "col");
            shareBox.style.alignItems = Align.FlexEnd;
            shareButton = Btn(shareBox, "COMPARTEIX EL CODI", ShareCode, "btn btn--ghost btn--small");
            shareFeedback = Txt(shareBox, "", "small ice");

            connectView = Box(room, "room-body");
            var card = Box(connectView, "card connect-card");
            Txt(card, "EL TEU NOM", "field-label");
            nameField = Field(card, PlayerPrefs.GetString("SantaDrift.name", "Noel"), 20, "El teu nom");
            createButton = Btn(card, "CREA UNA SALA", CreateRoom, "btn btn--primary");
            createButton.style.marginTop = 10;
            var or = Txt(card, "O ENTRA AMB EL CODI QUE T'HAN PASSAT", "field-label");
            or.style.marginTop = 18;
            var codeRow = Box(card, "row");
            codeField = Field(codeRow, "", 6, "Codi de la sala (6 lletres o números)");
            codeField.AddToClassList("grow");
            codeField.RegisterValueChangedCallback(e => { var up = (e.newValue ?? "").ToUpperInvariant(); if (up != e.newValue) codeField.SetValueWithoutNotify(up); });
            joinButton = Btn(codeRow, "ENTRA", JoinRoom, "btn");
            joinButton.style.marginLeft = 10; joinButton.style.width = 150;
            connectStatus = Txt(card, "", "status");

            lobbyView = Box(room, "col grow");
            var grid = Box(lobbyView, "slots");
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = Box(grid, "slot");
                Title(slots[i], (i + 1).ToString(), "slot-number");
                var info = Box(slots[i], "col grow");
                slotNames[i] = Txt(info, "", "slot-name");
                slotDetails[i] = Txt(info, "", "slot-detail");
            }
            lobbyStatus = Txt(lobbyView, "", "status");

            var footer = Box(room, "room-footer");
            leaveButton = Btn(footer, "SURT", LeaveRoom, "btn btn--ghost");
            customizeButton = Btn(footer, "PERSONALITZA", () => { R.Online.Ready(false); R.RoomOpen = false; R.Garage.Refresh(); }, "btn");
            readyButton = Btn(footer, "ESTIC PREPARAT", () => { var me = LocalRoomPlayer(); R.Online.Ready(!(me?.Ready ?? false)); }, "btn");
            startButton = Btn(footer, "INICIA LA CURSA", () => R.Online.StartRace(), "btn btn--primary last");
        }

        Game.RoomPlayer LocalRoomPlayer() => R.Online.Players.FirstOrDefault(p => p.Slot == R.Online.LocalSlot);

        void CreateRoom()
        {
            PlayerPrefs.SetString("SantaDrift.name", nameField.value.Trim()); PlayerPrefs.Save();
            R.Online.Connect(boot.RoomServer, "", true, nameField.value);
        }

        void JoinRoom()
        {
            string code = (codeField.value ?? "").Trim().ToUpperInvariant();
            if (code.Length < 4) { R.Online.Status = "Escriu el codi de la sala que t'han passat."; return; }
            PlayerPrefs.SetString("SantaDrift.name", nameField.value.Trim()); PlayerPrefs.Save();
            R.Online.Connect(boot.RoomServer, code, false, nameField.value);
        }

        void LeaveRoom()
        {
            if (R.Online.Active || R.Online.Connecting) R.Online.Leave();
            else { R.RoomOpen = false; R.ModeScreen = true; }
        }

        void ShareCode()
        {
            string code = R.Online.Code;
            string address = WebPlatform.PageAddress;
            string text = $"Vine a córrer amb mi a Santa Drift! Codi de sala: {code}" + (address.StartsWith("http") ? $" · {address}?sala={code}" : "");
            int result = WebPlatform.Share(text);
            shareFeedback.text = result == 1 ? "Tria on vols enviar-lo" : result == 2 ? "Enllaç copiat!" : $"Codi: {code}";
            shareFeedbackTime = 3;
        }

        VisualElement OptionRow(VisualElement parent, string title, Action previous, Action next, out Label value)
        {
            var row = Box(parent, "option");
            row.name = title;
            Btn(row, "‹", previous, "btn btn--arrow");
            var text = Box(row, "option-text");
            Txt(text, title, "option-title");
            value = Txt(text, "", "option-value");
            Btn(row, "›", next, "btn btn--arrow");
            return row;
        }

        void BuildGarage()
        {
            garage = Box(root, "screen");
            var head = Box(garage, "garage-head");
            var titles = Box(head, "col grow");
            Txt(titles, "SANTA DRIFT · GARATGE", "kicker");
            Title(titles, "PREPARA EL TEU EQUIP", "title title--small");
            Txt(titles, "Tria qui porta les regnes i dona un estil propi al teu Nadal.", "lead desktop-only");
            Btn(head, "MENÚ", () => R.Garage.Back(), "btn btn--ghost btn--small");
            // Al mòbil el botó de sortida va a dalt perquè sempre es vegi.
            garageStartTop = Btn(head, "A LA GRAELLA!", () => R.BeginConfiguredRace(), "btn btn--primary btn--small garage-start-top touch-only");
            garageStartTop.name = "start-touch";

            var body = Box(garage, "garage-body");
            var options = Box(body, "garage-options");
            for (int i = 0; i < optionRows.Length; i++)
            {
                int row = i;
                optionRows[i] = OptionRow(options, OptionTitles[i], () => R.Garage.Change(row, -1), () => R.Garage.Change(row, 1), out optionValues[i]);
            }

            preview = Box(body, "preview");
            preview.pickingMode = PickingMode.Position;
            Txt(preview, "VISTA 3D · ARROSSEGA PER GIRAR", "kicker");
            var bottom = Box(preview, "col");
            caption = Title(bottom, "", "preview-caption");
            Txt(bottom, "Totes les combinacions tenen les mateixes prestacions.", "small muted");
            preview.RegisterCallback<PointerDownEvent>(e => { dragging = true; dragPointer = e.pointerId; dragX = e.position.x; preview.CapturePointer(e.pointerId); });
            preview.RegisterCallback<PointerMoveEvent>(e => { if (!dragging || e.pointerId != dragPointer) return; boot.TurnPreview((e.position.x - dragX) * .7f); dragX = e.position.x; });
            preview.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId != dragPointer) return; dragging = false; preview.ReleasePointer(e.pointerId); });
            preview.RegisterCallback<PointerCancelEvent>(e => { dragging = false; });

            var footer = Box(garage, "garage-footer desktop-only");
            Txt(footer, "Fletxes amunt i avall per triar · esquerra i dreta per canviar · ENTER per començar", "small muted grow desktop-only");
            Box(footer, "spacer touch-only");
            garageStart = Btn(footer, "A LA GRAELLA!", () => R.BeginConfiguredRace(), "btn btn--primary");
        }

        void ChangeLocalCircuit(int direction)
        {
            var circuits = Game.SnowTrack.CircuitNames;
            localCircuit = (localCircuit + direction + circuits.Length) % circuits.Length;
            Set(localCircuitValue, circuits[localCircuit]);
            R.Sound.Cue("pickup");
        }

        void BuildHud()
        {
            hud = Box(root, "hud");
            var top = Box(hud, "hud-top");

            var brand = Box(top, "hud-card desktop-only");
            Title(brand, "SANTA RACER", "hud-brand");
            circuitLabel = Txt(brand, "", "hud-k");

            var cargo = Box(top, "hud-card");
            Txt(cargo, "REGALS A BORD", "hud-k");
            var cargoRow = Box(cargo, "row");
            cargoValue = Title(cargoRow, "20", "hud-v gold");
            cargoSub = Txt(cargoRow, "", "small ice");
            cargoSub.style.marginLeft = 10;

            var lap = Box(top, "hud-card");
            var lapRow = Box(lap, "row");
            var lapCol = Box(lapRow, "col");
            Txt(lapCol, "VOLTA", "hud-k");
            lapValue = Title(lapCol, "1 / 3", "hud-v");
            var timeCol = Box(lapRow, "col");
            timeCol.style.marginLeft = 18;
            Txt(timeCol, "TEMPS", "hud-k");
            timeValue = Title(timeCol, "00:00.00", "hud-v");
            timeValue.style.minWidth = 118;

            var caganer = Box(top, "hud-card");
            var caganerRow = Box(caganer, "row");
            caganerIcon = new UiIcon(UiIcon.Kind.Caganer);
            caganerRow.Add(caganerIcon);
            caganerIcon.style.marginRight = 10;
            var caganerCol = Box(caganerRow, "col");
            Txt(caganerCol, "PESSEBRE", "hud-k");
            caganerText = Txt(caganerCol, "", "");
            caganerText.style.fontSize = 16;
            caganerSub = Txt(caganerCol, "", "small muted desktop-only");
            caganerSub.style.fontSize = 12;

            Box(top, "spacer");
            var place = Box(top, "hud-card");
            var placeRow = Box(place, "row");
            placeValue = Title(placeRow, "1", "place-big");
            var placeCol = Box(placeRow, "col");
            placeCol.style.marginLeft = 8;
            placeState = Txt(placeCol, "EN PISTA", "hud-k");
            placeTotal = Title(placeCol, "/ 8", "hud-v");
            placeTotal.style.fontSize = 22;
            var pause = Btn(top, "", () => Press(Key.Escape), "round");
            pause.name = "pause";
            var pauseIcon = new UiIcon(UiIcon.Kind.Pause);
            pause.Add(pauseIcon);

            var right = Box(hud, "hud-right");
            var mapCard = Box(right, "hud-card map-card");
            mapTitle = Txt(mapCard, "", "hud-k gold");
            minimap = new MiniMap();
            mapCard.Add(minimap);

            var bottom = Box(hud, "hud-bottom");
            var speedCard = Box(bottom, "hud-card speed-card");
            var speedRow = Box(speedCard, "row");
            speedRow.style.alignItems = Align.FlexEnd;
            speedValue = Title(speedRow, "0", "speed");
            var kmh = Txt(speedRow, "km/h", "muted");
            kmh.style.marginLeft = 8; kmh.style.marginBottom = 8;
            driftText = Txt(speedCard, "", "small");
            driftText.style.fontSize = 12;
            driftBar = new DriftBar();
            speedCard.Add(driftBar);
            flightLabel = Txt(speedCard, "RESISTÈNCIA DE VOL", "hud-k flight-label");
            flightFill = Box(Box(speedCard, "flight-bar"), "flight-fill");

            var ability = Box(bottom, "hud-card ability-card");
            abilityIcon = new UiIcon(UiIcon.Kind.Ability);
            ability.Add(abilityIcon);
            var abilityCol = Box(ability, "col");
            abilityKicker = Txt(abilityCol, "", "hud-k ice");
            abilityName = Title(abilityCol, "", "");
            abilityName.style.fontSize = 22;
            abilityEffects = Txt(abilityCol, "", "small muted");
            abilityEffects.style.fontSize = 12;
            Box(ability, "ability-divider");
            var giftCol = Box(ability, "col");
            giftCol.style.alignItems = Align.Center;
            giftIcon = new UiIcon(UiIcon.Kind.Gift);
            giftIcon.style.width = 34; giftIcon.style.height = 34;
            giftCol.Add(giftIcon);
            Txt(giftCol, "E · DISPARA", "hud-k");

            surfaceLabel = Txt(hud, "", "surface");
            hintLabel = Txt(hud, "", "hint desktop-only");
            toast = Box(hud, "toast");
            toastLabel = Txt(toast, "", "");
            countdown = Box(hud, "countdown");
            countdownLabel = Title(countdown, "3", "countdown-number");
            countdownSub = Txt(countdown, "PREPARA ELS REGALS", "lead");
        }

        void BuildModals()
        {
            pauseDim = Box(root, "dim");
            pauseDim.pickingMode = PickingMode.Position;
            var pause = Box(pauseDim, "modal");
            Title(pause, "PAUSA", "title");
            Txt(pause, "El Nadal pot esperar un moment.", "lead");
            Btn(pause, "CONTINUA", () => R.Paused = false, "btn btn--primary");
            Btn(pause, "RECOL·LOCA EL TRINEU", () => { R.Paused = false; Press(Key.R); }, "btn");
            var pauseChips = Box(pause, "menu-footer");
            AddSoundChips(pauseChips);
            var pauseControls = Box(pause, "menu-footer touch-only");
            AddControlChips(pauseControls, true);
            Btn(pause, "SURT AL MENÚ", () => { R.Reset(); R.ModeScreen = true; }, "btn btn--ghost");

            onlineDim = Box(root, "dim");
            onlineDim.pickingMode = PickingMode.Position;
            var online = Box(onlineDim, "modal");
            Title(online, "OPCIONS ONLINE", "title title--small");
            Txt(online, "La cursa continua mentre tens aquest menú obert.", "lead");
            Btn(online, "CONTINUA", () => R.OnlineMenuOpen = false, "btn btn--primary");
            var onlineChips = Box(online, "menu-footer");
            AddSoundChips(onlineChips);
            var onlineControls = Box(online, "menu-footer touch-only");
            AddControlChips(onlineControls, true);
            Btn(online, "SURT DE LA SALA", () => R.Online.Leave(), "btn btn--ghost");

            resultsDim = Box(root, "dim");
            resultsDim.pickingMode = PickingMode.Position;
            var results = Box(resultsDim, "modal results");
            resultsKicker = Txt(results, "", "kicker center");
            resultsTitle = Title(results, "", "title title--small");
            resultsNote = Txt(results, "Cada regal entregat resta 1 segon. Guanya el temps final més baix.", "lead");
            var head = Box(results, "res-row res-head");
            Txt(head, "CORREDOR", "res-name"); Txt(head, "TEMPS", "res-time"); Txt(head, "REGALS", "res-gifts"); Txt(head, "FINAL", "res-final");
            for (int i = 0; i < resultRows.Length; i++)
            {
                var row = resultRows[i] = Box(results, "res-row");
                var nameBox = Box(row, "row");
                nameBox.style.width = Length.Percent(40);
                resName[i] = Txt(nameBox, "", "res-name");
                resName[i].style.width = StyleKeyword.Auto;
                resBadge[i] = new UiIcon(UiIcon.Kind.Caganer);
                nameBox.Add(resBadge[i]);
                resTime[i] = Txt(row, "", "res-time");
                resGifts[i] = Txt(row, "", "res-gifts");
                resFinal[i] = Txt(row, "", "res-final");
            }
            var buttons = Box(results, "room-footer");
            resultsLeft = Btn(buttons, "MENÚ PRINCIPAL", ResultsLeft, "btn btn--ghost");
            resultsRight = Btn(buttons, "TORNA AL GARATGE", ResultsRight, "btn btn--primary last");
        }

        void ResultsLeft()
        {
            if (R.Online.Active) R.OnlineMenuOpen = true;
            else { R.Reset(); R.ModeScreen = true; }
        }

        void ResultsRight()
        {
            if (!R.Finished) return;
            if (R.Online.Active) { if (R.Online.IsHost) R.Online.ReturnToRoom(); }
            else { R.Reset(); R.Garage.Refresh(); }
        }

        TouchButton TouchControl(string id, Key? hold, Action press)
        {
            var e = Box(touchLayer, "tbtn");
            e.name = id;
            var b = new TouchButton { Element = e, Hold = hold, Press = press };
            touchButtons.Add(b);
            return b;
        }

        static void Place(TouchButton b, float size, float? left, float? right, float bottom)
        {
            var st = b.Element.style;
            st.display = DisplayStyle.Flex;
            st.width = size; st.height = size; st.bottom = bottom;
            st.left = left.HasValue ? new StyleLength(left.Value) : new StyleLength(StyleKeyword.Auto);
            st.right = right.HasValue ? new StyleLength(right.Value) : new StyleLength(StyleKeyword.Auto);
        }

        static void Hide(TouchButton b) => b.Element.style.display = DisplayStyle.None;

        void PlaceSlider(float? left, float? right, float bottom, float width, float height)
        {
            var st = altSlider.style;
            st.display = DisplayStyle.Flex; st.width = width; st.height = height; st.bottom = bottom;
            st.left = left.HasValue ? new StyleLength(left.Value) : new StyleLength(StyleKeyword.Auto);
            st.right = right.HasValue ? new StyleLength(right.Value) : new StyleLength(StyleKeyword.Auto);
        }

        void BuildTouch()
        {
            touchLayer = Box(root, "touch-layer");
            leftButton = TouchControl("left", Key.A, null);
            leftButton.Element.AddToClassList("tbtn--left");
            leftButton.Element.Add(new UiIcon(UiIcon.Kind.Left));
            rightButton = TouchControl("right", Key.D, null);
            rightButton.Element.AddToClassList("tbtn--right");
            rightButton.Element.Add(new UiIcon(UiIcon.Kind.Right));
            altSlider = Box(touchLayer, "alt-slider");
            altSlider.name = "altitude";
            altFill = Box(altSlider, "alt-fill");
            Txt(altSlider, "ALÇADA", "alt-label");
            altThumb = Box(altSlider, "alt-thumb");
            altThumb.Add(new UiIcon(UiIcon.Kind.Up));

            gasButton = TouchControl("throttle", null, null);
            gasButton.Element.AddToClassList("tbtn--gas");
            Txt(gasButton.Element, "GAS", "tbtn-label tbtn-label--big");
            Txt(gasButton.Element, "accelera", "tbtn-sub");

            driftButton = TouchControl("drift", Key.L, null);
            driftButton.Element.AddToClassList("tbtn--drift");
            driftLabel = Txt(driftButton.Element, "DERRAPA", "tbtn-label");
            driftSub = Txt(driftButton.Element, "mantén + gira", "tbtn-sub");

            brakeButton = TouchControl("brake", null, null);
            brakeButton.Element.AddToClassList("tbtn--brake");
            Txt(brakeButton.Element, "FRENA", "tbtn-label");

            giftButton = TouchControl("gift", null, () => Press(Key.E));
            giftButton.Element.AddToClassList("tbtn--gift");
            touchGift = new UiIcon(UiIcon.Kind.Gift);
            giftButton.Element.Add(touchGift);
            giftCount = Txt(giftButton.Element, "20", "tbtn-count");

            abilityButton = TouchControl("ability", null, () => Press(Key.F));
            abilityButton.Element.AddToClassList("tbtn--ability");
            abilityTouch = abilityButton.Element;
            touchAbility = new UiIcon(UiIcon.Kind.Ability);
            abilityButton.Element.Add(touchAbility);

            recoverButton = TouchControl("recover", null, () => Press(Key.R));
            recoverButton.Element.AddToClassList("tbtn--recover");
            var recoverIcon = new UiIcon(UiIcon.Kind.Recover);
            recoverIcon.style.width = 28; recoverIcon.style.height = 28;
            recoverButton.Element.Add(recoverIcon);

            tiltMeter = Box(touchLayer, "tilt-meter");
            Box(tiltMeter, "tilt-mid");
            tiltKnob = Box(tiltMeter, "tilt-knob");
        }

        // Inclinació: polze esquerre per derrapar i frenar, polze dret per accelerar i llançar.
        // Botons: fletxes a l'esquerra i tots els pedals a la dreta (derrapar també accelera).
        void ApplyTouchLayout()
        {
            if (touchLayer == null) return;
            bool tilt = tiltControls && !tiltFailed;
            if (tilt)
            {
                // Es gira inclinant el mòbil. Polze esquerre: alçada, regals i habilitat. Polze dret: gas, derrapar i frenar.
                Hide(leftButton); Hide(rightButton);
                PlaceSlider(28, null, 24, 76, 280);
                Place(giftButton, 92, 124, null, 24);
                Place(abilityButton, 80, 130, null, 138);
                Place(recoverButton, 58, 141, null, 240);
                Place(gasButton, 136, null, 24, 20);
                Place(driftButton, 112, null, 176, 20);
                Place(brakeButton, 84, null, 44, 172);
            }
            else
            {
                // Sense inclinació: barra d'alçada, fletxes, regals i habilitat a l'esquerra; pedals a la dreta.
                PlaceSlider(18, null, 20, 62, 220);
                Place(leftButton, 112, 92, null, 20);
                Place(rightButton, 112, 214, null, 20);
                Place(giftButton, 84, 100, null, 150);
                Place(abilityButton, 76, 200, null, 152);
                Place(recoverButton, 58, 112, null, 250);
                Place(gasButton, 128, null, 24, 20);
                Place(driftButton, 112, null, 166, 20);
                Place(brakeButton, 84, null, 180, 150);
            }
            Show(tiltMeter, tilt);
            SantaDrift.Engine.Input.VirtualSteer = 0;
        }

        // ---------- Mode d'entrada ----------
        void SetTouch(bool on)
        {
            TouchMode = on;
            SantaDrift.Engine.Input.Touch = on;
            root.EnableInClassList("touch", on);
            settings.referenceResolution = on ? TouchReference : DesktopReference;
            layout.SetMode(on);
            if (!on) SantaDrift.Engine.Input.Virtual.Clear();
        }

#if UNITY_EDITOR
        public UiLayout PreviewLayout => layout;

        public void PreviewInputMode(bool touch)
        {
            forcedTouch = touch;
            forcedKeyboard = !touch;
            SetTouch(touch);
            ApplyTouchLayout();
        }

        public void PreviewMenu(bool showOptions)
        {
            optionsOpen = showOptions;
        }
#endif

        void DetectInputMode()
        {
            if (!TouchMode && !forcedKeyboard && Input.touchCount > 0) SetTouch(true);
            else if (TouchMode && !forcedTouch && Input.touchCount == 0 && Input.anyKeyDown)
                foreach (var k in KeyboardKeys)
                    if (Input.GetKeyDown(SantaDrift.Engine.Input.Code(k))) { SetTouch(false); break; }
        }

        bool Racing => R.Started && !R.Paused && !R.OnlineMenuOpen && !R.PlayerFinished && !R.ModeScreen && !R.RoomOpen;

        void PollTouchControls()
        {
            SantaDrift.Engine.Input.Virtual.Clear();
            SantaDrift.Engine.Input.VirtualSteer = 0;
            bool active = TouchMode && Racing && root.panel != null;
            foreach (var b in touchButtons) { b.WasDown = b.Down; b.Down = false; }
            if (active)
            {
                void Hit(Vector2 screen)
                {
                    var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
                    foreach (var b in touchButtons)
                    {
                        if (b.Element.resolvedStyle.display == DisplayStyle.None) continue;
                        var r = b.Element.worldBound;
                        float grow = r.width * .08f;
                        if (new Rect(r.x - grow, r.y - grow, r.width + grow * 2, r.height + grow * 2).Contains(at)) b.Down = true;
                    }
                }
                bool sliding = false;
                void Slide(Vector2 screen)
                {
                    var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
                    var r = altSlider.worldBound;
                    if (altSlider.resolvedStyle.display == DisplayStyle.None || at.x < r.x - 24 || at.x > r.xMax + 24 || at.y < r.y - 30 || at.y > r.yMax + 30) return;
                    altitudeLevel = Mathf.Clamp01((r.yMax - at.y - AltThumb * .5f) / Mathf.Max(1, r.height - AltThumb));
                    sliding = true;
                }
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) { Hit(t.position); Slide(t.position); }
                }
                if (forcedTouch && Input.touchCount == 0 && Input.GetMouseButton(0)) { Hit(Input.mousePosition); Slide(Input.mousePosition); }
                if (R.Countdown > 0) altitudeLevel = 0;
                SantaDrift.Engine.Input.VirtualAltitude = altitudeLevel;
                altThumb.EnableInClassList("tbtn--down", sliding);
                float travel = Mathf.Max(0, altSlider.resolvedStyle.height - AltThumb);
                altThumb.style.bottom = altitudeLevel * travel;
                altFill.style.height = altitudeLevel * travel + AltThumb * .5f;
                altSlider.EnableInClassList("alt-slider--off", R.Player.FlightReady < .5f || R.Player.FlightExhausted);
                foreach (var b in touchButtons)
                {
                    if (b.Down && b.Hold.HasValue) SantaDrift.Engine.Input.Virtual.Add(b.Hold.Value);
                    if (b.Down && !b.WasDown) b.Press?.Invoke();
                }
                // Mentre derrapes no cal prémer també el gas.
                if (brakeButton.Down) SantaDrift.Engine.Input.Virtual.Add(Key.J);
                else if (gasButton.Down || driftButton.Down) SantaDrift.Engine.Input.Virtual.Add(Key.K);
                if (tiltControls && !tiltFailed) SantaDrift.Engine.Input.VirtualSteer = TiltSteer();
            }
            else { tiltWait = 0; SantaDrift.Engine.Input.VirtualAltitude = -1; }
            foreach (var b in touchButtons) b.Element.EnableInClassList("tbtn--down", b.Down);
        }

        float TiltSteer()
        {
            var tilt = WebPlatform.Tilt;
            if (!tilt.HasValue)
            {
                tiltWait += Time.unscaledDeltaTime;
                if (WebPlatform.TiltUnavailable || tiltWait > 2.5f)
                {
                    tiltFailed = true;
                    ApplyTouchLayout();
                    R.Toast("AQUEST MÒBIL NO DONA LA INCLINACIÓ · JUGA AMB LES FLETXES", 3.5f);
                }
                return 0;
            }
            tiltWait = 0;
            float angle = Mathf.DeltaAngle(tiltCenter, tilt.Value);
            float size = Mathf.Abs(angle) - TiltDeadZone;
            if (size <= 0) return 0;
            return Mathf.Sign(angle) * Mathf.Clamp01(size / (TiltRange[tiltSensitivity] - TiltDeadZone));
        }

        // ---------- Actualització ----------
        void Update()
        {
            UiSkin.Tick();
            if (boot == null || R == null || root == null) return;
            DetectInputMode();
#if UNITY_EDITOR
            if (layout.Editing) {
                SantaDrift.Engine.Input.Virtual.Clear();
                SantaDrift.Engine.Input.VirtualSteer = 0;
            } else
#endif
            PollTouchControls();

            bool menuOn = R.ModeScreen, roomOn = R.RoomOpen && !R.OnlineMenuOpen, garageOn = R.GarageOpen && !menuOn && !roomOn;
            bool raceOn = !menuOn && !R.RoomOpen && !R.GarageOpen;
            if (!menuOn) optionsOpen = false;
            Show(menu, menuOn && !optionsOpen); Show(options, menuOn && optionsOpen);
            Show(room, roomOn); Show(garage, garageOn); Show(hud, raceOn);
            Show(touchLayer, raceOn && TouchMode && Racing);
            Show(resultsDim, raceOn && R.PlayerFinished && !R.Paused && !R.OnlineMenuOpen);
            Show(pauseDim, raceOn && R.Paused);
            Show(onlineDim, R.OnlineMenuOpen);
            foreach (var c in chips) { Set(c.button, c.text()); c.button.EnableInClassList("chip--on", c.on()); }

            if (roomOn) UpdateRoom();
            if (garageOn) UpdateGarage();
            if (raceOn) UpdateHud();
            if (raceOn && R.PlayerFinished) UpdateResults();
        }

        void UpdateRoom()
        {
            var net = R.Online;
            bool active = net.Active;
            Show(connectView, !active); Show(lobbyView, active); Show(shareButton, active);
            Show(customizeButton, active); Show(readyButton, active); Show(startButton, active);
            shareFeedbackTime -= Time.unscaledDeltaTime;
            if (shareFeedbackTime <= 0 && shareFeedback.text.Length > 0) shareFeedback.text = "";
            Set(leaveButton, active ? "SURT DE LA SALA" : net.Connecting ? "CANCEL·LA" : "TORNA AL MENÚ");
            if (!active)
            {
                Set(roomTitle, "SALA ONLINE");
                Set(roomSub, "Crea una sala i comparteix el codi, o entra amb el codi d'un amic.");
                Set(connectStatus, net.Status);
                createButton.SetEnabled(!net.Connecting); joinButton.SetEnabled(!net.Connecting);
                return;
            }
            Set(roomTitle, $"SALA {net.Code}");
            Set(roomSub, $"{net.Players.Count}/{Game.Race.MaxRacers} jugadors · {(net.IsHost ? "Ets l'amfitrió" : "Esperant l'amfitrió")} · Circuit sortejat");
            for (int i = 0; i < slots.Length; i++)
            {
                var p = net.Players.FirstOrDefault(x => x.Slot == i);
                bool me = p != null && i == net.LocalSlot;
                Set(slotNames[i], p == null ? "Màquina" : p.Name + (me ? " (tu)" : ""));
                string character = p != null && Game.OnlineSession.ValidStyle(p.Style) ? Game.GarageConfig.OptionName(0, p.Style[0]) : "";
                Set(slotDetails[i], p == null ? "Plaça lliure" : $"{character}{(character.Length > 0 ? " · " : "")}{(p.Ready ? "PREPARAT" : "Preparant…")}");
                slots[i].EnableInClassList("slot--human", p != null);
                slots[i].EnableInClassList("slot--ready", p?.Ready == true);
                slots[i].EnableInClassList("slot--me", me);
            }
            Set(lobbyStatus, net.Status);
            var local = LocalRoomPlayer();
            Set(readyButton, local?.Ready == true ? "ENCARA NO" : "ESTIC PREPARAT");
            readyButton.SetEnabled(!net.Connecting && local != null);
            customizeButton.SetEnabled(!net.Connecting && local != null);
            Set(startButton, net.IsHost ? "INICIA LA CURSA" : "ESPERANT L'AMFITRIÓ");
            startButton.SetEnabled(net.CanStart);
        }

        void UpdateGarage()
        {
            bool online = R.Online.Active;
            var values = R.Appearance.Values;
            for (int i = 0; i < optionRows.Length; i++)
            {
                int field = Game.GarageConfig.SelectorFields[i];
                Set(optionValues[i], Game.GarageConfig.OptionName(field, values[field]));
                optionRows[i].EnableInClassList("option--selected", R.Garage.Row == i && !TouchMode);
            }
            Set(caption, $"{Game.GarageConfig.OptionName(0, values[0])} · {Game.GarageConfig.OptionName(2, values[2])}");
            Set(garageStart, online ? "TORNA A LA SALA" : "A LA GRAELLA!");
            Set(garageStartTop, online ? "TORNA A LA SALA" : "A LA GRAELLA!");
            var texture = boot.GaragePreviewTexture;
            if (texture && texture != previewTexture) { previewTexture = texture; preview.style.backgroundImage = new StyleBackground(Background.FromRenderTexture((RenderTexture)texture)); }
            if (!dragging) boot.TurnPreview(14 * Time.unscaledDeltaTime);
        }

        void UpdateHud()
        {
            var r = R; var p = r.Player;
            Set(circuitLabel, $"{Game.SnowTrack.CircuitName.ToUpperInvariant()} · {(r.Online.Active ? "ONLINE" : "LOCAL")}");
            Set(cargoValue, p.Cargo.ToString());
            Set(cargoSub, $"−{p.Cargo} s a meta");
            Set(lapValue, $"{Mathf.Min(p.CompletedLaps + 1, Game.Race.Laps)} / {Game.Race.Laps}");
            Set(timeValue, Clock(r.Elapsed));
            caganerIcon.Set(p.FoundCaganer);
            Set(caganerText, p.FoundCaganer ? $"CAGANER TROBAT! +{Game.Race.CaganerReward}" : "ON ÉS EL CAGANER?");
            Tint(caganerText, p.FoundCaganer ? UiColors.Gold : UiColors.White);
            Set(caganerSub, p.FoundCaganer ? "Un cop per cursa" : "Busca'l a la vora, prop del pessebre");
            Set(placeValue, r.Place.ToString());
            Set(placeTotal, $"/ {r.Racers.Count}");
            Set(placeState, r.PlayerFinished ? "RESULTAT" : "EN PISTA");

            Set(speedValue, Mathf.RoundToInt(p.Speed * 3.6f).ToString());
            int tier = p.DriftTier;
            string action = TouchMode ? "DERRAPA" : "SHIFT";
            bool tilting = TouchMode && tiltControls && !tiltFailed;
            string drift = p.Boost > 0 ? $"IMPULS {Math.Max(1, p.BoostTier)}!" : p.Drifting ? tier > 0 ? $"NIVELL {tier} · DEIXA ANAR {action}" : "CARREGANT DERRAPATGE" : tilting ? "MANTÉN DERRAPA I INCLINA" : TouchMode ? "MANTÉN DERRAPA I GIRA" : "SHIFT + GIR · DERRAPA";
            Set(driftText, drift);
            Tint(driftText, p.Drifting || p.Boost > 0 ? UiColors.Of(Game.Sleigh.TierColor(tier > 0 ? tier : Math.Max(1, p.BoostTier))) : UiColors.Muted);
            driftBar.Set(p.DriftCharge);
            Set(flightLabel, p.FlightExhausted
                ? p.Lift > 0 ? "VOL ESGOTAT · BAIXANT" : "VOL ESGOTAT · CARREGANT"
                : "RESISTÈNCIA DE VOL");
            flightFill.style.width = Length.Percent(p.FlightEnergy * 100);
            flightFill.EnableInClassList("flight-fill--exhausted", p.FlightExhausted);

            string surface = p.Airborne ? p.AirTrick ? "TRUC! · PREPARA L'ATERRATGE" : $"EN L'AIRE · {action} PER FER UN TRUC" : p.SurfaceName.Length > 0 ? p.SurfaceName
                : p.FlightReady > .5f && !p.FlightExhausted ? p.Lift > .4f ? (TouchMode ? $"VOLANT A {p.Lift:0.0} m" : $"VOLANT A {p.Lift:0.0} m · W PUJA · S BAIXA") : TouchMode ? "PUJA LA BARRA D'ALÇADA PER ENLAIRAR-TE" : "PREM W PER ENLAIRAR-TE" : "";
            Set(surfaceLabel, surface);
            Show(surfaceLabel, surface.Length > 0 && !r.PlayerFinished);

            bool none = p.Ability == Game.HolidayAbility.None;
            abilityIcon.Set(p.Ability);
            Set(abilityKicker, none ? "CAIXA SORPRESA" : "F · ACTIVA");
            Set(abilityName, Game.Sleigh.AbilityName(p.Ability));
            Tint(abilityName, none ? UiColors.Muted : UiColors.Gold);
            string effects = string.Join(" · ", new[] { p.ShieldTime > 0 ? $"Escut {p.ShieldTime:0.0} s" : "", p.CookieTime > 0 ? $"Galetes {p.CookieTime:0.0} s" : "" }.Where(s => s.Length > 0));
            Set(abilityEffects, effects.Length > 0 ? effects : none ? "Recull una caixa lila" : "Prem F per fer-la servir");
            giftIcon.Set(p.Cargo > 0);

            Set(mapTitle, Game.SnowTrack.CircuitName.ToUpperInvariant());
            minimap.Race = r;
            minimap.Tick(Time.unscaledDeltaTime);
            Set(hintLabel, $"A/D gira · W/S puja i baixa · ESPAI o K gas · Q o J frena · SHIFT o L derrapa/truc · E regal · F habilitat · R recupera · ESC pausa · M so {(r.Sound.Muted ? "no" : $"{Mathf.RoundToInt(r.Sound.Volume * 100)}%")} · N música");

            bool toastOn = r.MessageTime > 0 && r.Started && !r.Finished;
            Show(toast, toastOn);
            if (toastOn) Set(toastLabel, r.Message);
            bool countOn = r.Started && r.Countdown > -.7f && !r.PlayerFinished && !r.Paused;
            Show(countdown, countOn);
            if (countOn) Set(countdownLabel, r.Countdown <= 0 ? "SOM-HI!" : Mathf.CeilToInt(r.Countdown).ToString());

            if (TouchMode)
            {
                Set(giftCount, p.Cargo.ToString());
                touchGift.Set(p.Cargo > 0);
                touchAbility.Set(p.Ability);
                abilityTouch.EnableInClassList("tbtn--off", none);
                Set(driftLabel, p.Airborne ? "TRUC" : "DERRAPA");
                Set(driftSub, p.Airborne ? "a l'aire" : p.Drifting && tier > 0 ? $"nivell {tier}" : tilting ? "mantén + inclina" : "mantén + gira");
                if (tilting)
                {
                    steerShown = Mathf.Lerp(steerShown, SantaDrift.Engine.Input.VirtualSteer, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
                    tiltKnob.style.left = Length.Percent(50 + steerShown * 50);
                }
                var ring = p.Drifting && tier > 0 ? UiColors.Of(Game.Sleigh.TierColor(tier)) : (Color?)null;
                var style = driftButton.Element.style;
                if (ring.HasValue) { style.borderTopColor = ring.Value; style.borderBottomColor = ring.Value; style.borderLeftColor = ring.Value; style.borderRightColor = ring.Value; }
                else { style.borderTopColor = StyleKeyword.Null; style.borderBottomColor = StyleKeyword.Null; style.borderLeftColor = StyleKeyword.Null; style.borderRightColor = StyleKeyword.Null; }
            }
        }

        void UpdateResults()
        {
            var r = R;
            Set(resultsKicker, r.Provisional ? "HAS ENTREGAT ELS REGALS · RESULTATS PROVISIONALS" : "REPARTIMENT COMPLETAT");
            Set(resultsTitle, r.Provisional ? "ESPERANT ELS ALTRES TRINEUS…" : r.Place == 1 ? "BON NADAL, CAMPIÓ!" : $"POSICIÓ FINAL: {r.Place}");
            var order = r.Standings;
            for (int i = 0; i < resultRows.Length; i++)
            {
                bool used = i < order.Length;
                Show(resultRows[i], used);
                if (!used) continue;
                var s = order[i];
                resultRows[i].EnableInClassList("res-row--me", s == r.Player);
                Set(resName[i], $"{i + 1}.  {s.DriverName}");
                Tint(resName[i], UiColors.Of(s.Paint));
                Show(resBadge[i], s.FoundCaganer);
                bool done = s.FinishTime >= 0;
                Set(resTime[i], done ? Clock(s.FinishTime) : "En cursa");
                Set(resGifts[i], done ? $"{s.DeliveredGifts} (−{s.DeliveredGifts} s)" : "—");
                Set(resFinal[i], done ? Clock(s.AdjustedTime) : "—");
            }
            if (r.Online.Active)
            {
                Set(resultsLeft, "OPCIONS");
                Set(resultsRight, r.Online.IsHost ? "TORNA A LA SALA" : "ESPERANT L'AMFITRIÓ");
                resultsRight.SetEnabled(r.Finished && r.Online.IsHost);
            }
            else
            {
                Set(resultsLeft, "MENÚ PRINCIPAL");
                Set(resultsRight, r.Finished ? "TORNA AL GARATGE" : "ESPERANT ELS RIVALS…");
                resultsRight.SetEnabled(r.Finished);
            }
        }
    }
}
