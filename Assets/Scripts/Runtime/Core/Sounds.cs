using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HearthAndDominion
{
    /// <summary>
    /// Everything one hears besides the music. Sounds of the world get quieter with the distance to the place the camera looks at, only a few of a kind play at once,
    /// and what the fog hides stays silent. Resources/SoundList names all sounds and how many takes each one has. The scripts in concept-art/source/sounds make them.
    /// </summary>
    public sealed partial class Sounds : MonoBehaviour
    {
        /// <summary>How loud it seems (1 is a voice), how far it carries, how many at once, how many seconds until the next one, and how much the pitch wanders. The list of sounds evens out how loud the files are.</summary>
        static readonly Dictionary<string, (float loud, float far, int most, float gap, float bend)> Rules = new()
        {
            ["chop"] = (.45f, .9f, 4, .07f, .07f), ["pick"] = (.42f, .9f, 4, .07f, .07f), ["gold"] = (.45f, .9f, 3, .08f, .05f), ["hammer"] = (.38f, .9f, 4, .06f, .09f), ["chisel"] = (.38f, .9f, 3, .08f, .07f), ["hoe"] = (.4f, .8f, 3, .1f, .08f), ["scythe"] = (.4f, .8f, 3, .15f, .06f), ["berries"] = (.32f, .8f, 3, .15f, .08f), ["cut"] = (.32f, .8f, 2, .15f, .08f),
            ["bucket"] = (.45f, .8f, 2, .4f, .05f), ["dip"] = (.42f, .9f, 2, .25f, .07f), ["douse"] = (.55f, 1.1f, 4, .1f, .08f), ["ignite"] = (.84f, 1.4f, 2, .3f, .06f), ["cast"] = (.4f, .8f, 2, .4f, .06f), ["treefall"] = (.79f, 1.2f, 3, .25f, .08f), ["storewood"] = (.38f, .8f, 2, .2f, .06f), ["storestone"] = (.38f, .8f, 2, .2f, .06f), ["storegold"] = (.38f, .8f, 2, .2f, .05f), ["storefood"] = (.38f, .8f, 2, .2f, .07f), ["storewater"] = (.38f, .8f, 2, .2f, .06f), ["anvil"] = (.32f, .8f, 1, .3f, .01f), ["saw"] = (.28f, .8f, 1, .5f, .04f),
            ["sword"] = (.5f, 1, 6, .05f, .07f), ["scrape"] = (.45f, 1, 2, .2f, .06f), ["shield"] = (.47f, 1, 4, .06f, .07f), ["bronze"] = (.5f, 1, 5, .06f, .06f), ["hit"] = (.45f, 1, 5, .05f, .09f), ["lance"] = (.63f, 1.1f, 3, .08f, .06f), ["bow"] = (.45f, 1, 5, .04f, .08f), ["crossbow"] = (.47f, 1, 5, .04f, .07f), ["arrowhit"] = (.32f, .9f, 5, .04f, .1f), ["flame"] = (.45f, 1, 3, .1f, .08f),
            ["ballista"] = (.75f, 1.4f, 4, .06f, .05f), ["catapult"] = (.79f, 1.5f, 4, .08f, .05f), ["boulder"] = (1.12f, 1.7f, 4, .06f, .07f), ["firepot"] = (1.06f, 1.4f, 3, .08f, .06f), ["breath"] = (.89f, 1.4f, 2, .3f, .05f), ["ram"] = (.84f, 1.5f, 3, .1f, .06f), ["shatter"] = (.79f, 1.3f, 3, .1f, .07f), ["fallstone"] = (1.26f, 1.9f, 3, .15f, .07f), ["fallwood"] = (1, 1.6f, 3, .15f, .07f),
            ["bridge"] = (.84f, 1.4f, 2, .5f, .03f), ["gateopen"] = (.5f, 1, 2, .3f, .05f), ["gateclose"] = (.53f, 1, 2, .3f, .05f), ["sink"] = (1.06f, 1.5f, 2, .4f, .04f), ["splash"] = (.32f, 1, 3, .35f, .1f), ["wheels"] = (.42f, 1, 3, .3f, .08f), ["gallop"] = (.45f, 1, 3, .12f, .06f), ["march"] = (.42f, 1, 2, .5f, .03f),
            ["whinny"] = (.67f, 1.1f, 1, 4, .06f), ["snort"] = (.28f, .7f, 1, 3, .06f), ["horsefall"] = (.75f, 1.1f, 2, .3f, .06f), ["grunt"] = (.45f, .9f, 2, .5f, .08f), ["growl"] = (.47f, 1, 2, .5f, .08f), ["howl"] = (.63f, 1.8f, 1, 9, .05f), ["bite"] = (.45f, 1, 2, .2f, .08f), ["bleat"] = (.38f, .9f, 2, .6f, .1f), ["roar"] = (1.26f, 1.8f, 1, 1.5f, .05f), ["bellow"] = (1.26f, 1.8f, 1, 1.5f, .05f), ["hen"] = (.32f, .7f, 1, 5, .1f), ["cow"] = (.33f, .9f, 1, 9, .07f),
            ["bird"] = (.28f, 1, 2, .5f, .08f), ["gull"] = (.28f, 1.3f, 2, 2, .07f), ["crow"] = (.3f, 1.5f, 2, 2.5f, .07f), ["gust"] = (.32f, 1, 1, 4, .08f), ["prayer"] = (.5f, .9f, 1, 5, 0), ["heal"] = (.63f, .9f, 2, 1.2f, 0), ["convert"] = (.79f, 1.1f, 1, 2, 0), ["thunder"] = (1.5f, 3, 3, .12f, .08f), ["storm"] = (1.26f, 3, 1, 1, 0),
            ["harvest"] = (.89f, 9, 1, 1, 0), ["healing"] = (.89f, 9, 1, 1, 0), ["wrath"] = (.89f, 9, 1, 1, 0), ["gift"] = (.89f, 9, 1, 1, 0),
            ["click"] = (.25f, 1, 3, .03f, .04f), ["place"] = (.5f, 1, 3, .05f, .05f), ["no"] = (.56f, 1, 1, .25f, 0), ["queue"] = (.45f, 1, 2, .05f, .02f), ["ready"] = (.5f, 1, 1, .4f, 0), ["built"] = (.71f, 1, 1, .8f, 0), ["better"] = (.84f, 1, 1, .5f, 0), ["notice"] = (.45f, 1, 1, 1.5f, 0), ["trade"] = (.56f, 1, 2, .08f, .04f), ["crate"] = (.71f, 1, 1, .5f, 0), ["hungry"] = (.71f, 1, 1, 5, 0), ["relic"] = (.79f, 1, 1, 2, 0),
            ["alarmgermans"] = (1.19f, 1, 1, 6, 0), ["alarmgreeks"] = (1.12f, 1, 1, 6, 0), ["firebellgermans"] = (1, 1, 1, 6, 0), ["firebellgreeks"] = (.95f, 1, 1, 6, 0), ["agegermans"] = (1.33f, 1, 1, 3, 0), ["agegreeks"] = (1.33f, 1, 1, 3, 0), ["patrongermans"] = (.95f, 1, 1, 3, 0), ["patrongreeks"] = (.95f, 1, 1, 3, 0), ["victory"] = (1.41f, 1, 1, 3, 0), ["defeat"] = (1.41f, 1, 1, 3, 0),
            ["icesong"] = (.55f, 1.6f, 2, 1, .1f), ["icecrack"] = (.75f, 1.5f, 3, .15f, .08f), ["icebreak"] = (1.2f, 3, 1, 5, 0), ["drown"] = (.75f, 1.2f, 4, .07f, .08f), ["snowmarch"] = (.5f, 1, 2, .5f, .04f),
            ["spring"] = (.75f, 1, 1, 5, 0), ["autumn"] = (.75f, 1, 1, 5, 0), ["winter"] = (.84f, 1, 1, 5, 0), ["greatwinter"] = (1.33f, 1, 1, 5, 0), ["fadingfire"] = (1, 1, 1, 5, 0), ["martinssummer"] = (.89f, 9, 1, 1, 0), ["persephone"] = (.89f, 9, 1, 1, 0),
            ["bake"] = (.42f, .8f, 3, .3f, .06f), ["knead"] = (.36f, .7f, 3, .12f, .08f), ["stir"] = (.36f, .7f, 3, .25f, .07f), ["tread"] = (.38f, .8f, 3, .12f, .08f), ["weave"] = (.38f, .8f, 3, .2f, .05f), ["shear"] = (.34f, .7f, 2, .2f, .07f), ["storebread"] = (.38f, .8f, 2, .2f, .07f), ["storeale"] = (.42f, .8f, 2, .2f, .06f), ["storecloth"] = (.36f, .8f, 2, .2f, .06f),
            ["baa"] = (.34f, .8f, 1, 5, .06f), ["tavern"] = (.36f, .8f, 1, 3, 0), ["merry"] = (.84f, 1, 1, 6, 0), ["sullen"] = (.84f, 1, 1, 6, 0),
            ["waves"] = (1, 1, 1, 0, 0), ["wind"] = (1, 1, 1, 0, 0), ["blizzard"] = (1, 1, 1, 0, 0), ["fire"] = (1, 1, 4, 0, 0)
        };
        /// <summary>Buildings keep their exact pitch: their horns, bells and harps are in tune with the music.</summary>
        static (float loud, float far, int most, float gap, float bend) RuleOf(string name) => Rules.TryGetValue(name, out var r) ? r : name.StartsWith("at-") ? (.84f, 1, 2, .05f, 0) : name.EndsWith("-cry") ? (1.4f, 1.5f, 1, 6, .03f) : name.Contains("-crier") ? (1, 1, 1, .5f, 0) : (.9f, 1, 3, .06f, .03f);

        // ---------- what there is ----------
        sealed class Kind { public string File; public int Last = -1; public AudioClip[] Takes; public (float loud, float far, int most, float gap, float bend) Rule; public float At = -99; }
        static Dictionary<string, Kind> kinds;
        /// <summary>Everything that can be played: "chop", "at-barracks" or "de-villager1-wood".</summary>
        public static ICollection<string> Names { get { Read(); return kinds.Keys; } }
        public static ICollection<string> Ruled => Rules.Keys;
        public static bool Knows(string name) { Read(); return kinds.ContainsKey(name); }
        public static int Takes(string name) { Read(); return kinds.TryGetValue(name, out var k) ? k.Takes.Length : 0; }
        public static AudioClip Take(string name, int i) { Read(); return kinds.TryGetValue(name, out var k) ? Load(k, i) : null; }
        static void Read()
        {
            if (kinds != null) return; kinds = new(); var list = Resources.Load<TextAsset>("SoundList"); if (!list) { Debug.LogWarning("There is no list of sounds."); return; }
            foreach (var line in list.text.Split('\n')) { var part = line.Trim().Split(' '); if (part.Length < 3) continue; string name = part[0][(part[0].IndexOf('/') + 1)..]; var rule = RuleOf(name); rule.loud *= float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture); kinds[name] = new Kind { File = part[0], Takes = new AudioClip[int.Parse(part[1])], Rule = rule }; }
        }
        static AudioClip Load(Kind k, int i) => k.Takes[i] ? k.Takes[i] : k.Takes[i] = Resources.Load<AudioClip>($"{k.File}-{i + 1}");
        /// <summary>Fetches everything bit by bit, so that nothing has to be read from the disk in the middle of a battle.</summary>
        static IEnumerator Fetch() { foreach (var k in kinds.Values) for (int i = 0; i < k.Takes.Length; i++) { if (k.Takes[i]) continue; var r = Resources.LoadAsync<AudioClip>($"{k.File}-{i + 1}"); yield return r; k.Takes[i] = r.asset as AudioClip; } }

        // ---------- playing ----------
        enum Line { World, Voice, Screen }
        sealed class Slot { public AudioSource Source; public Kind Kind; public Line Line; public bool Placed; public Vector3 At; public float Loud, Fade, Since; }
        const int Most = 32; static Sounds current; public static Sounds Current => current; readonly List<Slot> slots = new();
        Vector3 ear, right = Vector3.right; float view = 100, press = 1;
        /// <summary>For tests: what is played, and where. Also when no loudspeaker is there.</summary>
        public static event Action<string, Vector3?> Played;

        /// <summary>Called with every new scene. The player itself stays, and what still sounds from the match before ends.</summary>
        public static void Begin()
        {
            Read(); if (!current) { var go = new GameObject("Sounds"); DontDestroyOnLoad(go); current = go.AddComponent<Sounds>(); current.StartCoroutine(Fetch()); }
            var s = current; foreach (var o in s.slots) if (o.Line != Line.Screen) o.Source.Stop(); foreach (var l in s.loops.Values) l.Source.Stop(); s.news.Clear(); s.told.Clear(); s.last.Clear(); s.seen = null; AudioListener.pause = false;
        }

        static float Part(Line line) { float v = line == Line.Voice ? Settings.Voices : Settings.Sounds; return v * v; }
        Slot Free(float loud)
        {
            Slot weak = null; foreach (var s in slots) { if (!s.Source.isPlaying) return s; if (s.Line == Line.World && (weak == null || s.Source.volume < weak.Source.volume)) weak = s; }
            if (slots.Count < Most) { var made = new Slot { Source = Speaker() }; slots.Add(made); return made; } if (weak == null || weak.Source.volume >= loud) return null; weak.Source.Stop(); return weak;
        }
        AudioSource Speaker() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.dopplerLevel = 0; a.bypassReverbZones = true; return a; }

        /// <summary>Loudness of a place from 0 to 1, and its side from -1 to 1. Seen from far above, everything is quieter.</summary>
        float Near(Vector3 at, float far, out float side)
        {
            var d = at - ear; d.y = 0; float wide = view * .62f + 8, k = Mathf.InverseLerp((wide * 1.4f + 14) * far, wide * .5f, d.magnitude); side = Mathf.Clamp(Vector3.Dot(d, right) / (wide * 1.2f), -1, 1) * .65f; return k * k * (3 - 2 * k) * Mathf.Lerp(1, .34f, Mathf.InverseLerp(30, 200, view) / Mathf.Max(1, far));
        }

        Slot Play(string name, Line line, Vector3? at, float loud, float wait)
        {
            if (!kinds.TryGetValue(name, out var k)) { Debug.LogWarning("There is no sound called " + name); return null; } float now = Time.unscaledTime; if (now + wait - k.At < k.Rule.gap) return null; float side = 0, near = 1; if (at is { } p) { near = Near(p, k.Rule.far, out side); if (near < .02f) return null; }
            int same = 0; foreach (var o in slots) if (o.Kind == k && o.Source.isPlaying) same++; if (same >= k.Rule.most) return null; k.At = now + wait; Played?.Invoke(name, at); float full = loud * k.Rule.loud, part = Part(line); if (part <= 0) return null;
            var s = Free(full * near * part); if (s == null) return null; int n = k.Takes.Length, i = n < 2 ? 0 : Random.Range(0, n - 1); if (n > 1 && k.Last >= 0 && i >= k.Last) i++; k.Last = i; var clip = Load(k, i); if (!clip) return null; // never the same take twice in a row
            s.Kind = k; s.Line = line; s.Placed = at != null; s.At = at ?? default; s.Loud = full; s.Fade = 0; s.Since = now + wait; var a = s.Source; a.clip = clip; a.loop = false; a.pitch = 1 + Random.Range(-k.Rule.bend, k.Rule.bend); a.panStereo = side; a.volume = full * near * part * (at != null ? press : 1); a.ignoreListenerPause = line != Line.World; a.priority = line == Line.World ? 160 : 40; if (wait > 0) a.PlayDelayed(wait); else a.Play(); return s;
        }

        /// <summary>A sound of the world. Nobody hears what happens in the fog or far away from the camera.</summary>
        public static void At(string name, Vector3 at, float loud = 1, float wait = 0) { if (current && Game.Current is { Running: true } g && g.Fog.IsVisible(at)) current.Play(name, Line.World, at, loud, wait); }
        /// <summary>A sound of the screen: buttons, news and fanfares. Also heard while the game is paused.</summary>
        public static void Here(string name, float loud = 1, float wait = 0) { if (current) current.Play(name, Line.Screen, null, loud, wait); }

        // ---------- things that sound for as long as they last ----------
        sealed class Loop { public AudioSource Source; public float Want, Side, Loud, Until; }
        readonly Dictionary<(string, int), Loop> loops = new();
        /// <summary>Keeps something sounding. When nobody asks for it any more, it fades away.</summary>
        void Keep(string name, int whose, float loud, float side)
        {
            if (!loops.TryGetValue((name, whose), out var l))
            {
                if (loud < .01f || !kinds.TryGetValue(name, out var k)) return; Loop idle = null; foreach (var (key, o) in loops) if (key.Item1 == name && !o.Source.isPlaying) { idle = o; loops.Remove(key); break; }
                if (idle == null) { idle = new Loop { Source = Speaker() }; var a = idle.Source; a.clip = Load(k, 0); a.loop = true; a.priority = 100; } l = idle; l.Loud = 0; l.Source.volume = 0; loops[(name, whose)] = l;
            }
            l.Want = loud * kinds[name].Rule.loud; l.Side = side; l.Until = Time.unscaledTime + .8f; if (!l.Source.isPlaying && loud > .01f && l.Source.clip) { l.Source.time = Random.value * l.Source.clip.length * .9f; l.Source.Play(); Played?.Invoke(name, null); }
        }

        // ---------- every frame ----------
        float aroundTimer;
        void Update()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime), now = Time.unscaledTime, crowd = 0; bool still = Time.timeScale == 0; if (AudioListener.pause != still) AudioListener.pause = still; Listen();
            foreach (var s in slots)
            {
                if (!s.Source.isPlaying) continue; float part = Part(s.Line); if (s.Fade > 0) { s.Loud = Mathf.MoveTowards(s.Loud, 0, dt / s.Fade); if (s.Loud <= .001f) { s.Source.Stop(); continue; } }
                if (s.Placed) { float near = Near(s.At, s.Kind.Rule.far, out float side); s.Source.volume = s.Loud * near * part * press; s.Source.panStereo = Mathf.MoveTowards(s.Source.panStereo, side, dt * 3); if (now - s.Since is > 0 and < .5f) crowd += s.Loud * near * part; } else s.Source.volume = s.Loud * part;
            }
            press = Mathf.MoveTowards(press, Mathf.Clamp(1.1f / Mathf.Max(.1f, crowd), .4f, 1), dt * 4); // a great battle must not become one wall of noise
            foreach (var l in loops.Values) { if (!l.Source.isPlaying) continue; if (now > l.Until) l.Want = 0; l.Loud = Mathf.MoveTowards(l.Loud, l.Want, dt * .6f); l.Source.volume = l.Loud * Part(Line.World); l.Source.panStereo = Mathf.MoveTowards(l.Source.panStereo, l.Side, dt); if (l.Loud <= 0) l.Source.Stop(); }
            Reply(); Tell(); if (Busy(mouth, said) || Busy(crier, called) || Busy(visit, shown)) MusicPlayer.Listen(); if ((aroundTimer -= dt) <= 0) { aroundTimer = .2f; if (still) { } else if (Game.Current is { Running: true } g) { News(g); Around(g); } else AtSea(); }
        }
        /// <summary>The ear is at the place on the ground the camera looks at.</summary>
        void Listen()
        {
            var cam = Camera.main; if (!cam) return; var t = cam.transform; float down = Mathf.Max(.1f, -t.forward.y); var g = Game.Current; float ground = g && g.Map != null ? Mathf.Max(0, g.Map.HeightAt(ear)) : 0; view = Mathf.Clamp((t.position.y - ground) / down, 8, 420); ear = t.position + t.forward * view; right = t.right;
        }
        void OnDestroy() { if (current == this) { current = null; AudioListener.pause = false; } }
    }
}
