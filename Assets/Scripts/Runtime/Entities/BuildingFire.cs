using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Burning: how a building catches fire, what the flames do to it, how they jump to a neighbour, and what one sees of it. The size of a fire is the number of buckets it takes to put it out.</summary>
    public sealed partial class Building
    {
        /// <summary>How many buckets of water are still needed. 0 when nothing burns.</summary>
        public int Fire { get; private set; }
        public bool Burning => Fire > 0;
        /// <summary>From 0 to 1: how large the fire is for a building of this kind.</summary>
        public float Heat => (float)Fire / Tinder.Largest;
        (float Each, float Most, int Largest, float Growth, float Harm, float Leap) Tinder => Balance.Tinder(OfStone);
        /// <summary>Everyone who runs with water for this fire.</summary>
        public readonly List<Unit> Helpers = new();
        /// <summary>How much water the ground gives to a well: 1 is normal.</summary>
        public float Yield { get; private set; } = 1;
        readonly HashSet<int> archers = new(); int kindler = -1; float volley, swelling, leaping, wary, lookout, charred; bool besieged;

        // ---------- catching fire ----------
        /// <summary>A burning arrow hits. The building rolls once for everyone who hit it within a few seconds, not once for every arrow.</summary>
        public void Singe(int archer, Player from) { if (!Complete || !Alive || Burning || from.IsWild) return; if (archers.Count == 0) volley = Balance.VolleySeconds; archers.Add(archer); kindler = from.Index; }
        /// <summary>How many archers have hit it with burning arrows in the last seconds.</summary>
        public int Volley => archers.Count;
        /// <summary>How likely it is that one volley of this many archers sets the building on fire.</summary>
        public float ChanceOfFire(int count, Player from) => Mathf.Min(Tinder.Most, Tinder.Each * count) * from.Of(Stat.Kindling);
        /// <param name="by">Whose fire it is, or -1.</param>
        public void Ignite(int by) { if (!Complete || !Alive || Burning) return; archers.Clear(); kindler = by; swelling = leaping = 0; Fire = Balance.NewFire; ShowFire(); Game.Lit(this); }

        // ---------- burning ----------
        void Burn(float dt)
        {
            if (archers.Count > 0 && (volley -= dt) <= 0) { float chance = ChanceOfFire(archers.Count, Game.Players[kindler]); archers.Clear(); if (random.NextDouble() < chance) Ignite(kindler); } if (!Burning) return;
            var t = Tinder; float harm = Fire * t.Harm * dt; charred = Mathf.Min(charred, 1 - Life) + harm; Life -= harm; if (Life < .0001f) { Life = 0; Game.Died(this, kindler >= 0 ? Game.Players[kindler].Home : null); return; }
            if (Fire < t.Largest) { leaping = 0; if ((swelling += dt) >= t.Growth) { swelling -= t.Growth; Fire++; ShowFire(); } } else if ((leaping += dt) >= Balance.LeapSeconds) { leaping -= Balance.LeapSeconds; Leap(); }
        }
        static readonly List<Building> close = new();
        /// <summary>A large fire tries to jump to one of its neighbours, whoever owns it. Walls and gates do not pass it on.</summary>
        void Leap()
        {
            if (Info.Closes) return; close.Clear(); foreach (var p in Game.Players) foreach (var b in p.Buildings) if (b != this && b.Complete && !b.Burning && Foot.Gap(b.Foot) <= Balance.LeapRange) close.Add(b);
            if (close.Count == 0) return; var next = close[random.Next(close.Count)]; if (random.NextDouble() < next.Tinder.Leap) next.Ignite(kindler);
        }

        // ---------- putting it out ----------
        /// <summary>One bucket of water.</summary>
        public void Quench() { if (!Burning) return; Fire--; ShowFire(); if (Burning) return; kindler = -1; Game.PutOut(this); }
        /// <summary>Enemy soldiers stand so close that nobody runs there without an order.</summary>
        public bool Besieged { get { if (Game.Clock >= wary) { wary = Game.Clock + .5f; besieged = Game.SoldiersNear(this, Balance.FireFear); } return besieged; } }
        /// <summary>Everyone who works at this well looks after the fires around it.</summary>
        void Watch(float dt) { if ((lookout += dt) < 1) return; lookout = 0; foreach (var v in Source.Crew) { if (!v.FreeForFire) continue; var next = Game.NextFire(Owner, transform.position, Game.WellArea(Owner), true); if (!next) return; v.Douse(next, false); } }

        // ---------- what one sees ----------
        [Unsaved] readonly List<(Transform body, float size)> flames = new(); [Unsaved] float soot, reek, spark; [Unsaved] int seenFire = -1; static readonly int CharId = Shader.PropertyToID("_Char");
        /// <summary>Flames sit on the roof and the walls. The more buckets the fire needs, the more of them there are, and the larger they get.</summary>
        void ShowFire()
        {
            if (!model) return; var places = ModelPoints.All[shape].Fire; int wanted = Burning ? Mathf.Clamp(Mathf.RoundToInt(Heat * places.Length), 2, places.Length) : 0;
            while (flames.Count > wanted) { var f = flames[^1].body; if (Shown && seenFire > 0) Game.Effects.Steam(f.position, 1 + Heat); Destroy(f.gameObject); flames.RemoveAt(flames.Count - 1); }
            while (flames.Count < wanted) { int i = flames.Count; var f = Game.Assets.Spawn("RoofFire", Visual).transform; f.localPosition = FirePlace(i); f.localRotation = Quaternion.Euler(0, i * 77, 0); f.localScale = Vector3.zero; flames.Add((f, seenFire < 0 ? 1 : 0)); }
            if (seenFire == 0 && Burning && Shown) { var at = transform.TransformPoint(FirePlace(0)); Game.Effects.Burst(at, new Color(1, .62f, .16f), 12, 6); Game.Effects.Rise(at, new Color(1, .7f, .25f), 8); Sounds.At("ignite", at); } seenFire = Fire;
        }
        Vector3 FirePlace(int i) { var places = ModelPoints.All[shape].Fire; var p = places[i % places.Length]; p.x *= model.localScale.x; p.y -= .25f; return model.localRotation * p; }
        /// <summary>Flames flicker, dark smoke rises and the walls turn black. A building that is only damaged smokes a little.</summary>
        void Flicker(float dt)
        {
            float large = Mathf.Lerp(1, 1.85f, Heat) * Mathf.Clamp(Info.Radius / 6, .75f, 1.9f), time = Time.time; for (int i = 0; i < flames.Count; i++) { var (f, size) = flames[i]; size = Mathf.MoveTowards(size, 1, dt * .8f); flames[i] = (f, size); float own = .75f + .5f * Noise.Hash(i, Id, 9); f.localScale = new Vector3(1, 1 + .2f * Mathf.Sin(time * (9 + own * 3) + i * 2.1f), 1) * (large * own * size * (1 + .07f * Mathf.Sin(time * 13 + i * 5))); f.localRotation = Quaternion.Euler(6 * Mathf.Sin(time * (4 + own) + i * 3), i * 77 + 9 * Mathf.Sin(time * 2.6f + i), 6 * Mathf.Cos(time * 5 + i * 1.7f)); }
            float black = Mathf.Clamp01(Mathf.Min(charred, 1 - Life) * 1.35f); if (Complete && Mathf.Abs(black - soot) > (black == 0 ? 0 : .025f)) { soot = black; block ??= new MaterialPropertyBlock(); block.Clear(); block.SetFloat(CharId, soot); foreach (var r in model.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(soot > 0 ? block : null); }
            float rate = Burning ? Mathf.Lerp(4, 11, Heat) : !Complete || Life > .6f ? 0 : Life > .3f ? .9f : 2.2f; if (rate <= 0 || !Game.Fog.IsVisible(transform.position)) return; float wide = Mathf.Clamp(Info.Radius / 6, .7f, 1.8f);
            for (reek += dt * rate; reek > 1; reek--) { int most = Burning ? flames.Count : Life > .3f ? 1 : 3; var at = transform.TransformPoint(FirePlace(Random.Range(0, Mathf.Max(1, most)) * (Burning ? 1 : 4))) + Random.insideUnitSphere * .4f; if (Burning) { float pale = Random.Range(.13f, Mathf.Lerp(.5f, .34f, Heat)); Game.Effects.Clouds.Add(at + Vector3.up * large, new Vector3(1.5f, Random.Range(2.4f, 3.6f), .5f), 1.1f * wide, Mathf.Lerp(2.8f, 5, Heat) * wide, Random.Range(3.4f, 5.4f), new Color(pale * 1.06f, pale * .98f, pale * .92f), Mathf.Lerp(1.6f, 2.6f, Heat), .22f); } else Game.Effects.Clouds.Add(at, new Vector3(.8f, Random.Range(1.4f, 2.1f), .3f), .35f * wide, 1.7f * wide, Random.Range(2f, 3.2f), new Color(.55f, .52f, .49f), .42f, .25f); }
            if (Burning) for (spark += dt * (1 + 4 * Heat); spark > 1; spark--) Game.Effects.Rise(transform.TransformPoint(FirePlace(Random.Range(0, flames.Count))) + Vector3.up * large, new Color(1, Random.Range(.5f, .8f), .2f), 1);
        }
        /// <summary>The flames move to their places on a new model.</summary>
        void DropFlames() { foreach (var (f, _) in flames) Destroy(f.gameObject); flames.Clear(); soot = 0; seenFire = -1; ShowFire(); }
    }
}
