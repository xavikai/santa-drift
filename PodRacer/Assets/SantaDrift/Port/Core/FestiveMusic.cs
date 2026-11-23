using U = UnityEngine;

namespace SantaDrift
{
    public partial class FestiveAudio
    {
        U.AudioSource menuMusic, raceMusic;
        bool menuMusicPaused, raceMusicPaused;

        void InitializeMusic()
        {
            menuMusic = CreateMusic("Music/Wintry Quest");
            raceMusic = CreateMusic("Music/Christmas Sprint");
        }

        U.AudioSource CreateMusic(string resource)
        {
            var source = Go.AddComponent<U.AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.volume = 0;
            source.clip = U.Resources.Load<U.AudioClip>(resource);
            if (!source.clip) U.Debug.LogError("Missing soundtrack: " + resource);
            return source;
        }

        void TickMusic(float dt, Race race)
        {
            // Menú, sala, garatge, pausa i resultats comparteixen Wintry Quest.
            bool racing = race.Started && !race.PlayerFinished && !race.ModeScreen
                && !race.RoomOpen && !race.GarageOpen && !race.Paused && !race.OnlineMenuOpen;
            bool audible = MusicEnabled && !Muted && Volume > 0;
            UpdateMusic(menuMusic, !racing && audible, ref menuMusicPaused, dt);
            UpdateMusic(raceMusic, racing && audible, ref raceMusicPaused, dt);
        }

        void UpdateMusic(U.AudioSource source, bool active, ref bool paused, float dt)
        {
            if (!source || !source.clip) return;
            // Silenciar i desactivar la música tenen efecte immediat, també en pausa.
            if (!MusicEnabled || Muted || Volume <= 0) source.volume = 0;
            else source.volume = U.Mathf.MoveTowards(source.volume, active ? Volume * .35f : 0, Volume * .35f * U.Mathf.Max(0, dt) / .4f);
            if (active)
            {
                if (paused) { source.UnPause(); paused = false; }
                if (!source.isPlaying) source.Play();
            }
            else if (source.volume <= 0 && !paused)
            {
                source.Pause(); paused = true;
            }
        }

        void StopMusic()
        {
            foreach (var source in new[] { menuMusic, raceMusic })
                if (source) { source.Stop(); source.clip = null; }
        }
    }
}
