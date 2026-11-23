using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools
{
    public sealed class UiPreviewWindow : EditorWindow
    {
        internal const string ScenePath = "Assets/SantaDrift/Scenes/ProvesUI.unity";
        internal enum Screen { Menu, Options, Room, Garage, Countdown, Race, Pause, Results }
        static readonly string[] FlightSamples = { "En joc", "Plena", "Mitja", "Esgotada", "Recarregant" };

        [SerializeField] bool touchPreview;
        [SerializeField] Vector2 scroll;
        int flightSample;
        string saveStatus;

        [MenuItem("Santa Drift/Alumnat/Proves de la interfície")]
        public static void Open()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            var window = GetWindow<UiPreviewWindow>("Proves de la UI");
            window.minSize = new Vector2(310, 320);
            window.Show();
        }

        void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;
        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            var bootstrap = FullRaceBootstrap.Current;
            if (bootstrap && bootstrap.gameObject.scene.path == ScenePath && bootstrap.TryGetComponent<GameUI>(out var ui))
            {
                ui.PreviewLayout?.Edit(false);
                ui.PreviewFlight(null);
            }
        }

        void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                touchPreview = false;
                flightSample = 0;
                saveStatus = null;
            }
            Repaint();
        }

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            EditorGUILayout.LabelField("Proves de la interfície del Racer", EditorStyles.boldLabel);
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                EditorGUILayout.HelpBox("Obre l'escena ProvesUI per provar els PNG.", MessageType.Info);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Obre l'escena")) Open();
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Deixa els PNG a Assets/ALUMNAT/UI i prem Play. Torna a entrar a Play quan canviïs els fitxers.", MessageType.Info);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Prem Play")) EditorApplication.EnterPlaymode();
                return;
            }

            var bootstrap = FullRaceBootstrap.Current;
            if (!bootstrap || bootstrap.gameObject.scene.path != ScenePath || bootstrap.Race == null ||
                !bootstrap.TryGetComponent<GameUI>(out var ui))
            {
                EditorGUILayout.LabelField("Preparant la interfície…");
                Repaint();
                return;
            }

            using var area = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = area.scrollPosition;
            EditorGUILayout.HelpBox("Tria una pantalla i comprova-la a la pestanya Game. Pots provar els botons amb el ratolí.", MessageType.Info);
            var layout = ui.PreviewLayout;
            EditorGUI.BeginChangeCheck();
            touchPreview = EditorGUILayout.ToggleLeft("Mostra els controls tàctils", touchPreview);
            if (EditorGUI.EndChangeCheck())
            {
                bool editing = layout.Editing;
                layout.Edit(false);
                ui.PreviewInputMode(touchPreview);
                layout.Edit(editing);
            }
            PreviewButton("Menú principal", Screen.Menu);
            PreviewButton("Opcions", Screen.Options);
            PreviewButton("Pantalla de sales", Screen.Room);
            PreviewButton("Garatge", Screen.Garage);
            PreviewButton("Compte enrere", Screen.Countdown);
            PreviewButton("Cursa · HUD", Screen.Race);
            PreviewButton("Pausa", Screen.Pause);
            PreviewButton("Resultats", Screen.Results);

            EditorGUILayout.Space();
            var race = bootstrap.Race;
            if (race.Started && !race.Finished && !race.Paused && race.Countdown < 0)
            {
                int sample = EditorGUILayout.Popup("Resistència de vol", flightSample, FlightSamples);
                if (sample != flightSample)
                {
                    flightSample = sample;
                    var (energy, exhausted) = sample switch
                    {
                        1 => (1f, false),
                        2 => (.5f, false),
                        3 => (0f, true),
                        4 => (.5f, true),
                        _ => ((float?)null, false)
                    };
                    ui.PreviewFlight(energy, exhausted);
                }
            }
            layout.Edit(EditorGUILayout.ToggleLeft("Redistribueix els botons", layout.Editing));
            if (layout.Editing)
                EditorGUILayout.HelpBox("Arrossega els botons a Game. Desactiva l'edició per provar-los al lloc nou.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!layout.HasSelection))
                if (GUILayout.Button("Restableix el botó seleccionat")) layout.ResetSelection();
            if (GUILayout.Button("Desa la distribució")) SaveLayout(layout);
            if (!string.IsNullOrEmpty(saveStatus)) EditorGUILayout.LabelField(saveStatus, EditorStyles.wordWrappedLabel);

            void PreviewButton(string label, Screen screen)
            {
                if (!GUILayout.Button(label)) return;
                bool editing = layout.Editing;
                layout.Edit(false);
                flightSample = 0;
                ui.PreviewFlight(null);
                ShowScreen(bootstrap.Race, ui, screen);
                layout.Edit(editing);
            }
        }

        void SaveLayout(UiLayout layout)
        {
            string path = $"{AlumnatImport.UiFolder}/{UiLayout.FileName}";
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(AlumnatImport.UiFolder);
                File.WriteAllText(temporary, layout.Serialize());
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                AssetDatabase.ImportAsset(path);
                saveStatus = $"Distribució desada a {path}";
            }
            catch (Exception error)
            {
                saveStatus = $"No s'ha pogut desar: {error.Message}";
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        internal static void ShowScreen(Race race, GameUI ui, Screen screen)
        {
            race.Reset();
            race.ModeScreen = screen is Screen.Menu or Screen.Options;
            race.RoomOpen = screen == Screen.Room;
            race.OnlineMenuOpen = false;
            ui.PreviewMenu(screen == Screen.Options);
            if (race.ModeScreen || race.RoomOpen || screen == Screen.Garage)
            {
                if (screen == Screen.Garage) race.Garage.Refresh();
                return;
            }

            race.Start();
            if (screen != Screen.Countdown) race.Countdown = -1;
            if (screen == Screen.Pause) race.Paused = true;
            if (screen != Screen.Results) return;
            for (int i = 0; i < race.Racers.Count; i++)
                race.Racers[i].Finish(68.4f + i * 2.3f);
            race.Finished = true;
        }
    }
}
