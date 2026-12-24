using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How a ship moves: it gathers way, holds a smooth course along its route, leans into wide turns, gives way to other ships and glides to a stop.</summary>
    public sealed partial class Ship
    {
        float knots, helm, closest, held; int tries; bool drifting;
        /// <summary>Speed in metres per second, and how fast the bow turns in degrees per second.</summary>
        public float Knots => knots; public float Helm => helm;
        public float FullSpeed => Info.Speed * Owner.Of(Stat.ShipSpeed);

        protected override bool Route(Vector3 goal, Footprint to = null) { if (Stuck) { Halt(); return false; } closest = float.MaxValue; held = 0; tries = 0; return base.Route(goal, to); }

        protected override bool Advance(float dt)
        {
            if (next >= path.Count) return true; float full = Mathf.Max(1, Speed); var p = transform.position; p.y = 0; var bow = transform.forward; var nav = Game.Map.Nav;
            while (next < path.Count - 1 && (Game.Flat(p, path[next]) < 9 || Vector3.Dot(p - path[next], path[next + 1] - path[next]) > 0 && Game.Flat(p, path[next]) < 26)) next++;
            var goal = path[^1]; goal.y = 0; float left = Game.Flat(p, path[next]); for (int i = next + 1; i < path.Count; i++) left += Game.Flat(path[i - 1], path[i]);
            bool last = next == path.Count - 1; if (left < 1.6f || last && left < 24 && Taken(goal)) return Arrive();

            // the helmsman looks at a point ahead on the route, so corners become wide curves
            float ahead = Mathf.Clamp(knots * 1.15f + 5, 9, 30); Vector3 aim = default; for (int shorter = 0; shorter < 3; shorter++, ahead *= .55f) { aim = LookAhead(p, ahead, last); if (nav.IsDeep(p, aim)) break; }
            var way = aim - p; float turn = Vector3.SignedAngle(bow, way, Vector3.up) + GiveWay(p, bow, left), sharp = Mathf.Abs(turn);
            float rate = TurnRate * Mathf.Lerp(.62f, 1, knots / full); helm = Mathf.MoveTowards(helm, Mathf.Clamp(turn * 1.9f, -rate, rate), rate * 2.4f * dt); transform.rotation = Quaternion.AngleAxis(helm * dt, Vector3.up) * Quaternion.LookRotation(new Vector3(bow.x, 0, bow.z)); bow = transform.forward;

            float brake = full / 2.1f, want = full * Mathf.Lerp(1, .14f, Mathf.InverseLerp(30, 105, sharp)); want = Mathf.Min(want, Mathf.Sqrt(2 * brake * Mathf.Max(0, left - 1)) + 1.4f); knots = Mathf.MoveTowards(knots, want, (want > knots ? full / 2.6f : full / 1.5f) * dt);
            var to = p + bow * (knots * dt); if (last && left < 16 && sharp > 25) to = Vector3.MoveTowards(to, goal, 3.2f * dt); // the last metres sideways, as with a rope
            if (!nav.IsSailable(to) && nav.IsSailable(p)) { var x = new Vector3(to.x, 0, p.z); var z = new Vector3(p.x, 0, to.z); to = nav.IsSailable(x) && !nav.IsSailable(z) ? x : nav.IsSailable(z) ? z : p; knots = Mathf.MoveTowards(knots, full * .3f, full * 1.1f * dt); var on = Vector3.MoveTowards(to, path[next], 3 * dt); if (nav.IsSailable(on)) to = on; }
            else if (!nav.IsSailable(p) && nav.Nearest(p, true, 30, out var deep)) to = Vector3.MoveTowards(p, deep, full * .5f * dt); // out of the shallows first
            Run += Game.Flat(p, to); transform.position = Place(to); drifting = true;

            // no progress for a while: plan again, then follow the route line by line
            if (left < closest - 1.5f) { closest = left; held = 0; } else if ((held += dt) > 5) { held = 0; int n = ++tries; if (n > 3) return Arrive(); FindWay(); closest = float.MaxValue; tries = n; if (path.Count == 0) return true; }
            if (tries > 1) { var on = Vector3.MoveTowards(transform.position, path[next], full * .5f * dt); if (nav.IsSailable(on)) transform.position = Place(on); }
            return false;
        }
        /// <summary>The point of the route that lies this far ahead of the ship.</summary>
        Vector3 LookAhead(Vector3 p, float ahead, bool last)
        {
            var aim = path[next]; aim.y = 0; if (next > 0 && !last) { var from = path[next - 1]; from.y = 0; var leg = aim - from; float along = Mathf.Clamp01(Vector3.Dot(p - from, leg) / Mathf.Max(.01f, leg.sqrMagnitude)); aim = Vector3.MoveTowards(from + leg * along, aim, ahead); }
            for (int i = next; i < path.Count - 1 && Game.Flat(p, aim) < ahead; i++) aim = Vector3.MoveTowards(path[i], path[i + 1], ahead - Game.Flat(p, path[i])); aim.y = 0; return aim;
        }
        bool Arrive() { next = path.Count; return true; }

        /// <summary>Another ship lies where this one wants to go.</summary>
        bool Taken(Vector3 goal) { foreach (var o in Game.Fleet) if (o != this && o && !o.IsMoving && Game.Flat(o.transform.position, goal) < 9 && Game.Flat(o.transform.position, transform.position) < 19) return true; return false; }

        /// <summary>Ships on a collision course both steer to the right.</summary>
        float GiveWay(Vector3 p, Vector3 bow, float left)
        {
            if (left < 20) return 0; float steer = 0; foreach (var o in Game.Fleet)
            {
                if (o == this || !o) continue; var rel = o.transform.position - p; rel.y = 0; float front = Vector3.Dot(rel, bow); if (front < 0 || front > 62) continue; var speed = o.transform.forward * o.knots - bow * knots; float v = speed.sqrMagnitude; if (v < 1) continue;
                float t = Mathf.Clamp(-Vector3.Dot(rel, speed) / v, 0, 4), near = (rel + speed * t).magnitude, safe = 14; if (near >= safe) continue; float side = Vector3.Dot(rel, transform.right); steer += (side > -3 && o.knots > 1 ? side > 9 ? -1 : 1 : side >= 0 ? -1 : 1) * 46 * (1 - near / safe) * (1 - t / 5);
            }
            return Mathf.Clamp(steer, -55, 55);
        }

        /// <summary>A ship that is not steered any more glides on and slows down.</summary>
        void Glide(float dt)
        {
            if (IsMoving || !drifting) return; float full = FullSpeed; knots = Mathf.MoveTowards(knots, 0, full / 1.3f * dt); helm = Mathf.MoveTowards(helm, 0, TurnRate * 1.5f * dt); var to = transform.position + transform.forward * (knots * dt); to.y = 0;
            if (Game.Map.Nav.IsSailable(to) || !Game.Map.Nav.IsSailable(transform.position)) transform.position = Place(to); else knots = 0; transform.Rotate(0, helm * dt, 0); if (order == Order.None) post = transform.position; if (knots <= 0 && helm == 0) drifting = false;
        }
        /// <summary>At the pier the ship turns its side to the land.</summary>
        void LieAlong(Building pier, float dt)
        {
            if (IsMoving || knots > .5f || !pier || Stuck) return; var side = pier.transform.right; if (Vector3.Dot(side, transform.forward) < 0) side = -side; float turn = Vector3.SignedAngle(transform.forward, side, Vector3.up); helm = Mathf.MoveTowards(helm, Mathf.Clamp(turn, -16, 16), 20 * dt); transform.Rotate(0, helm * dt, 0);
        }

        // ---------- how it looks ----------
        [Unsaved] float lean, bows, still; public float Way => Mathf.Clamp01(knots / Mathf.Max(1, FullSpeed));
        void PoseHull(float dt)
        {
            float t = Time.time + Owner.Index * 3 + Id * 1.7f, way = Way; lean = Mathf.Lerp(lean, Mathf.Clamp(helm * way * .16f, -9, 9), 1 - Mathf.Exp(-3 * dt)); bows = Mathf.Lerp(bows, way * 1.8f, 1 - Mathf.Exp(-1.6f * dt));
            still = Mathf.MoveTowards(still, Game.Map.Nav.Covers(transform.position, Game.Year.Ice) && Game.Year.Adrift <= 0 ? 1 : 0, dt * .3f); float sway = 1 - still, tilt = still * ((Id * 37 % 11) - 5) * .9f; // pressed by the ice, every ship leans a little to one side
            Visual.localPosition = new Vector3(0, (Mathf.Sin(t * 1.1f) * .2f + Mathf.Sin(t * 1.73f + 1) * .1f) * sway + still * .15f, 0); Visual.localRotation = Quaternion.Euler(Mathf.Sin(t * .8f) * (.8f + way * 1.1f) * sway - bows, Mathf.Sin(t * .5f) * .6f * sway, Mathf.Sin(t * .63f) * 1.9f * sway + lean + tilt);
        }
    }
}
