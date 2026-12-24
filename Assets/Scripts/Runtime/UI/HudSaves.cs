using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>Saving and loading: the list of saved games, the quick keys F5 and F9, and the autosave.</summary>
    public sealed partial class Hud
    {
        const float AutosaveSeconds = 300;
        VisualElement saves, saveRow, below; ScrollView saveList; Label saveTitle, saveNote, pauseNote, loading; TextField saveName; Button saveGo, saveDelete, resume; readonly List<(SavedGame game, Button row)> savedGames = new(); readonly List<Texture2D> photos = new(); SavedGame chosen; bool toSave, sure; float sinceAutosave;
        /// <summary>Letters go into the name of the saved game, not to the game.</summary>
        bool Typing => Visible(saves) && toSave && Focused(saveName) || Visible(friends) && (Focused(myName) || Focused(codeField));

        void BuildSaves()
        {
            saves = Box(root, "screen veil", true); var sheet = Box(saves, "panel sheet saves solid"); saveTitle = Text(sheet, "name"); saveList = Add(sheet, "save-list", new ScrollView(ScrollViewMode.Vertical) { focusable = false, horizontalScrollerVisibility = ScrollerVisibility.Hidden });
            saveRow = Box(sheet, "save-row", true); Text(saveRow, "setting-name", "Name"); saveName = Add(saveRow, "save-name", new TextField { maxLength = 40, name = "save name" }); saveName.RegisterValueChangedCallback(_ => { sure = false; RefreshSaves(); }); saveName.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) { e.StopPropagation(); Confirm(); } }, TrickleDown.TrickleDown);
            saveNote = Text(sheet, "save-note"); var buttons = Box(sheet, "buttons"); saveGo = Press(buttons, "big", "", Confirm); saveGo.name = "save go"; saveDelete = Press(buttons, "big quiet", "Delete", DeleteChosen); saveDelete.name = "save delete"; Press(buttons, "big quiet", "Back", () => ShowSaves(false)).name = "save back"; Show(saves, false); loading = Text(root, "panel paused", "Loading the game..."); Show(loading, false);
        }

        /// <summary>Opens the list, either to save or to load, or goes back to where it was opened.</summary>
        public void ShowSaves(bool on, bool save = false, string note = "")
        {
            if (on) { below = Visible(friends) ? friends : Visible(pauseMenu) ? pauseMenu : Visible(end) ? end : null; toSave = save; saveTitle.text = save ? "Save game" : "Load game"; Show(saveRow, save); ListSaves(); chosen = null; sure = false; saveName.SetValueWithoutNotify(save ? DefaultName() : ""); if (!save) chosen = savedGames.Select(s => s.game).FirstOrDefault(s => s.Problem == null); }
            if (below != null) Show(below, !on); Show(saves, on); if (!on) { ClearSaves(); RefreshMenus(); return; } RefreshSaves(); saveNote.text = note != "" ? note : savedGames.Count == 0 && !save ? "There are no saved games yet." : ""; if (save) saveName.schedule.Execute(() => { saveName.Focus(); saveName.SelectAll(); });
        }
        /// <summary>Only offers what is possible.</summary>
        void RefreshMenus() { pauseNote.text = ""; resume.SetEnabled(true); Show(resume, !Game.Running && Saves.All().Exists(s => s.Problem == null)); }
        string DefaultName() => Saves.Clean($"{Game.Human.Civ.Name}, {Balance.AgeName(Game.Human.Age)}, {Mathf.FloorToInt(Game.Clock / 60)} min");

        void ClearSaves() { saveList.Clear(); savedGames.Clear(); foreach (var p in photos) Destroy(p); photos.Clear(); }
        void ListSaves()
        {
            ClearSaves(); foreach (var s in Saves.All())
            {
                var row = new Button { focusable = false, name = "saved " + s.Name }; row.AddToClassList("save"); saveList.Add(row); row.RegisterCallback<ClickEvent>(e => { Choose(s); if (e.clickCount == 2 && !toSave) Confirm(); }); savedGames.Add((s, row));
                var photo = Box(row, "save-photo"); if (s.Picture is { Length: > 0 }) { var t = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.DontSave }; if (t.LoadImage(s.Picture, true)) photo.style.backgroundImage = t; photos.Add(t); }
                var words = Box(row, "save-words"); Text(words, "title", s.Name); if (s.Problem != null) { Text(words, "why", s.Problem); continue; }
                Text(words, "status", $"{(s.Peoples > 2 ? $"{Civilization.Of(s.Human).Name}, {s.Peoples} peoples" : $"{Civilization.Of(s.Human).Name} against {Civilization.Of(s.Rival).Name}")}, {s.Difficulty}"); Text(words, "status", $"{Balance.AgeName(s.Age)}, {s.People} people, {Mathf.FloorToInt(s.Clock / 60)} minutes played"); Text(words, "save-date", s.When.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture));
            }
        }
        void Choose(SavedGame s) { chosen = s; sure = false; if (toSave) saveName.SetValueWithoutNotify(s.Name); RefreshSaves(); }
        void RefreshSaves()
        {
            if (toSave) { string name = Saves.Clean(saveName.value); chosen = savedGames.Select(s => s.game).FirstOrDefault(s => s.Name == name); saveGo.text = chosen != null ? "Replace" : "Save"; saveGo.SetEnabled(name != ""); } else { saveGo.text = "Load"; saveGo.SetEnabled(chosen is { Problem: null }); }
            saveDelete.text = sure ? "Really delete?" : "Delete"; saveDelete.SetEnabled(chosen != null); foreach (var (game, row) in savedGames) row.EnableInClassList("chosen", game == chosen); saveNote.text = "";
        }
        void Confirm()
        {
            if (!saveGo.enabledSelf) return; if (!toSave) { Load(chosen); return; }
            string name = Saves.Clean(saveName.value); ShowSaves(false); pauseNote.text = "Saving..."; StartCoroutine(Store(name));
        }
        /// <summary>Asks once more, because a deleted file does not come back.</summary>
        void DeleteChosen()
        {
            if (chosen == null) return; if (!sure) { sure = true; RefreshSaves(); return; }
            var s = chosen; bool gone = Saves.Delete(s); ListSaves(); chosen = null; sure = false; RefreshSaves(); saveNote.text = gone ? $"{s.Name} was deleted." : $"{s.Name} cannot be deleted.";
        }

        // ---------- saving ----------
        IEnumerator Store(string name)
        {
            yield return null; if (!Game.Running || Game.IsReplica) yield break; var me = Game.Human; // by now every tree and blade of this frame is ready for the photo
            Saves.Write(new SavedGame { Name = name, Clock = Game.Clock, Human = me.Civ.Kind, Rival = Game.Players[1].Civ.Kind, Peoples = Game.Players.Count, Difficulty = Game.Setup.Difficulty, Age = me.Age, People = me.People, Picture = Photo() }, Game.Save());
        }
        /// <summary>A small picture of what the camera sees, without the HUD.</summary>
        byte[] Photo()
        {
            var cam = Rig.GetComponent<Camera>(); var rt = RenderTexture.GetTemporary(384, 216, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var target = cam.targetTexture; var active = RenderTexture.active; cam.targetTexture = rt; cam.Render(); cam.targetTexture = target; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt); var jpg = t.EncodeToJPG(82); Destroy(t); return jpg;
        }
        void TickSaves()
        {
            while (Saves.Finished(out var s, out var problem))
            {
                string text = problem != null ? $"The game could not be saved: {problem}" : $"Game saved: {s.Name}"; if (Visible(pauseMenu)) pauseNote.text = text; else if (problem != null || !s.Name.StartsWith("Autosave")) Toast(text);
            }
            if (Settings.Autosave && !Game.IsReplica && !Benchmark.On && Game.Running && Game.enabled && Game.Winner == null && (sinceAutosave += Time.deltaTime) > AutosaveSeconds) { sinceAutosave = 0; StartCoroutine(Store(Saves.NextAutosave())); }
            var k = Keyboard.current; if (k == null || Typing || Visible(saves) || Game.IsReplica || Session.Current && !Session.Current.IsHost) return; if (k.f5Key.wasPressedThisFrame && Game.Running && !Blocking) StartCoroutine(Store(Saves.QuickName));
            if (k.f9Key.wasPressedThisFrame && !Visible(settings)) { var quick = Saves.All().Find(s => s.Name == Saves.QuickName); if (quick != null) Load(quick); else if (Game.Running && !Blocking) Toast("There is no quick save yet. F5 makes one."); }
        }

        // ---------- loading ----------
        /// <summary>Checks the file first. Only when it is all right does the running match end.</summary>
        void Load(SavedGame s)
        {
            if (s == null || Visible(loading)) return; if (!Saves.Read(s, out var match, out var problem)) { if (Visible(saves)) saveNote.text = problem; else if (Game.Running && !Blocking) Toast($"{s.Name}: {problem}"); else ShowSaves(true, false, $"{s.Name}: {problem}"); return; }
            Show(loading, true); loading.BringToFront(); StartCoroutine(Go()); IEnumerator Go() { yield return null; yield return null; Game.Pending = match; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        }
        void Continue() { resume.SetEnabled(false); Load(Saves.All().Find(s => s.Problem == null)); }
    }
}
