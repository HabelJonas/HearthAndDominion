using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The small buttons above the map that turn and tilt the camera, with a compass in the middle.</summary>
    public sealed partial class Hud
    {
        VisualElement needle; float drawnYaw = 999; string viewHint;

        void BuildView()
        {
            var row = Box(game, "view-row", true); Glyph(row, "turn left", "Turn left. Key Q, or hold the middle mouse button and drag", p => Swirl(p, -1), () => Rig.Turn(45)); Glyph(row, "tilt flat", "Look flatter, to see a town from the front. Key Page Down", p => Eye(p, .24f), () => Rig.Lean(-14));
            needle = Glyph(row, "compass", "Compass. A click brings north to the top, the Home key brings back the usual view", Compass, () => Rig.Face(0)); Glyph(row, "tilt steep", "Look down more steeply. Key Page Up", p => Eye(p, .86f), () => Rig.Lean(14)); Glyph(row, "turn right", "Turn right. Key E, or hold the middle mouse button and drag", p => Swirl(p, 1), () => Rig.Turn(-45));
        }

        VisualElement Glyph(VisualElement row, string id, string help, Action<Painter2D> draw, Action run)
        {
            var b = Add(row, "view-button", new Button(run) { focusable = false, name = "view " + id }); var e = Box(b, "view-glyph"); e.generateVisualContent += c => { var p = c.painter2D; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.lineWidth = 2.4f; p.strokeColor = p.fillColor = new Color(.93f, .88f, .78f); draw(p); };
            b.RegisterCallback<PointerEnterEvent>(_ => viewHint = help); b.RegisterCallback<PointerLeaveEvent>(_ => { if (viewHint == help) viewHint = null; }); return e;
        }

        // every glyph is 28 wide and 28 high
        static readonly Vector2 Mid = new(14, 14);
        static Vector2 On(float degrees, float radius) => Mid + new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;
        /// <summary>An arrow that goes around. Side: -1 to the left, 1 to the right.</summary>
        static void Swirl(Painter2D p, int side)
        {
            const float r = 9; Vector2 Turned(Vector2 v) => side > 0 ? v : new Vector2(28 - v.x, v.y); p.BeginPath(); for (int i = 0; i <= 20; i++) { var v = Turned(On(140 + i * 11.5f, r)); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); // three quarters of a circle
            var tip = On(38, r); p.BeginPath(); p.MoveTo(Turned(tip + new Vector2(-1.6f, 3.4f))); p.LineTo(Turned(tip + new Vector2(4.6f, -4))); p.LineTo(Turned(tip + new Vector2(-5.2f, -4))); p.ClosePath(); p.Fill();
        }
        /// <summary>The ground, and the look down on it. High: how far up the eye is.</summary>
        static void Eye(Painter2D p, float high)
        {
            var foot = new Vector2(22, 22); float a = Mathf.Lerp(8, 84, high) * Mathf.Deg2Rad; var from = foot - new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18; p.BeginPath(); p.MoveTo(new Vector2(4, 24.5f)); p.LineTo(new Vector2(25, 24.5f)); p.Stroke(); p.BeginPath(); p.MoveTo(from); p.LineTo(foot); p.Stroke();
            var d = (foot - from).normalized; var n = new Vector2(-d.y, d.x); p.BeginPath(); p.MoveTo(foot); p.LineTo(foot - d * 7 + n * 4); p.LineTo(foot - d * 7 - n * 4); p.ClosePath(); p.Fill();
        }
        /// <summary>The red half points north.</summary>
        void Compass(Painter2D p)
        {
            float north = -Rig.Yaw - 90; p.BeginPath(); p.Arc(Mid, 12.6f, 0, 360); p.lineWidth = 1.2f; p.Stroke(); Half(north, new Color(.80f, .27f, .19f)); Half(north + 180, new Color(.93f, .88f, .78f));
            void Half(float to, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(On(to, 10.6f)); p.LineTo(On(to + 90, 3.4f)); p.LineTo(On(to - 90, 3.4f)); p.ClosePath(); p.Fill(); }
        }
        void TurnCompass() { if (Mathf.Abs(Mathf.DeltaAngle(drawnYaw, Rig.Yaw)) < .4f && drawnYaw < 900) return; drawnYaw = Rig.Yaw; needle.MarkDirtyRepaint(); }

        static string GroveText(Building b)
        {
            var (grown, young) = b.Grove(); int n = b.Tenders; return $"{grown} tree{(grown == 1 ? "" : "s")} to fell, {young} growing. Felled ones are planted again. {(n == 0 ? "Right click it with villagers, and they work only in this wood" : n == 1 ? "1 villager works here" : $"{n} villagers work here")}";
        }

        /// <summary>The four corners of the picture on the sea, for the map. Looking far away it ends after a while.</summary>
        Vector3[] InView()
        {
            var cam = Rig.GetComponent<Camera>(); Vector3 Corner(float x, float y) { var ray = cam.ViewportPointToRay(new Vector3(x, y)); float most = Rig.Distance * 2.6f, t = ray.direction.y < -.01f ? Mathf.Min(most, -ray.origin.y / ray.direction.y) : most; var p = ray.GetPoint(t); p.y = 0; return p; }
            return new[] { Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1) };
        }
    }
}
