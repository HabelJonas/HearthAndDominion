using HearthAndDominion;
using NUnit.Framework;
using UnityEngine;

/// <summary>Tests make no noise and leave the settings of the player alone.</summary>
[SetUpFixture]
public sealed class QuietTests
{
    [OneTimeSetUp] public void Before() { AudioListener.volume = 0; Settings.Prefix = "test."; Settings.Reset(); }
    [OneTimeTearDown] public void After() { foreach (var k in new[] { "music", "edge-scroll", "lock-pointer", "volume", "camera-speed", "debug" }) PlayerPrefs.DeleteKey("test." + k); Settings.Prefix = ""; AudioListener.volume = 1; }
}
