using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Siege weapons: where their shots start, and how a siege tower brings people over a wall.</summary>
    public sealed partial class Soldier
    {
        Building berth; float entry, lowered, flank;
        /// <summary>The wall on which the bridge of this tower lies.</summary>
        public Building Docked { get; private set; }
        /// <summary>At a wall, or on the way to one.</summary>
        public bool Docks => Docked || berth;
        /// <summary>From the middle of the wall to the middle of the tower.</summary>
        const float Beside = 4.6f;
        public override bool Crowds => base.Crowds && !Docked;
        public bool IsSiege => Class == UnitClass.Siege;

        protected override void DropOrders() { base.DropOrders(); berth = Docked = null; }
        public override void Assault(Entity e) { if (!Info.Docks) { base.Assault(e); return; } if (e is Building { Info: { Walk: > 0 } } wall && wall.Here()) Dock(wall); else if (e.Here()) MoveTo(e.transform.position); }
        /// <summary>Rolls up to a wall and lets down the bridge. Beside a tower, a gate or a corner there is no room for it, then it takes the closest piece where there is.</summary>
        public bool Dock(Building wall) { detoured = 0; return FindBerth(wall); }
        [Unsaved] int detoured;
        bool FindBerth(Building wall)
        {
            DropOrders(); lowered = 0; float side = wall.Foot.Inside(transform.position).y < 0 ? -1 : 1; var from = transform.position; foreach (var piece in Game.BerthsAt(wall)) for (int i = 0; i < 2; i++) // at the end of a wall the other side can be the one to come from
            {
                berth = piece; flank = i == 0 ? piece == wall ? side : piece.Foot.Inside(from).y < 0 ? -1 : 1 : -flank; var at = BerthAt(out var turn); if (Game.Roomy(piece, at, turn) && !Taken(at) && Route(at) && !(Shut && Game.Flat(Destination, at) > 1.6f)) return true;
            }
            berth = null; Halt(); return false;
        }
        /// <summary>Another machine of your own stands there, or is on its way there.</summary>
        bool Taken(Vector3 at) { foreach (var e in Owner.Entities) if (e is Soldier { IsSiege: true, Present: true } s && s != this && Game.Flat(s.berth ? s.BerthAt(out _) : s.transform.position, at) < (s.IsMoving && !s.berth ? 0 : 4.4f)) return true; return false; }
        Vector3 BerthAt(out Quaternion turn) { var f = berth.Foot; var l = f.Inside(transform.position); float side = flank, half = berth.Info.Part == WallPart.Gate ? 1.2f : 0; turn = Quaternion.LookRotation(-side * f.Forward); return f.World(Mathf.Clamp(l.x, -half, half), side * (f.Z - 1.55f + Beside)); }
        /// <summary>True while the tower has something to do at a wall.</summary>
        bool TickDock(float dt)
        {
            entry -= dt; if (Docked) { if (Docked.Here()) return Errands.Count == 0; Docked = null; Stop(); return false; } if (berth is null || IsBoarding) return false; if (!berth.Here()) { berth = null; Stop(); return false; }
            var at = BerthAt(out var turn); if (Game.Flat(transform.position, at) > 1.6f) { if (Advance(dt) && Game.Flat(transform.position, at) > 1.6f && !(detoured++ < 3 && FindBerth(berth))) { Game.Notify(Owner, "The siege tower cannot get to this wall."); berth = null; } return true; }
            Halt(); var p = Vector3.MoveTowards(transform.position, new Vector3(at.x, transform.position.y, at.z), 1.5f * dt); transform.position = Place(p); transform.rotation = Quaternion.RotateTowards(transform.rotation, turn, 60 * dt); if (Game.Flat(p, at) > .05f || Quaternion.Angle(transform.rotation, turn) > 1) return true;
            if ((lowered += dt) < 1.6f) return true; Docked = berth; berth = null; post = transform.position; Game.Notify(Owner, "The bridge is down. Your troops can climb over the wall."); return true;
        }
        /// <summary>One after the other.</summary>
        public bool LetIn() { if (entry > 0) return false; entry = .7f; return true; }
        /// <summary>The bridge comes down as soon as the tower stands at the wall.</summary>
        bool Lowers => Docked || berth && lowered > 0;

        bool German => Info.Model.StartsWith("German");
        protected override Vector3 Muzzle => !IsSiege ? base.Muzzle : transform.position + transform.rotation * (Kind == UnitKind.Ballista ? new Vector3(0, 2.4f, 1.8f) : German ? new Vector3(0, 11, 1.5f) : new Vector3(0, 5.2f, 1));
        protected override float TurnRate => IsSiege ? 75 : base.TurnRate;
        [Unsaved] bool? bridged; protected override void Describe(ref Mood m) { base.Describe(ref m); m.Docked = Lowers; if (Info.Docks && bridged == false && Lowers) Sounds.At("bridge", transform.position); bridged = Lowers; }
    }

    public sealed partial class Game
    {
        /// <summary>Where a siege tower could lean on this wall: here, or on the pieces that follow to both sides, the closest first. Corners come last, because their front looks to two sides.</summary>
        internal System.Collections.Generic.IEnumerable<Building> BerthsAt(Building wall)
        {
            var all = new System.Collections.Generic.List<Building> { wall }; for (int i = 0, far = 0; far < 5 && i < all.Count; far++) for (int end = all.Count; i < end; i++) foreach (var o in TopsBeside(all[i])) if (o.Info.Walk > 0 && !all.Contains(o)) all.Add(o); foreach (var b in all) if (b.Even) yield return b; foreach (var b in all) if (!b.Even) yield return b;
        }
        /// <summary>Does a siege tower fit here, without standing in a building or in a tower beside it?</summary>
        internal bool Roomy(Building wall, Vector3 at, Quaternion turn)
        {
            if (Map.Nav.InWall(at, 0, null, wall.Owner.Index)) return false; var foot = new Footprint(at, turn, new BuildingInfo { Foot = new Vector2(2.1f, 2.3f) }, true); foreach (var p in Players) foreach (var b in p.Buildings) if (b != wall && Flat(b.transform.position, at) < 30 && b.Foot.Overlaps(foot, 0)) return false; return true;
        }
        /// <summary>A siege tower at a wall whose bridge leads closer to the goal.</summary>
        internal Soldier BridgeFor(Unit u, Vector3 from, Vector3 goal, Footprint to)
        {
            Soldier best = null; float bd = float.MaxValue; foreach (var e in u.Owner.Entities)
            {
                if (e is not Soldier { Docked: not null } s || !s.Here()) continue; Vector3 a = Unit.BeforeBridge(s), b = Unit.BehindBridge(s); if (!Map.Nav.FindPath(from, a, false, bridgeWay, null, .8f, u.Owner.Index) || !Map.Nav.Arrives || !Map.Nav.FindPath(b, goal, false, bridgeWay, to, .8f, u.Owner.Index) || !Map.Nav.Arrives) continue; float d = Flat(from, a) + Flat(b, goal); if (d < bd) { bd = d; best = s; }
            }
            return best;
        }
        [Unsaved] readonly System.Collections.Generic.List<Vector3> bridgeWay = new();
    }
}
