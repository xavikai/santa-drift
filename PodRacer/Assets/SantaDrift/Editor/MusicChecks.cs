using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SantaDrift.UnityDemo.EditorTools
{
    public static class MusicChecks
    {
        [MenuItem("Santa Drift/Validate soundtrack")]
        public static void Run()
        {
            var host = new GameObject("Soundtrack checks");
            var boot = host.AddComponent<FullRaceBootstrap>();
            try
            {
                boot.Initialize(true);
                var race = boot.Race;
                var sound = race.Sound;
                var sources = sound.Go.GetComponents<AudioSource>();
                var menu = sources.Single(s => s.clip && s.clip.name == "Wintry Quest");
                var sprint = sources.Single(s => s.clip && s.clip.name == "Christmas Sprint");
                Check(menu.clip.length > 30 && sprint.clip.length > 30, "both complete songs imported");
                Check(menu.loop && sprint.loop && menu.spatialBlend == 0 && sprint.spatialBlend == 0, "looping 2D soundtrack");
                void Expect(bool racing, string state)
                {
                    sound.Tick(1, race);
                    Check((racing ? sprint : menu).volume > 0 && (racing ? menu : sprint).volume == 0, state);
                }
                race.ModeScreen = true; Expect(false, "main menu uses Wintry Quest");
                race.ModeScreen = false; race.RoomOpen = true; Expect(false, "online room uses Wintry Quest");
                race.RoomOpen = false; Expect(false, "garage uses Wintry Quest");
                race.Start(); Expect(true, "race countdown uses Christmas Sprint");
                race.Countdown = 0; Expect(true, "racing uses Christmas Sprint");
                race.Paused = true; Expect(false, "pause menu uses Wintry Quest");
                sound.ToggleMusic(); sound.Tick(1, race);
                Check(menu.volume == 0 && sprint.volume == 0, "music toggle works while paused");
                sound.ToggleMusic(); Expect(false, "music can be enabled while paused");
                race.Paused = false; Expect(true, "return to race");
                sound.ToggleMute(); sound.Tick(1, race);
                Check(menu.volume == 0 && sprint.volume == 0, "global mute silences soundtrack");
                sound.ToggleMute(); sound.ChangeVolume(-1); sound.Tick(1, race);
                Check(menu.volume == 0 && sprint.volume == 0, "zero volume silences soundtrack");
                sound.ChangeVolume(.5f); Expect(true, "volume restores race music");
                race.OnlineMenuOpen = true; Expect(false, "online options use Wintry Quest");
                race.OnlineMenuOpen = false; race.Player.FinishTime = 120; Expect(false, "results use Wintry Quest");
                Directory.CreateDirectory("work");
                File.WriteAllText("work/music-validation.txt", "PASS: imported full songs; looping 2D audio; main menu; room; garage; countdown; race; pause; music toggle; mute; volume; online options; results.");
                Debug.Log("SANTA_DRIFT_MUSIC_VALIDATED");
            }
            finally
            {
                // Edit-mode DestroyImmediate does not invoke MonoBehaviour.OnDestroy.
                boot.Race?.QueueFree(); boot.Race = null;
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        static void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("Soundtrack validation failed: " + label);
            Debug.Log("PASS soundtrack: " + label);
        }

        public static void ValidateAndBuild() { Run(); PrototypeBuild.BuildWeb(); }
    }
}
