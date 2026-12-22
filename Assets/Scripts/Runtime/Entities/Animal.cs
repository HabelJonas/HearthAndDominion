using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    public enum AnimalKind { Deer, Boar, Wolf }

    /// <summary>A family of animals around one place. It grows back as long as two of them are left.</summary>
    public sealed class Herd
    {
        public readonly AnimalKind Kind; public readonly Vector3 Home; public readonly int Full; public readonly List<Animal> Members = new(); float timer; readonly Game game; bool lost;
        public Herd(Game game, AnimalKind kind, Vector3 home, int count) { this.game = game; Kind = kind; Home = home; Full = count + (kind == AnimalKind.Deer ? 3 : 1); for (int i = 0; i < count; i++) Add(i); }

        void Add(int i)
        {
            float a = i * 2.4f + Home.x, d = 2 + i * 1.3f; var p = Home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d; if (!game.Map.Nav.NearestOn(p, Home, 25, out p)) return;
            var animal = game.Spawn<Animal>(Kind.ToString(), game.Wild, game.Map.OnGround(p)); animal.Join(this); animal.Setup(default, Animal.Infos[Kind]); Members.Add(animal); game.Echo?.Born(animal);
        }

        public void Tick(float dt)
        {
            Members.RemoveAll(m => !m || !m.Alive); if (Members.Count >= Full) return;
            float faster = 1; var island = game.Map.IslandAt(Home); foreach (var p in game.Players) if (p.Home && game.Map.IslandAt(p.Home.transform.position) == island) faster = Mathf.Max(faster, p.Of(Stat.Breeding));
            timer += dt * faster; if (timer < Balance.HerdSeconds * (Kind == AnimalKind.Deer ? 1 : 2.5f) * (Members.Count < 2 ? 4 : 1)) return; timer = 0;
            if (Members.Count == 0) foreach (var p in game.Players) foreach (var b in p.Buildings) if (Game.Flat(b.transform.position, Home) < 45) return; // they do not come back into a town
            Add(game.Roll(8));
        }
    }

    /// <summary>Deer flee, boars defend themselves and wolves hunt people. Dead animals leave meat.</summary>
    public sealed partial class Animal : Unit
    {
        static UnitInfo Beast(string name, float health, float attack, float speed, float scale) => new() { Name = name, Model = name, Legs = 4, Class = UnitClass.Animal, Health = health, Attack = attack, Speed = speed, Scale = scale, People = 0, Size = 1.6f, Sight = 0, Range = 1.7f, Interval = 1.4f };
        public static readonly Dictionary<AnimalKind, UnitInfo> Infos = new() { [AnimalKind.Deer] = Beast("Deer", 26, 0, 8.6f, 1.15f), [AnimalKind.Boar] = Beast("Boar", 80, 8, 7.2f, 1.35f), [AnimalKind.Wolf] = Beast("Wolf", 48, 6, 8.8f, 1.2f) };

        public Herd Herd { get; private set; }
        public AnimalKind Animal_ => Herd.Kind;
        public ResourceNode Carcass { get; private set; }
        /// <summary>Attacks people on its own, or is fighting right now.</summary>
        public bool Dangerous => Alive && (Animal_ == AnimalKind.Wolf || foe);
        public float Meat => Animal_ switch { AnimalKind.Deer => Balance.DeerMeat, AnimalKind.Boar => Balance.BoarMeat, _ => Balance.WolfMeat };
        Vector3 graze; float wait, fear, look; Unit foe; bool walking;
        protected override float Speed => fear > 0 || foe ? Info.Speed : 1.7f;
        protected override float TurnRate => fear > 0 || foe ? 500 : 160;
        /// <summary>Brings an animal of a saved game back.</summary>
        public static Animal Revive(Game game, AnimalKind kind, Vector3 at) { var a = game.Spawn<Animal>(kind.ToString(), game.Wild, at); a.Setup(default, Infos[kind]); return a; }
        public void Join(Herd herd) { Herd = herd; graze = transform.position; wait = Noise.Hash(Id, 2, 9) * 6; }

        protected override void OnHurt(Entity by)
        {
            foreach (var m in Herd.Members) if (m.Here()) if (Animal_ == AnimalKind.Deer) m.Flee(by ? by.transform.position : transform.position); else if (by is Unit u && Game.Flat(m.transform.position, transform.position) < 16) m.foe = u;
        }
        void Flee(Vector3 from)
        {
            if (fear > 2.5f) return; fear = 4; var d = transform.position - from; d.y = 0; d = d.sqrMagnitude < .1f ? transform.forward : d.normalized;
            for (int i = 0; i < 7; i++) { var p = transform.position + Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? 38 : -38), 0) * d * 17; if (Game.Map.HeightAt(p) > 1.5f && Game.Map.Nav.IsWalkable(p) && Game.Map.Nav.SameRegion(p, transform.position)) { Route(p); return; } }
        }

        public override void Tick(float dt)
        {
            Cool(dt);
            if (fear > 0) { fear -= dt; if (Advance(dt)) fear = Mathf.Min(fear, .5f); if (fear <= 0) { graze = transform.position; Halt(); } return; }
            if (Animal_ == AnimalKind.Wolf && !foe && (look -= dt) < 0) { look = .7f; if (Game.Flat(transform.position, Herd.Home) < 20) foe = Game.NearestPrey(transform.position, 14); }
            if (foe) { if (foe.Here() && Game.Flat(transform.position, Herd.Home) < 38 && Engage(foe, dt)) return; foe = null; Halt(); graze = Herd.Home; look = 6; }
            if (IsMoving) { Advance(dt); return; }
            if ((wait -= dt) > 0) return; wait = 3 + Game.Roll(90) * .1f; float a = Game.Roll(628) * .01f; var q = Herd.Home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (3 + Game.Roll(70) * .1f); if (Game.Map.HeightAt(q) > 1.7f && Game.Map.Nav.IsWalkable(q)) Route(q);
        }

        protected override void Describe(ref Mood m) => m.Calm = fear <= 0 && !foe && !IsMoving;
        public override void Fall() { Herd.Members.Remove(this); Carcass = Game.AddCarcass(this); }
    }
}
