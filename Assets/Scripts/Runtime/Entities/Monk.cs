using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Heals, wins over enemies, prays for faith and carries relics home.</summary>
    public sealed partial class Monk : Unit
    {
        enum Task { Idle, Walk, Heal, Convert, Pray, Fetch, Carry }
        Task task; Unit patient; Unit sinner; Building temple; Relic relic; float look, effect, rest; int slot = -1; Vector3 post;
        public Relic Carrying { get; private set; }
        public float Conversion { get; private set; } // 0 to 1
        public Unit Converting => task == Task.Convert ? sinner : null;
        public bool IsPraying => task == Task.Pray && temple.Here() && !IsMoving && temple.Foot.Distance(transform.position) < 3;
        public bool IsIdle => task == Task.Idle && !IsBoarding && Present && Errands.Count == 0;
        public float Rest => rest;
        public Building Temple => task == Task.Pray ? temple : null;

        protected override void Prepare() => post = transform.position;
        protected override void DropOrders() { if (temple) temple.StopPraying(this); temple = null; patient = sinner = null; relic = null; Conversion = 0; task = Task.Idle; Pace = null; StopBoarding(); }
        public void Stop() { DropOrders(); Halt(); post = transform.position; }
        public void MoveTo(Vector3 p) { DropOrders(); if (Route(p)) task = Task.Walk; post = p; }
        public void HealUnit(Unit u) { DropOrders(); patient = u; task = Task.Heal; }
        public static bool CanConvert(Entity e) => e is Unit { Present: true } u && u.Class is not (UnitClass.Ship or UnitClass.Myth or UnitClass.Animal);
        public bool Convert(Unit u) { if (!CanConvert(u) || u.Owner == Owner) return false; DropOrders(); sinner = u; task = Task.Convert; return true; }
        public bool Pray(Building b) { if (!b.Here() || !b.Complete || !b.Info.Prayers || b.Owner != Owner) return false; DropOrders(); if (!b.StartPraying(this, out slot)) return false; temple = b; task = Task.Pray; place = b.Foot.Slot(slot, 1.1f); Route(place); return true; }
        /// <summary>Where this monk kneels.</summary>
        public Vector3 Prayer => place; Vector3 place; static readonly System.Collections.Generic.List<Vector3> way = new();
        public void Fetch(Relic r) { DropOrders(); relic = r; task = Task.Fetch; if (r) Route(r.transform.position); }
        public bool BringRelic(Building b) { if (!Carrying || !b.Here() || !b.Complete || !b.Info.Prayers || b.Owner != Owner) return false; DropOrders(); temple = b; task = Task.Carry; RouteTo(b); return true; }
        protected override void Ashore(Vector3 goal) => task = Task.Walk;
        public override void ChangeOwner(Player owner) { DropOrders(); base.ChangeOwner(owner); }
        public override void Fall() { if (temple) temple.StopPraying(this); if (Carrying) Carrying.Drop(transform.position); Carrying = null; }

        public override void Tick(float dt)
        {
            Cool(dt); if (Carrying) Carrying.transform.position = transform.position; rest = Mathf.Max(0, rest - dt); if (TickBoarding(dt)) return; effect -= dt; if (Errands.Count > 0 && (task == Task.Idle || IsPraying) && NextErrand()) return;
            switch (task)
            {
                case Task.Walk: if (Advance(dt)) { task = Task.Idle; post = transform.position; Pace = null; } break;
                case Task.Pray: if (!temple.Here()) { Stop(); break; } if (Advance(dt)) { Face(temple.Foot.Edge(transform.position, 0)); if (IsPraying) { Owner.Stock.Add(ResourceKind.Faith, Balance.PrayerFaith * Owner.Of(Stat.Faith) * dt); Glow(transform.position, .9f, new Color(1, .9f, .5f)); } else Stop(); } break;
                case Task.Fetch:
                    if (!relic || relic.Carrier || relic.Home) { Stop(); break; }
                    if (Game.Flat(transform.position, relic.transform.position) < 3) { Carrying = relic; relic.Take(this); Game.Notify(Owner, "Your monk carries a relic. Bring it to a temple."); Game.Spread(Owner, " has found a relic."); DropOrders(); var t = Game.NearestTemple(Owner, transform.position); if (t) BringRelic(t); }
                    else if (Advance(dt)) Stop(); break;
                case Task.Carry: if (!Carrying || !temple.Here()) { Stop(); break; } if (Advance(dt)) { if (temple.Foot.Distance(transform.position) < 4) { temple.Keep(Carrying); Carrying = null; } var b = temple; Stop(); if (!Carrying) Pray(b); } break;
                case Task.Heal: if (!patient.Here() || patient.Owner != Owner || patient.Life >= 1) { patient = null; task = Task.Idle; Halt(); } else Mend(patient, dt); break;
                case Task.Convert: Preach(dt); break;
                default: // look after wounded people nearby
                    if ((look -= dt) < 0) { look = .8f; patient = Game.Wounded(this, post, 26); }
                    if (patient.Here() && patient.Life < 1 && patient.Owner == Owner) Mend(patient, dt); else { patient = null; if (Game.Flat(transform.position, post) > 5) { if (!IsMoving) { Route(post); if (Game.Flat(Destination, transform.position) < 2) post = transform.position; } Advance(dt); } else if (IsMoving) Advance(dt); }
                    break;
            }
        }

        void Mend(Unit u, float dt)
        {
            if (u.Distance(transform.position) > Balance.HealRange * .8f) { if (!IsMoving || (look -= dt) < -1) { look = 0; RouteTo(u); } Advance(dt); return; }
            Halt(); Face(u.transform.position); u.Heal(Balance.HealPerSecond * Owner.Of(Stat.Healing) * dt); Glow(u.transform.position, .5f, new Color(.6f, 1, .6f)); struckAt = Game.Clock;
        }

        void Preach(float dt)
        {
            if (!sinner.Here() || sinner.Owner == Owner) { Stop(); return; }
            if (rest > 0) { if (sinner.Distance(transform.position) < Balance.ConvertRange) { Halt(); return; } }
            if (sinner.Distance(transform.position) > Balance.ConvertRange + (Conversion > 0 ? 6 : 0)) { Conversion = 0; if (!IsMoving || (look -= dt) < 0) { look = .8f; RouteTo(sinner); if (Game.Flat(Destination, transform.position) < 1) { Stop(); return; } } Advance(dt); return; }
            Halt(); Face(sinner.transform.position); struckAt = Game.Clock; Conversion += dt / Balance.ConvertSeconds * Owner.Of(Stat.Converting) * (sinner is Monk ? .6f : 1); Glow(sinner.transform.position, .3f, new Color(1, .85f, .3f)); if (Conversion < 1) return;
            var won = sinner; rest = Balance.ConvertPause; Stop(); Game.Convert(won, Owner);
        }

        void Glow(Vector3 at, float every, Color c) { if (effect > 0) return; effect = every; if (Shown) Game.Effects.Rise(at + Vector3.up * 1.2f, c, 3); }

        /// <summary>What one sees this monk do right now.</summary>
        public Act Doing => IsPraying ? Act.Pray : Game.Clock - struckAt < .5f ? task == Task.Convert ? Act.Preach : Act.Bless : Act.None;
        protected override void Describe(ref Mood m) => m.Act = Doing;

        public string Status => IsBoarding ? "Going on board" : Aboard ? "On board" : task switch { Task.Walk => "Walking", Task.Heal => "Healing", Task.Convert => rest > 0 ? $"Gathering strength, {Mathf.CeilToInt(rest)} s" : $"Preaching to an enemy, {Conversion * 100:0}%", Task.Pray => IsPraying ? "Praying for faith" : "Walking to the temple", Task.Fetch => "Fetching a relic", Task.Carry => "Bringing the relic home", _ => patient ? "Healing" : rest > 0 ? $"Resting, {Mathf.CeilToInt(rest)} s" : "Looks after the wounded" };
    }

    /// <summary>A holy treasure from old times. It gives faith and gold to whoever keeps it in a temple.</summary>
    public sealed partial class Relic : MonoBehaviour
    {
        public Monk Carrier { get; private set; }
        public Building Home { get; private set; }
        Transform model; GameObject shrine; [Unsaved] bool shown = true;
        /// <summary>Where the shrine stands, also when the relic is gone.</summary>
        [field: Unsaved] public Vector3 Shrine { get; private set; }
        public void Setup(Game game, Vector3 at) { transform.position = Shrine = at; shrine = game.Assets.Spawn("Shrine", transform); shrine.transform.SetParent(transform.parent, true); model = game.Assets.Spawn("Relic", transform).transform; model.localPosition = Vector3.up * .8f; }
        public void Take(Monk m) { Carrier = m; }
        public void Drop(Vector3 at) { Carrier = null; Home = null; transform.position = at; }
        public void Rest(Building b) { Carrier = null; Home = b; transform.position = b.transform.position + b.transform.forward * (b.Info.Foot.y + .8f - b.Info.FootBack); }
        public void SetShown(bool explored, bool visible) { if (shrine.activeSelf != explored) shrine.SetActive(explored); shown = Carrier ? visible : explored; if (model.gameObject.activeSelf != shown) model.gameObject.SetActive(shown); }
        void Update() { if (!shown) return; model.localPosition = new Vector3(0, Carrier ? 4.3f : Home ? 1.6f : .85f + Mathf.Sin(Time.time * 1.6f) * .12f, 0); model.localRotation = Quaternion.Euler(0, Time.time * 25 % 360, 0); model.localScale = Vector3.one * (Carrier ? .7f : 1); }
    }
}
