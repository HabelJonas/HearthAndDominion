using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Plays the background music in a loop, through menus, pauses and new games.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const string Track = "Music/Medieval_Harp"; const float FadeSeconds = 1.5f;
        static MusicPlayer current; AudioSource source; float level;
        public static MusicPlayer Current => current;
        public AudioSource Source => source;
        /// <summary>Ears hear loudness in steps, so half on the slider is far less than half the power.</summary>
        public static float Loudness => Settings.Music ? Settings.Volume * Settings.Volume : 0;

        static float hushed, softer;
        /// <summary>The music steps back for a moment, so that a fanfare can be heard.</summary>
        public static void Hush(float seconds) => hushed = Time.unscaledTime + seconds;
        /// <summary>A little quieter while somebody speaks.</summary>
        public static void Listen() => softer = Time.unscaledTime + .2f;

        public static void Begin()
        {
            if (current) return; var clip = Resources.Load<AudioClip>(Track); if (!clip) { Debug.LogWarning("No music at Resources/" + Track); return; }
            var go = new GameObject("Music"); DontDestroyOnLoad(go); current = go.AddComponent<MusicPlayer>(); var s = current.source = go.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.spatialBlend = 0; s.playOnAwake = false; s.priority = 0; s.volume = 0; s.ignoreListenerPause = true; s.Play();
        }

        void Update()
        {
            float now = Time.unscaledTime, want = Loudness * (now < hushed ? .3f : now < softer ? .62f : 1); level = Mathf.MoveTowards(level, want, Mathf.Min(.1f, Time.unscaledDeltaTime) / FadeSeconds); source.volume = level;
            if (level <= 0 && want <= 0) { if (source.isPlaying) source.Pause(); } else if (!source.isPlaying) { source.UnPause(); if (!source.isPlaying) source.Play(); }
        }
    }
}
