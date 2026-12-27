using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>A tree, berry bush, stone or gold deposit, a hunted animal, or the endless source inside a well, fisher's hut or farm.</summary>
    public sealed partial class ResourceNode : MonoBehaviour
    {
        [field: Unsaved] public ResourceKind Kind { get; private set; }
        public float Amount { get; private set; }
        /// <summary>The same number on every computer that shares this match. Workplaces have none; there the building counts.</summary>
        public int Id { get; private set; }
        [field: Unsaved] public float Radius { get; private set; }
        [Unsaved] float rate; /// <summary>How much one worker gets in a second. Some wells give more than others, and the season matters as well.</summary>
        public float Rate => rate * (Owner ? Owner.Yield * game.Flow(Owner) : 1);
        /// <summary>A field in winter: nobody works there.</summary>
        public bool Rests => Owner && Owner.Field && game.Flow(Owner) <= 0;
        public Building Owner { get; private set; }
        [field: Unsaved] public string Title { get; private set; }
        [field: Unsaved] public string Verb { get; private set; }
        [field: Unsaved] public string Tool { get; private set; }
        [field: Unsaved] public bool IsCarcass { get; private set; }
        public float Growth { get; private set; } = 1;
        public bool Endless => float.IsPositiveInfinity(Amount);
        public int Slots => workers.Length;
        public int Workers { get { int n = 0; foreach (var w in workers) if (w) n++; return n; } }
        /// <summary>Everyone who has a place here, also while they carry a load home.</summary>
        public System.Collections.Generic.IEnumerable<Villager> Crew { get { foreach (var w in workers) if (w) yield return w; } }
        /// <summary>A workshop: things are made here, and something from the store is needed for it.</summary>
        public bool Makes => Kind >= ResourceKind.Bread;
        public bool HasRoom => Amount > 0 && Growth >= 1 && !Rests && Workers < Slots;
        Villager[] workers; float[] angles; [Unsaved] Vector3[] spots; Game game; Transform model; Renderer body; [Unsaved] float full, size = 1, shake, turn, high = 3, fall = -1; [Unsaved] Stat? bonus; [Unsaved] int trunk = -1, planted = -1; [Unsaved] bool rock, shown = true; bool felled; [Unsaved] string look; Vector3 fallAxis; Transform stem;
        [field: Unsaved] public Vector3 Position { get; private set; }
        /// <summary>How this source was made, for saved games. Size is zero unless it is a dead animal.</summary>
        [field: Unsaved] public NodeSpawn Spawn { get; private set; } public (float size, float turn) Lying => IsCarcass ? (size, turn) : default;
        bool IsTree => Kind == ResourceKind.Wood && !Owner;
        /// <summary>What better ploughs, nets and so on add at this kind of place.</summary>
        public float Bonus(Player p) => bonus is { } s ? p.Of(s) : 1;

        /// <param name="lying">Size and direction of a dead animal.</param>
        /// <param name="prey">Its body, when it falls right now.</param>
        public void Setup(Game owner, NodeSpawn spawn, float growth, (float size, float turn) lying = default, Limbs prey = null)
        {
            bool carcass = lying.size > 0; Spawn = spawn; game = owner; Id = game.NextThing(); Kind = spawn.Kind; Amount = full = spawn.Amount; IsCarcass = carcass; rate = carcass ? Balance.MeatRate : Balance.GatherRate(Kind); workers = new Villager[Kind is ResourceKind.Stone or ResourceKind.Gold ? 5 : carcass ? 4 : 3]; angles = new float[workers.Length]; Growth = growth; if (carcass) bonus = Stat.Hunt;
            Radius = carcass ? 1.1f : spawn.Model switch { "StoneDeposit" => 2.4f, "GoldDeposit" => 2.7f, "BerryBush" => 1.4f, _ => .8f };
            Title = carcass ? spawn.Model == "Deer" ? "Venison" : spawn.Model + " meat" : spawn.Model switch { "StoneDeposit" => "Stone deposit", "GoldDeposit" => "Gold vein", "BerryBush" => "Berry bush", "Pine" or "PineTall" => "Pine tree", "Palm" => "Palm tree", _ => "Tree" };
            Verb = carcass ? "Taking the meat" : Kind switch { ResourceKind.Wood => "Cutting wood", ResourceKind.Stone => "Breaking stone", ResourceKind.Gold => "Mining gold", _ => "Picking berries" }; Tool = carcass ? "ToolKnife" : Kind switch { ResourceKind.Wood => "ToolAxe", ResourceKind.Stone or ResourceKind.Gold => "ToolPick", _ => null };
            turn = Noise.Hash((int)spawn.Position.x, (int)spawn.Position.z, 3) * 360; if (carcass) turn = lying.turn; transform.SetPositionAndRotation(spawn.Position, Quaternion.Euler(0, turn, 0)); Settle(); enabled = false; look = IsTree ? game.World.Forest.Variant(spawn.Model, spawn.Position) : spawn.Model;
            size = Kind == ResourceKind.Wood ? .82f + Noise.Hash((int)spawn.Position.z, (int)spawn.Position.x, 4) * .42f : carcass ? lying.size : 1; if (IsTree) high = game.World.Forest.HeightOf(look); if (carcass) Lay(prey); else if (IsTree && growth >= 1) Plant(); else Wake();
            if (!carcass) { rock = Kind is ResourceKind.Stone or ResourceKind.Gold; trunk = game.Map.Nav.AddTrunk(transform.position, rock ? Radius * .85f : Kind == ResourceKind.Wood ? .5f : .9f); if (rock) game.Map.Nav.BlockRound(transform.position, Radius, true); }
        }

        /// <summary>The animal falls and stays where it is.</summary>
        void Lay(Limbs animal) { model = new GameObject(look).transform; model.SetParent(transform, false); bool falls = animal; if (falls) animal.transform.SetParent(model, false); else animal = Limbs.For(game.Assets, look, model, null, (int)turn, size); body = animal.Figure.Skin; animal.Die(true, !falls); Resize(); }

        // ---------- one of many, or an object of its own ----------
        void Plant() { if (model) Destroy(model.gameObject); model = null; body = null; planted = game.World.Forest.Add(look, transform.position, size, turn); }
        void Wake()
        {
            if (planted >= 0) { game.World.Forest.Remove(planted); planted = -1; } if (model) return; model = game.Assets.Spawn(look, transform).transform; body = model.GetComponentInChildren<Renderer>(); if (!IsCarcass) game.World.Forest.Paint(model.gameObject, look); if (IsTree && game.Setup.Winters && game.Assets.Has(Forest.Bare(look))) game.World.Forest.Paint(game.Assets.Spawn(Forest.Bare(look), model), look, true); if (!shown) SetShown(false, true); Resize();
        }

        /// <summary>After the first loads the tree falls. Its trunk lies there and gets shorter until all of the wood is gone.</summary>
        void Topple(Vector3 from) { Sounds.At("treefall", transform.position); felled = true; Wake(); var d = transform.position - from; d.y = 0; if (d.sqrMagnitude < .01f) d = Vector3.forward; fallAxis = Vector3.Cross(Vector3.up, d.normalized); fall = 0; enabled = true; }
        void Lie()
        {
            fall = -1; var way = Vector3.Cross(fallAxis, Vector3.up); if (shown) { for (int i = 0; i < 6; i++) game.Effects.Burst(transform.position + way * (2.5f + i * .9f) + Vector3.up * .8f, look.StartsWith("OakGold") ? new Color(.85f, .55f, .2f) : new Color(.42f, .58f, .25f), 5, 4); }
            CutUp();
        }
        void CutUp()
        {
            var way = Vector3.Cross(fallAxis, Vector3.up); if (model) Destroy(model.gameObject); stem = game.Assets.Spawn(look.StartsWith("Birch") ? "TrunkBirch" : "Trunk", transform).transform; stem.rotation = Quaternion.LookRotation(way); stem.position = transform.position + Vector3.up * .1f; model = game.Assets.Spawn("Stump", transform).transform; model.localScale = Vector3.one * size; body = stem.GetComponentInChildren<Renderer>(); Resize(); SetShown(shown, true);
        }

        /// <summary>A workplace: every worker has a fixed spot.</summary>
        public void SetupWorkplace(Game owner, Building building, ResourceKind kind, float speed, float radius, string verb, string tool, Stat? better, Vector3[] workSpots)
        {
            game = owner; Owner = building; Kind = kind; Amount = float.PositiveInfinity; rate = speed; workers = new Villager[workSpots.Length]; angles = new float[workSpots.Length]; spots = workSpots; Radius = radius; Title = building.Title; Verb = verb; Tool = tool; bonus = better; Position = transform.position; game.Nodes.Add(this);
        }

        public void Settle() { var p = game.Map.OnGround(transform.position); p.y -= IsCarcass || Kind == ResourceKind.Food ? .03f : .15f; transform.position = Position = p; if (planted >= 0) { game.World.Forest.Remove(planted); Plant(); } }
        public void SetShown(bool on, bool always = false) { if (shown == on && !always) return; shown = on; foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = on; }
        public bool TryBounds(out Bounds b) { b = default; if (!shown || Owner) return false; if (planted >= 0) { b = new Bounds(Position + Vector3.up * (high * size * .5f), new Vector3(4.4f, high, 4.4f) * size); return true; } if (body) b = body.bounds; return body; }
        void Resize() { if (stem) { stem.localScale = new Vector3(size, size, size * Mathf.Lerp(.22f, 1, Amount / (full * FallsAt))); return; } if (model) model.localScale = Vector3.one * (size * (.12f + .88f * Growth) * (Endless || Kind == ResourceKind.Wood ? 1 : Mathf.Lerp(.55f, 1, Amount / full))); }

        /// <summary>The places around it have changed.</summary>
        internal void Move(Vector3[] places) { if (places.Length == workers.Length) spots = places; }
        /// <summary>At a well between two houses some places can only be reached from the other side.</summary>
        bool Gets(Villager v, int i) => Owner.Hemmed == 0 || game.Map.Nav.FindPath(v.transform.position, spots[i], false, trip, null, .8f, v.Owner.Index) && game.Map.Nav.Arrives; static readonly System.Collections.Generic.List<Vector3> trip = new();
        /// <summary>Takes the free place that is closest to the villager.</summary>
        public bool Join(Villager v)
        {
            foreach (var w in workers) if (w == v) return true; if (!HasRoom) return false; int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < workers.Length; i++) if (!workers[i]) { float d = spots != null ? Game.Flat(spots[i], v.transform.position) : i; if (Owner && Owner.Hemmed != 0 && !Gets(v, i)) d += 1000; if (d < bd) { bd = d; best = i; } }
            workers[best] = v; angles[best] = float.NaN; return true;
        }
        /// <summary>The felled tree is cut up where it lies.</summary>
        public bool Felled => felled;
        public Vector3 PlaceAt(int i) => spots[i];
        public int PlaceOf(Villager v) => System.Array.IndexOf(workers, v);
        public void Leave(Villager v) { if (Owner && Owner.Field) Owner.Field.Leave(v); for (int i = 0; i < workers.Length; i++) if (workers[i] == v) workers[i] = null; }
        public Vector3? SpotOf(Villager v) { if (spots != null) for (int i = 0; i < workers.Length; i++) if (workers[i] == v) return spots[i]; return null; }

        /// <summary>Where to stand: on the side the villager comes from, or beside a colleague who is already there.</summary>
        public Vector3 StandFor(Villager v, Vector3 from)
        {
            int me = System.Array.IndexOf(workers, v); from -= transform.position; float want = Mathf.Atan2(from.z, from.x), apart = Mathf.Min(1.1f, 1.7f / (Radius + .7f)); Vector3 At(float a) => transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (Radius + .75f);
            for (int k = 0; k < 14; k++)
            {
                float a = want + (k + 1) / 2 * (k % 2 == 0 ? apart : -apart) * .6f; bool free = true; for (int i = 0; i < workers.Length; i++) if (i != me && workers[i] && !float.IsNaN(angles[i]) && Mathf.Abs(Mathf.DeltaAngle(angles[i] * Mathf.Rad2Deg, a * Mathf.Rad2Deg)) < apart * 50) { free = false; break; }
                var p = At(a); if (!free || game.Map.HeightAt(p) < .4f || (game.Map.Nav.PushOut(p, .3f) - p).sqrMagnitude > .01f) continue; if (me >= 0) angles[me] = a; return p;
            }
            if (me >= 0) angles[me] = want; return At(want);
        }

        /// <summary>Saplings grow. Returns true once nothing changes any more.</summary>
        public bool Live(float dt) { Growth = Mathf.Min(1, Growth + dt / 55); Resize(); if (Growth < 1) return false; if (IsTree) Plant(); return true; }

        /// <summary>A visible hit: the tree shakes and chips fly.</summary>
        public void Hit(Vector3 worker)
        {
            if (IsTree && shown) Wake(); shake = 1; enabled = !Owner; if (Owner) return;
            var at = Vector3.MoveTowards(transform.position, worker, Radius) + Vector3.up * 1.3f; if (Kind == ResourceKind.Wood) game.Effects.Burst(at, new Color(.86f, .66f, .4f), 4, 3.5f); else if (Kind == ResourceKind.Stone) game.Effects.Burst(at, new Color(.7f, .7f, .72f), 4, 3.5f); else if (Kind == ResourceKind.Gold) game.Effects.Burst(at, new Color(1, .8f, .3f), 4, 3.5f);
        }

        void Update()
        {
            if (fall >= 0) { fall += Time.deltaTime; float k = Mathf.Clamp01(fall / 1.35f), a2 = 88 * k * k * k; model.rotation = Quaternion.AngleAxis(a2, fallAxis) * Quaternion.Euler(0, turn, 0); if (k >= 1) Lie(); return; }
            if (!model || shake <= 0 || IsCarcass || felled) { enabled = false; return; } shake = Mathf.Max(0, shake - Time.deltaTime * 3); float a = Mathf.Sin(shake * 18) * shake * (Kind == ResourceKind.Wood ? 2.2f : Kind == ResourceKind.Food ? 3 : .6f); model.localRotation = Quaternion.Euler(a, 0, a * .6f);
        }

        const float FallsAt = .8f;
        public float Take(float wanted)
        {
            if (Amount <= 0) return 0; // a colleague took the last piece
            float got = Mathf.Min(wanted, Amount); Amount -= got; if (IsTree && !felled && shown && Amount < full * FallsAt) { Vector3 at = default; int n = 0; foreach (var w in workers) if (w) { at += w.transform.position; n++; } Topple(n > 0 ? at / n : transform.position + Vector3.back); } if (!Endless) Resize();
            if (Amount <= 0) { if (IsTree) game.AddDecor(new DecorSpawn("Stump", Position, size, turn)); Remove(); }
            return got;
        }

        /// <summary>After loading: a felled tree lies there again, a half empty deposit is smaller.</summary>
        public void Restored() { if (felled) { Wake(); CutUp(); } else if (model) Resize(); }

        public void Remove() { Amount = 0; if (planted >= 0) game.World.Forest.Remove(planted); planted = -1; if (trunk >= 0) game.Map.Nav.RemoveTrunk(trunk); trunk = -1; if (rock) game.Map.Nav.BlockRound(transform.position, Radius, false); rock = false; game.Used(this); Destroy(gameObject); }
    }
}
