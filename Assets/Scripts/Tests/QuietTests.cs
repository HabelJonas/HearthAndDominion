using HearthAndDominion;
using NUnit.Framework;
using UnityEngine;

/// <summary>Tests make no noise and leave the settings and saved games of the player alone.</summary>
[SetUpFixture]
public sealed class QuietTests
{
    [OneTimeSetUp] public void Before() { AudioListener.volume = 0; Settings.Prefix = "test."; Settings.Reset(); Session.Online = false; Saves.Folder = System.IO.Path.Combine(Application.temporaryCachePath, "test-saves-" + System.Diagnostics.Process.GetCurrentProcess().Id); }
    [OneTimeTearDown] public void After() { foreach (var k in new[] { "music", "edge-scroll", "lock-pointer", "volume", "sounds", "voices", "camera-speed", "brightness", "debug", "autosave", "ranges", "player-name" }) PlayerPrefs.DeleteKey("test." + k); if (System.IO.Directory.Exists(Saves.Folder)) System.IO.Directory.Delete(Saves.Folder, true); Saves.Folder = null; Settings.Prefix = ""; AudioListener.volume = 1; }
}
