using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Climbing a wall with a ladder, standing and walking on top, and going over the wall of an enemy on the bridge of a siege tower.</summary>
    public abstract partial class Unit
    {
        /// <summary>Where someone is who is not simply standing on the ground.</summary>
        protected enum Rung { Ground, Up, Top, Down, Over }
        protected Rung rung; int place; Building bound; Soldier bridge; readonly List<Vector3> stroll = new(); /// <summary>The piece somebody is on after each point of the stroll.</summary>
        readonly List<Building> tops = new(); bool leaves, off; [Unsaved] GameObject ladder;
        /// <summary>The piece of wall someone climbs or stands on.</summary>
        public Building Wall { get; private set; }
        /// <summary>The piece where someone has a place on top, also while they are still on their way.</summary>
        public Building Bound => bound; public int PostAt => place;
        public bool OnTop => rung == Rung.Top;
        /// <summary>On a ladder or on a bridge: no time for anything else.</summary>
        public bool Climbs => rung is Rung.Up or Rung.Down or Rung.Over;
        /// <summary>Archers and hunters are of use up there.</summary>
        public bool CanMan => Class == UnitClass.Ranged || this is Villager { IsHunter: true };
        public bool Crosses(Building wall) => rung == Rung.Over && Wall == wall;
        /// <summary>On the bridge of a siege tower.</summary>
        public bool Crossing => rung == Rung.Over;
        /// <summary>Hits only from far away, or from someone who stands up there as well.</summary>
        public bool OutOfHand => rung is Rung.Top or Rung.Over;

        // ---------- going up ----------
        /// <summary>Climbs a wall and stays on top. False when there is no place or no way up.</summary>
        public bool Man(Building wall)
        {
            if (!CanMan || !wall.Here() || !wall.Complete || wall.Info.Walk <= 0 || wall.Owner != Owner) return false; tried.Clear(); for (int i = 0; i < 6; i++) { var free = Game.FreeWall(this, wall, transform.position, tried); if (!free) break; if (Mount(free)) return true; tried.Add(free); } return false;
        }
        static readonly List<Building> tried = new();
        bool Mount(Building wall)
        {
            int free = wall.FreePost(this, bound == wall ? wall.Post(place) : transform.position); DropOrders(); if (bound && bound != wall) bound.Release(this); bound = wall; place = free; wall.Expect(this); leaves = off = false;
            if (rung == Rung.Top) { if (Walk()) return true; heading = wall.Post(place); towards = null; Descend(); leaves = false; return true; } if (rung != Rung.Ground) return true; return ToLadder();
        }
        /// <summary>To the foot of the ladder, on the side where one can get to.</summary>
        bool ToLadder()
        {
            var p = bound.Post(place); float side = bound.Foot.Inside(transform.position).y < 0 ? -1 : 1; for (int i = 0; i < 2; i++, side = -side) { var at = LadderFoot(bound, p, side); if (Game.Map.HeightAt(at) < .4f || Game.Map.Nav.InWall(at, .3f, null, Owner.Index)) continue; if (Route(at) && Game.Flat(Destination, at) < 1.6f) return true; } Halt(); Unbind(); return false;
        }
        static Vector3 LadderFoot(Building wall, Vector3 post, float side) { var l = wall.Foot.Inside(post); float x = wall.Info.Part == WallPart.Gate ? Mathf.Sign(l.x) * (wall.Foot.X - 1.6f) : Mathf.Clamp(l.x, .7f - wall.Foot.X, wall.Foot.X - .7f); return wall.Foot.World(x, side * (wall.Foot.Z + Foothold)); }
        const float Foothold = 1.35f;
        void Unbind() { if (bound) bound.Release(this); bound = null; }
        /// <summary>Along the tops of the walls to the new place. False when the walls do not hang together.</summary>
        bool Walk()
        {
            stroll.Clear(); tops.Clear(); if (Wall != bound) { var way = Game.AlongTheTop(Wall, bound); if (way.Count == 0) return false; for (int i = 0; i + 1 < way.Count; i++) { stroll.Add(Game.Between(way[i], way[i + 1])); tops.Add(way[i + 1]); } } stroll.Add(bound.Post(place)); tops.Add(bound); return true;
        }

        // ---------- coming down ----------
        void Descend() { leaves = true; stroll.Clear(); tops.Clear(); if (rung != Rung.Top) return; var l = Wall.Foot.Inside(LadderFoot(Wall, transform.position, 1)); stroll.Add(Wall.Foot.World(l.x, Wall.Foot.Inside(transform.position).y)); off = true; }
        /// <summary>Down on the side where the way goes on.</summary>
        float DownSide()
        {
            float best = float.MaxValue, side = -1; var goal = heading; if (Wall.Info.Part == WallPart.Gate) goal = Vector3.Lerp(transform.position, goal, .5f); for (int s = -1; s <= 1; s += 2) { var at = LadderFoot(Wall, transform.position, s); if (Game.Map.HeightAt(at) < .4f || Game.Map.Nav.InWall(at, .2f, null, Owner.Index)) continue; bool ok = Game.Map.Nav.FindPath(at, goal, false, probe, towards, .8f, Owner.Index); float d = 0; var p = at; foreach (var q in probe) { d += Game.Flat(p, q); p = q; } if (!ok || !Game.Map.Nav.Arrives) d += 5000 + Game.Flat(p, goal) * 10; if (d < best) { best = d; side = s; } } return side;
        }
        static readonly List<Vector3> probe = new(); Vector3 step0, step1; float climb;
        /// <summary>Puts up the ladder and starts to climb, up or down.</summary>
        void Mount(float side)
        {
            var here = transform.position; var l = Wall.Foot.Inside(here); var foot = LadderFoot(Wall, here, side); step0 = foot; step1 = Wall.Foot.World(Wall.Foot.Inside(foot).x, side * (Wall.Foot.Z - 1)); climb = rung == Rung.Up ? 0 : 1; Halt();
        }
        /// <summary>How high someone is on the ladder follows from how close they are to the wall. So a friend's computer sees the same without being told.</summary>
        float LadderHeight(Vector3 p) { float away = Mathf.Abs(Wall.Foot.Inside(p).y), k = Mathf.InverseLerp(Wall.Foot.Z + Foothold, Wall.Foot.Z - .05f, away); return Mathf.Lerp(Mathf.Max(-.6f, Game.Map.HeightAt(p)), Wall.Top, k); }

        // ---------- over the wall of an enemy ----------
        /// <summary>The way over the bridge: behind the tower, up inside of it, over the bridge and down on the other side. Each point says how far along, how high and how fast.</summary>
        static readonly (float z, float speed)[] Over = { (-3.6f, 1.6f), (-.6f, 1.6f), (2.3f, 5), (6.1f, 5), (7.2f, 1.3f), (8.6f, 1.3f) };
        internal static Vector3 BeforeBridge(Unit tower) => tower.transform.position - tower.transform.forward * 3.6f;
        internal static Vector3 BehindBridge(Unit tower) => tower.transform.position + tower.transform.forward * 8.6f;
        float OverHeight(Vector3 p) { float z = Vector3.Dot(p - bridge.transform.position, bridge.transform.forward), floor = bridge.transform.position.y, high = floor + 6.6f, top = Wall ? Wall.Top + .2f : high; return z < -.6f ? Mathf.Lerp(Game.FloorAt(p), high, Mathf.InverseLerp(-3.6f, -.6f, z)) : z < 2.3f ? high : z < 6.1f ? Mathf.Lerp(high, top, Mathf.InverseLerp(2.3f, 5.2f, z)) : Mathf.Lerp(top, Game.FloorAt(p), Mathf.InverseLerp(6.1f, 8.2f, z)); }
        /// <summary>At the end of the walk stands a siege tower: one after the other goes up.</summary>
        bool Enters()
        {
            if (bridge is null) return false; if (!bridge.Here() || !bridge.Docked || Game.Flat(transform.position, BeforeBridge(bridge)) > 2.6f) { bridge = null; if (heading != default) FindWay(); return next < path.Count; }
            if (!bridge.LetIn()) return true; rung = Rung.Over; Wall = bridge.Docked; climb = 0; return true;
        }

        // ---------- every step ----------
        /// <summary>True while climbing or walking on top. Whoever stands still up there may fight.</summary>
        protected bool TickWall(float dt)
        {
            switch (rung)
            {
                case Rung.Ground:
                    if (bound is null) return false; if (!bound.Here()) { bound = null; Halt(); return false; } if (!Advance(dt)) return true; if (Game.Flat(transform.position, LadderFoot(bound, bound.Post(place), bound.Foot.Inside(transform.position).y < 0 ? -1 : 1)) > 2.6f) { Unbind(); return false; }
                    Wall = bound; rung = Rung.Up; var l = bound.Foot.Inside(bound.Post(place)); var at = LadderFoot(bound, bound.Post(place), bound.Foot.Inside(transform.position).y < 0 ? -1 : 1); transform.position = Place(at); Mount(bound.Foot.Inside(at).y < 0 ? -1 : 1); return true;
                case Rung.Up or Rung.Down:
                    climb = Mathf.Clamp01(climb + dt / Balance.ClimbSeconds * (rung == Rung.Up ? 1 : -1.25f)); var p = Vector3.Lerp(step0, step1, climb); var wall = Wall.Foot.World(Wall.Foot.Inside(p).x, 0); transform.position = Place(p); Face(wall); if (rung == Rung.Up && climb >= 1) { rung = Rung.Top; if (!bound || !Walk()) Descend(); } else if (rung == Rung.Down && climb <= 0) Land(); return true;
                case Rung.Top: if (stroll.Count == 0 && off) { off = false; rung = Rung.Down; Mount(DownSide()); return true; } if (stroll.Count == 0) return false; float budget = Speed * dt; while (budget > 0 && stroll.Count > 0) { var to = stroll[0] - transform.position; to.y = 0; float d = to.magnitude; if (d <= budget + .02f) { budget -= d; transform.position = Place(stroll[0]); stroll.RemoveAt(0); if (tops.Count > 0) { if (tops[0].Here()) Wall = tops[0]; else { stroll.Clear(); tops.Clear(); if (!bound || !Walk()) Descend(); continue; } tops.RemoveAt(0); } if (!off && stroll.Count == 0) Face(bound.Foot.World(bound.Foot.Inside(transform.position).x, bound.Foot.Inside(transform.position).y * 20)); continue; } Face(transform.position + to); transform.position = Place(transform.position + to / d * budget); budget = 0; } return true;
                default:
                    if (!bridge.Here() || !Wall.Here()) { Tumble(); return true; } float z = Vector3.Dot(transform.position - bridge.transform.position, bridge.transform.forward); if (climb == 0) { var foot = BeforeBridge(bridge); if (Game.Flat(transform.position, foot) > Speed * dt) { var step = Vector3.MoveTowards(transform.position, new Vector3(foot.x, transform.position.y, foot.z), Speed * dt); step.y = Game.FloorAt(step); Face(foot); transform.position = step; return true; } z = Over[0].z; climb = 1; } float v = Over[^1].speed; for (int i = 1; i < Over.Length; i++) if (z < Over[i].z) { v = Over[i].speed; break; }
                    z += v * dt; transform.rotation = bridge.transform.rotation; transform.position = Place(bridge.transform.position + bridge.transform.forward * z); if (z >= Over[^1].z) { bridge = null; Land(); } return true;
            }
        }
        /// <summary>Back on the ground. The walk that was ordered goes on.</summary>
        void Land()
        {
            var before = rung; rung = Rung.Ground; Wall = null; climb = 0; transform.position = Place(Game.Map.Nav.PushOut(transform.position, .5f, default, Owner.Index)); if (bound && !leaves && before == Rung.Down) { ToLadder(); return; } if (leaves) { Unbind(); leaves = false; } if (heading != default) FindWay();
        }
        /// <summary>The wall or the tower under the feet is gone.</summary>
        internal void LoseWall(Building wall) { if (bound == wall) { bound.Release(this); bound = null; if (rung == Rung.Ground) Halt(); } if (Wall == wall && rung != Rung.Ground) Tumble(); }
        void Tumble() { rung = Rung.Ground; Wall = null; bridge = null; climb = 0; off = false; stroll.Clear(); tops.Clear(); heading = default; Unbind(); Halt(); var p = transform.position; if (!Game.Map.Nav.Nearest(p, false, 20, out var q, Owner.Index)) q = p; transform.position = Place(q); if (!Game.IsReplica) Hurt(Balance.TumbleDamage, null); }
        /// <summary>Gives up the place on a wall that somebody has not reached yet.</summary>
        protected void ForgetWall() { if (rung == Rung.Ground) Unbind(); else if (rung == Rung.Up) { leaves = false; } }

        /// <summary>The ladder leans at the wall as long as somebody is on it.</summary>
        void ShowLadder()
        {
            bool shows = Shown && rung is Rung.Up or Rung.Down && Wall; if (ladder && ladder.activeSelf != shows) ladder.SetActive(shows); if (!shows) return; if (!ladder) ladder = Game.Assets.Spawn("Ladder", Game.transform); var l = Wall.Foot.Inside(transform.position); float side = l.y < 0 ? -1 : 1; var at = Wall.Foot.World(l.x, side * (Wall.Foot.Z - .1f)); float ground = Game.Map.HeightAt(Wall.Foot.World(l.x, side * (Wall.Foot.Z + 1))); at.y = ground; ladder.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Wall.Foot.Forward * side)); ladder.transform.localScale = new Vector3(1, Mathf.Max(.5f, (Wall.Top - ground) / 5), 1);
        }
        protected virtual void OnDestroy() { if (ladder) Destroy(ladder); }
    }
}
