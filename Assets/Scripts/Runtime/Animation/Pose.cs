using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// How a person stands, for someone 1.9 m tall: x right, y up, z forward, in metres and degrees. Hands and feet are places, the arms and legs follow.
    /// The tool in the right hand is given by where its tip and its edge point. Taller creatures use the same poses in their own size.
    /// </summary>
    public struct Pose
    {
        public Vector3 Hip, HipTurn, Chest, Head, HandR, HandL, ElbowR, ElbowL, FootR, FootL, Grip; public Quaternion Tool, Left, Shield; public float ToeR, ToeL, Two, Draw;

        public static readonly Pose Stand = new Pose { HandR = new(.41f, .84f, .06f), HandL = new(-.41f, .84f, .06f), ElbowR = new(.5f, -.2f, -.8f), ElbowL = new(-.5f, -.2f, -.8f), FootR = new(.18f, .11f, -.04f), FootL = new(-.18f, .11f, .05f), Tool = Quaternion.identity, Left = Quaternion.identity, Shield = Quaternion.Euler(0, -35, 0) };

        // Each of these returns a changed copy, so poses can be written in one line.
        public Pose At(float x, float y, float z) { Hip = new(x, y, z); return this; }
        public Pose Hips(float pitch, float yaw, float roll = 0) { HipTurn = new(pitch, yaw, roll); return this; }
        public Pose Bend(float pitch, float yaw, float roll = 0) { Chest = new(pitch, yaw, roll); return this; }
        public Pose Look(float pitch, float yaw = 0, float roll = 0) { Head = new(pitch, yaw, roll); return this; }
        public Pose R(float x, float y, float z) { HandR = new(x, y, z); return this; }
        public Pose L(float x, float y, float z) { HandL = new(x, y, z); Two = 0; return this; }
        public Pose Elbows(float x, float y, float z) { ElbowR = new(x, y, z); ElbowL = new(-x, y, z); return this; }
        public Pose Hold(float tx, float ty, float tz, float ex, float ey, float ez) { Tool = Aim(new(tx, ty, tz), new(ex, ey, ez)); return this; }
        public Pose HoldL(float tx, float ty, float tz, float ex, float ey, float ez) { Left = Aim(new(tx, ty, tz), new(ex, ey, ez)); return this; }
        /// <summary>The left hand is on the tool too, at this place of the tool.</summary>
        public Pose Both(float x, float y, float z) { Grip = new(x, y, z); Two = 1; return this; }
        public Pose Feet(float lx, float lz, float rx, float rz, float toeL = 0, float toeR = 0) { FootL = new(lx, .11f + Mathf.Max(0, toeL) * .0022f, lz); FootR = new(rx, .11f + Mathf.Max(0, toeR) * .0022f, rz); ToeL = toeL; ToeR = toeR; return this; }
        /// <summary>Lifts the feet off the ground, by so many metres each.</summary>
        public Pose Lift(float left, float right) { FootL.y += left; FootR.y += right; return this; }
        public Pose Guard(float pitch, float yaw, float roll = 0) { Shield = Quaternion.Euler(pitch, yaw, roll); return this; }
        public Pose Pull(float k) { Draw = k; return this; }

        public static Quaternion Aim(Vector3 tip, Vector3 edge) { edge = Vector3.ProjectOnPlane(edge, tip); return Quaternion.LookRotation(edge.sqrMagnitude < 1e-5f ? Vector3.ProjectOnPlane(Vector3.forward, tip) : edge, tip); }

        public static Pose Lerp(in Pose a, in Pose b, float t)
        {
            if (t <= 0) return a; if (t >= 1) return b; Pose p; p.Hip = Vector3.LerpUnclamped(a.Hip, b.Hip, t); p.HipTurn = Vector3.LerpUnclamped(a.HipTurn, b.HipTurn, t); p.Chest = Vector3.LerpUnclamped(a.Chest, b.Chest, t); p.Head = Vector3.LerpUnclamped(a.Head, b.Head, t);
            p.HandR = Vector3.LerpUnclamped(a.HandR, b.HandR, t); p.HandL = Vector3.LerpUnclamped(a.HandL, b.HandL, t); p.ElbowR = Vector3.LerpUnclamped(a.ElbowR, b.ElbowR, t); p.ElbowL = Vector3.LerpUnclamped(a.ElbowL, b.ElbowL, t); p.FootR = Vector3.LerpUnclamped(a.FootR, b.FootR, t); p.FootL = Vector3.LerpUnclamped(a.FootL, b.FootL, t);
            p.Grip = a.Two < .01f ? b.Grip : b.Two < .01f ? a.Grip : Vector3.LerpUnclamped(a.Grip, b.Grip, t); p.Tool = Quaternion.SlerpUnclamped(a.Tool, b.Tool, t); p.Left = Quaternion.SlerpUnclamped(a.Left, b.Left, t); p.Shield = Quaternion.SlerpUnclamped(a.Shield, b.Shield, t);
            p.ToeR = Mathf.LerpUnclamped(a.ToeR, b.ToeR, t); p.ToeL = Mathf.LerpUnclamped(a.ToeL, b.ToeL, t); p.Two = Mathf.LerpUnclamped(a.Two, b.Two, t); p.Draw = Mathf.LerpUnclamped(a.Draw, b.Draw, t); return p;
        }
    }

    /// <summary>Slow at both ends, slow at the start (a blow), slow at the end (after a blow), or even.</summary>
    public enum Ease { Soft, In, Out, Even }

    /// <summary>A movement made of a few poses. Hits are the moments when the tool strikes.</summary>
    public sealed class Clip
    {
        readonly (float t, Ease ease, Pose pose)[] keys; public readonly float Seconds; public readonly float[] Hits;
        public Clip(float seconds, float[] hits, params (float, Ease, Pose)[] keys) { Seconds = seconds; Hits = hits; this.keys = keys; }
        public Pose At(float t)
        {
            if (t <= keys[0].t) return keys[0].pose; for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].t) continue; float k = Mathf.InverseLerp(keys[i - 1].t, keys[i].t, t); k = keys[i].ease switch { Ease.In => k * k * (1.6f * k - .6f + (1 - k) * .3f), Ease.Out => 1 - (1 - k) * (1 - k) * (1 - k), Ease.Even => k, _ => k * k * (3 - 2 * k) }; return Pose.Lerp(keys[i - 1].pose, keys[i].pose, k);
            }
            return keys[^1].pose;
        }
        /// <summary>True when a blow falls between two moments of the same round.</summary>
        public bool Struck(float before, float now) { foreach (float h in Hits) if (before < now ? before < h && now >= h : before < h || now >= h) return true; return false; }
    }
}
