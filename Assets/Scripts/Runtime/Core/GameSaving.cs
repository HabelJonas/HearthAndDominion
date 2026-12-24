using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What the person at the screen had in front of them.</summary>
    public sealed class Outlook { public Vector3 Pivot; public float Yaw = 25, Distance = 95; public int Goal; public List<Entity> Selection = new(); public Entity[][] Groups; }

    /// <summary>
    /// Writes the whole match down and builds it up again. First everything that stands in the world is made anew (Skeleton), then every object gets
    /// its fields back (see SavedType). The land comes from the seed and from the list of places that were levelled.
    /// </summary>
    public sealed partial class Game
    {
        struct NodePart { public NodeSpawn Spawn; public float Growth, Size, Turn; }
        struct HousePart { public int Side, Id; public BuildingKind Kind; public bool Complete; public Vector3 At; public Quaternion Turn; public float Length; }
        /// <summary>Look: the people this unit once came from. Whoever was won over keeps clothes and weapons.</summary>
        struct UnitPart { public int Side, Id; public UnitKind Kind; public CivKind Look; public AnimalKind? Beast; public Vector3 At; public Quaternion Turn; }
        struct RelicPart { public Vector3 Shrine, At; }
        struct CratePart { public ResourceKind Kind; public int Amount; public Vector3 At; }
        sealed class Skeleton
        {
            public MatchSetup Setup; public float[] Land; public List<(Vector3 center, float radius, float height)> Works; public List<Age> Ages; public List<DecorSpawn> Decor;
            public List<HousePart> Houses; public List<UnitPart> Units; public List<NodePart> Nodes; public List<RelicPart> Relics; public List<CratePart> Crates;
        }

        /// <summary>Asks the camera, the selection and the goals to note where they are.</summary>
        public event Action<Outlook> Noting;
        /// <summary>Filled when this match comes out of a saved game.</summary>
        [field: Unsaved] public Outlook Outlook { get; private set; }

        IEnumerable<Building> Houses => Sides.SelectMany(p => p.Entities).OfType<Building>().Where(b => b);
        IEnumerable<Unit> Units => Sides.SelectMany(p => p.Entities).OfType<Unit>().Where(u => u);
        /// <summary>Everything other things can point at, always in the same order.</summary>
        IEnumerable<object> Actors()
        {
            yield return this; foreach (var p in Sides) yield return p; yield return eyes[0]; if (Setup.Versus) yield return eyes[1]; yield return World.Paths;
            foreach (var b in Houses) { yield return b; yield return b.Foot; if (b.Source) yield return b.Source; if (b.Field) yield return b.Field; }
            foreach (var u in Units) yield return u; foreach (var n in Nodes) if (!n.Owner) yield return n; foreach (var r in Relics) yield return r; foreach (var f in Flotsam) yield return f;
        }
        static IEnumerable<(Type type, List<object> rows)> Tables(IEnumerable<object> actors) => actors.Where(a => a is not Footprint).GroupBy(a => a.GetType()).Select(g => (g.Key, g.ToList()));

        public Outlook Note() { var o = new Outlook(); Noting?.Invoke(o); return o; }
        /// <summary>Call this between two steps of the game, never inside of one.</summary>
        public byte[] Save()
        {
            var outlook = Note(); int Side(Entity e) => e.Owner.Index;
            var bones = new Skeleton
            {
                Setup = Setup, Land = Map.Sample, Works = Map.Works, Ages = Players.ConvertAll(p => p.Age), Decor = decor.ConvertAll(d => d.what),
                Houses = Houses.Select(b => new HousePart { Side = Side(b), Id = b.Id, Kind = b.Kind, Complete = b.Complete, At = b.transform.localPosition, Turn = b.transform.localRotation, Length = b.Length }).ToList(),
                Units = Units.Select(u => new UnitPart { Side = Side(u), Id = u.Id, Kind = u.Kind, Look = LookOf(u), Beast = u is Animal a ? a.Animal_ : null, At = u.transform.localPosition, Turn = u.transform.localRotation }).ToList(),
                Nodes = Nodes.Where(n => !n.Owner).Select(n => new NodePart { Spawn = n.Spawn, Growth = n.Growth, Size = n.Lying.size, Turn = n.Lying.turn }).ToList(),
                Relics = Relics.ConvertAll(r => new RelicPart { Shrine = r.Shrine, At = r.transform.localPosition }), Crates = Flotsam.ConvertAll(f => new CratePart { Kind = f.Kind, Amount = f.Amount, At = f.transform.localPosition })
            };
            var to = new SaveWriter(); to.Put(bones); var actors = Actors().ToList(); foreach (var a in actors) to.Introduce(a); var tables = Tables(actors).ToList(); to.Put(tables.Count); foreach (var (type, rows) in tables) to.Rows(type, rows); to.Put(outlook); return to.ToArray();
        }
        /// <summary>The people somebody comes from. Those who have been won over keep their looks and their language.</summary>
        internal static CivKind LookOf(Unit u) { if (u is Animal) return default; foreach (var c in Civilization.All) if (ReferenceEquals(c[u.Kind], u.Info)) return c.Kind; return u.Owner.Civ.Kind; }

        /// <summary>Goes on with a saved match. Throws when the data makes no sense; then this scene is of no use any more.</summary>
        public void Resume(byte[] data)
        {
            var from = new SaveReader(data, this); var bones = from.Get<Skeleton>(); Setup = bones.Setup; Map = new IslandMap(Setup.Seed, Setup.Peoples);
            for (int i = 0; i < Map.Sample.Length; i++) if (bones.Land.Length != Map.Sample.Length || Mathf.Abs(Map.Sample[i] - bones.Land[i]) > .05f) throw new InvalidOperationException("The islands of this game have changed since then.");
            foreach (var (center, radius, height) in bones.Works) Map.Flatten(center, radius, height); Build(); for (int i = 0; i < Players.Count; i++) Players[i].Age = bones.Ages[i];
            Player Side(int i) => i < Players.Count ? Players[i] : Wild;
            foreach (var h in bones.Houses) { lastId = h.Id - 1; var b = Spawn<Building>(Balance.Buildings[h.Kind].Name, Side(h.Side), h.At); b.transform.localRotation = h.Turn; b.Setup(h.Kind, h.Length); if (h.Complete) b.Furnish(); b.Block(true); }
            foreach (var u in bones.Units) { lastId = u.Id - 1; Unit made = u.Beast is { } beast ? Animal.Revive(this, beast, u.At) : SpawnUnit(Side(u.Side), u.Kind, u.At, Civilization.Of(u.Look)[u.Kind]); made.transform.localRotation = u.Turn; }
            foreach (var n in bones.Nodes) if (n.Size > 0) AddCarcass(n.Spawn, (n.Size, n.Turn), null); else AddNode(n.Spawn, n.Growth);
            foreach (var r in bones.Relics) AddRelic(r.Shrine).transform.localPosition = r.At; foreach (var c in bones.Crates) AddFlotsam(c.At, c.Kind, c.Amount); foreach (var d in bones.Decor) AddDecor(d);

            var actors = Actors().ToList(); foreach (var a in actors) from.Introduce(a); var tables = Tables(actors).ToList(); if (from.Get<int>() != tables.Count) throw new System.IO.InvalidDataException("Something is missing in this match."); foreach (var (type, rows) in tables) from.Rows(type, rows); Outlook = from.Get<Outlook>();
            foreach (var p in Sides) p.Recount(); World.Paths.Restored(); foreach (var a in actors) if (a is Entity e) e.Restored(); else if (a is ResourceNode n) n.Restored(); foreach (var s in shots) s.Body = Missile(s.Model, s.Owner); sources.Clear(); foreach (var n in Nodes) if (!n.Owner) sources[n.Id] = n; if (IsReplica) Outlook = Replica.Begin(this); Open();
        }

        /// <summary>A match to go on with as soon as the scene is loaded again.</summary>
        public static byte[] Pending;
        /// <summary>Why the last match could not be loaded, for the start menu.</summary>
        public static string LoadProblem;
        void Start()
        {
            if (Pending is not { } match) return; Pending = null; try { if (Session.Current) Session.Current.Prepare(this); Resume(match); if (!IsReplica && Setup.Versus && !(Session.Current && Session.Current.IsHost)) Occupy(1, false); if (!IsReplica) { var next = Setup.Copy(); next.Seed = 0; next.Versus = next.ComputerControlsHuman = false; next.Goods = true; next.Winters = MatchSetup.Next.Winters; MatchSetup.Next = next; } }
            catch (Exception e) { Debug.LogWarning("Loading failed: " + e); LoadProblem = e is InvalidOperationException ? e.Message : "This game cannot be loaded."; if (IsReplica && Session.Current) { LoadProblem = null; Session.Current.Fail("The match of your friend cannot be shown here. Do you both have the same version of the game?"); } UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex); }
        }

        /// <summary>For the test that nobody forgets a field.</summary>
        public static List<string> UnsavableFields() => SavedType.Problems(typeof(Skeleton), typeof(Outlook), typeof(Game), typeof(Player), typeof(Building), typeof(Villager), typeof(Soldier), typeof(Monk), typeof(Ship), typeof(Animal), typeof(ResourceNode), typeof(Relic), typeof(Flotsam), typeof(Field), typeof(FogOfWar), typeof(Paths));
    }
}
