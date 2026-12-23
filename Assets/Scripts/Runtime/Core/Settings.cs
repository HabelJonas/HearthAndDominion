using System;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What the player has chosen in the settings. Kept between games.</summary>
    public static class Settings
    {
        public static bool Music, EdgeScroll, LockPointer, Debug, Autosave, Ranges; public static float Volume, Sounds, Voices, CameraSpeed, Brightness;
        /// <summary>How a friend sees this player.</summary>
        public static string PlayerName = "";
        public static event Action Changed;
        static string prefix = "";
        /// <summary>Tests keep their choices apart from the ones of the player.</summary>
        public static string Prefix { get => prefix; set { prefix = value; Load(); } }

        static Settings() => Load();
        public static void Load()
        {
            bool On(string key) => PlayerPrefs.GetInt(prefix + key, 1) != 0; float Part(string key, float normal) => Mathf.Clamp01(PlayerPrefs.GetFloat(prefix + key, normal));
            Music = On("music"); EdgeScroll = On("edge-scroll"); LockPointer = On("lock-pointer"); Debug = On("debug"); Autosave = On("autosave"); Ranges = On("ranges"); Volume = Part("volume", .7f); Sounds = Part("sounds", .7f); Voices = Part("voices", .8f); CameraSpeed = Part("camera-speed", .5f); Brightness = Part("brightness", .5f); PlayerName = PlayerPrefs.GetString(prefix + "player-name", ""); Changed?.Invoke();
        }
        public static void Save()
        {
            Volume = Mathf.Clamp01(Volume); Sounds = Mathf.Clamp01(Sounds); Voices = Mathf.Clamp01(Voices); CameraSpeed = Mathf.Clamp01(CameraSpeed); Brightness = Mathf.Clamp01(Brightness); PlayerPrefs.SetInt(prefix + "music", Music ? 1 : 0); PlayerPrefs.SetInt(prefix + "edge-scroll", EdgeScroll ? 1 : 0); PlayerPrefs.SetInt(prefix + "lock-pointer", LockPointer ? 1 : 0); PlayerPrefs.SetInt(prefix + "debug", Debug ? 1 : 0); PlayerPrefs.SetInt(prefix + "autosave", Autosave ? 1 : 0); PlayerPrefs.SetInt(prefix + "ranges", Ranges ? 1 : 0);
            PlayerPrefs.SetString(prefix + "player-name", PlayerName ?? ""); PlayerPrefs.SetFloat(prefix + "volume", Volume); PlayerPrefs.SetFloat(prefix + "sounds", Sounds); PlayerPrefs.SetFloat(prefix + "voices", Voices); PlayerPrefs.SetFloat(prefix + "camera-speed", CameraSpeed); PlayerPrefs.SetFloat(prefix + "brightness", Brightness); PlayerPrefs.Save(); Changed?.Invoke();
        }
        public static void Reset() { Music = EdgeScroll = LockPointer = Debug = Autosave = Ranges = true; Volume = .7f; Sounds = .7f; Voices = .8f; CameraSpeed = .5f; Brightness = .5f; Save(); }
    }
}
