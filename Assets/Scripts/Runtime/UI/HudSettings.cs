using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The settings, reached from the start menu and the pause menu.</summary>
    public sealed partial class Hud
    {
        VisualElement settings; readonly System.Collections.Generic.List<Action> settingRows = new();

        void BuildSettings()
        {
            settings = Box(root, "screen veil", true); var sheet = Box(settings, "panel sheet narrow solid"); Text(sheet, "name", "Settings");
            Text(sheet, "heading", "Sound"); Switch(sheet, "Music", () => Settings.Music, v => Settings.Music = v); Slide(sheet, "Music volume", "volume", () => Settings.Volume, v => { Settings.Volume = v; if (v > 0) Settings.Music = true; });
            Slide(sheet, "Sounds", "sounds", () => Settings.Sounds, v => Settings.Sounds = v); Slide(sheet, "Voices", "voices", () => Settings.Voices, v => { Settings.Voices = v; Sounds.Sample(); });
            Text(sheet, "heading", "Camera and mouse"); Slide(sheet, "Camera speed", "camera-speed", () => Settings.CameraSpeed, v => Settings.CameraSpeed = v); Switch(sheet, "Move at the screen edge", () => Settings.EdgeScroll, v => Settings.EdgeScroll = v); Switch(sheet, "Keep the mouse in the window", () => Settings.LockPointer, v => Settings.LockPointer = v);
            Text(sheet, "heading", "Saved games"); Switch(sheet, "Save every 5 minutes", () => Settings.Autosave, v => Settings.Autosave = v);
            Text(sheet, "heading", "Display"); Slide(sheet, "Brightness", "brightness", () => Settings.Brightness, v => Settings.Brightness = v); settingRows.Add(Brighten); Switch(sheet, "All ranges on the ground (V)", () => Settings.Ranges, v => Settings.Ranges = v); Switch(sheet, "Technical figures (F3)", () => Settings.Debug, v => Settings.Debug = v);
            var buttons = Box(sheet, "buttons"); Press(buttons, "big", "Done", () => ShowSettings(false)); Press(buttons, "big quiet", "Reset", Settings.Reset); Show(settings, false); Settings.Changed += RefreshSettings; RefreshSettings();
        }
        ColorAdjustments tones; float exposure; public float Exposure => tones ? tones.postExposure.value : 0;
        /// <summary>Screens differ. The middle of the bar is the picture as it was made.</summary>
        void Brighten()
        {
            if (!tones) { var look = FindAnyObjectByType<Volume>(); if (!look || !look.profile.TryGet(out tones)) return; exposure = tones.postExposure.value; }
            tones.postExposure.value = exposure + (Settings.Brightness - .5f) * 1.8f;
        }
        void RefreshSettings() { foreach (var r in settingRows) r(); }
        bool fromPause;
        public void ShowSettings(bool on) { if (on) fromPause = Visible(pauseMenu); if (fromPause) Show(pauseMenu, !on); Show(settings, on); RefreshSettings(); }

        void Switch(VisualElement parent, string name, Func<bool> get, Action<bool> set)
        {
            var row = Box(parent, "setting"); Text(row, "setting-name", name); var options = Box(row, "options"); var on = Press(options, "option", "On", () => { set(true); Settings.Save(); }); var off = Press(options, "option", "Off", () => { set(false); Settings.Save(); }); on.name = name + " on"; off.name = name + " off";
            settingRows.Add(() => { on.EnableInClassList("chosen", get()); off.EnableInClassList("chosen", !get()); });
        }

        /// <summary>A bar to click or drag, with a button on each side for small steps.</summary>
        void Slide(VisualElement parent, string label, string id, Func<float> get, Action<float> set)
        {
            var row = Box(parent, "setting"); Text(row, "setting-name", label); var line = Box(row, "slide"); void To(float v) { set(Mathf.Clamp01(Mathf.Round(v * 20) / 20)); Settings.Save(); }
            Press(line, "option step", "-", () => To(get() - .05f)).name = id + " less"; var track = Box(line, "track", true); track.name = id; var full = Box(track, "fill"); var knob = Box(track, "knob"); Press(line, "option step", "+", () => To(get() + .05f)).name = id + " more"; var value = Text(line, "setting-value");
            track.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; track.CapturePointer(e.pointerId); To(e.localPosition.x / track.contentRect.width); }); track.RegisterCallback<PointerMoveEvent>(e => { if (track.HasPointerCapture(e.pointerId)) To(e.localPosition.x / track.contentRect.width); }); track.RegisterCallback<PointerUpEvent>(e => track.ReleasePointer(e.pointerId));
            settingRows.Add(() => { var p = Length.Percent(get() * 100); full.style.width = p; knob.style.left = p; value.text = $"{Mathf.RoundToInt(get() * 100)}%"; });
        }

        void SettingKeys()
        {
            var k = Keyboard.current; if (k == null) return; if (k.escapeKey.wasPressedThisFrame && !Game.Running) { if (Visible(saves)) ShowSaves(false); else if (Visible(settings)) ShowSettings(false); else FriendsBack(); } if (Typing) return;
            if (k.mKey.wasPressedThisFrame) { Settings.Music = !Settings.Music; Settings.Save(); if (Game.Running && !Blocking) Toast(Settings.Music ? "Music on" : "Music off"); }
        }
    }
}
