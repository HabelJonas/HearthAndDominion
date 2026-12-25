using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>One picture of the whole match: a line for each people, the winters as pale stretches, a dot where a new age began and a cross where a people fell.</summary>
    public sealed class Chart : VisualElement
    {
        /// <summary>One people in this picture.</summary>
        public readonly struct Line { public readonly Color Color; public readonly Chronicle Past; public readonly List<int> Values; public Line(Color color, Chronicle past, List<int> values) { Color = color; Past = past; Values = values; } }
        const float Left = 44, Under = 20, Over = 8, Right = 8;
        readonly List<Line> lines = new(); readonly VisualElement marks, reading; float until = 1, top = 1, step = 1, minutes = 5; bool winters, ages; float? at;
        /// <summary>The mouse points at this time of the match, or at nothing any more.</summary>
        public event Action<float?> Pointed;

        public Chart()
        {
            AddToClassList("chart"); marks = new VisualElement { pickingMode = PickingMode.Ignore }; marks.AddToClassList("chart-marks"); Add(marks); reading = new VisualElement { pickingMode = PickingMode.Ignore }; reading.AddToClassList("chart-reading"); Add(reading); reading.style.display = DisplayStyle.None; generateVisualContent += Draw;
            RegisterCallback<PointerMoveEvent>(e => { float t = Mathf.InverseLerp(Left, contentRect.width - Right, e.localPosition.x) * until; Pointed?.Invoke(t); }); RegisterCallback<PointerLeaveEvent>(_ => Pointed?.Invoke(null)); RegisterCallback<GeometryChangedEvent>(_ => Label());
        }

        public void Set(IEnumerable<Line> what, float seconds, bool withWinters, bool withAges)
        {
            lines.Clear(); lines.AddRange(what); until = Mathf.Max(60, seconds); winters = withWinters; ages = withAges; int most = Mathf.Max(4, lines.Max(l => l.Past.Most(l.Values))); step = Round(most / 3f); top = Mathf.Max(step, Mathf.Ceil(most / step) * step); minutes = until > 60 * 50 ? 20 : until > 60 * 22 ? 10 : until > 60 * 8 ? 5 : 1; Label(); MarkDirtyRepaint();
        }
        /// <summary>1, 2, 5, 10, 20, 50 and so on.</summary>
        static float Round(float v) { float ten = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(Mathf.Max(1, v)))); float n = v / ten; return Mathf.Max(1, (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10) * ten); }

        Vector2 Point(float clock, float value) { var r = contentRect; return new Vector2(Mathf.Lerp(Left, r.width - Right, clock / until), Mathf.Lerp(r.height - Under, Over, value / top)); }

        /// <summary>The figures at the edges.</summary>
        void Label()
        {
            marks.Clear(); if (!(contentRect.width > 80)) return; void Put(string text, float x, float y, string side) { var l = new Label(text) { pickingMode = PickingMode.Ignore }; l.AddToClassList("chart-mark"); l.AddToClassList(side); l.style.left = x; l.style.top = y; marks.Add(l); }
            for (float v = 0; v <= top + .01f; v += step) Put(v >= 10000 ? $"{v / 1000:0} k" : $"{v:0}", 0, Point(0, v).y, "at-side"); for (float m = 0; m * 60 <= until; m += minutes) if (Point(m * 60, 0).x < contentRect.width - 24) Put(m == 0 ? "0" : $"{m:0} min", Point(m * 60, 0).x, contentRect.height - Under + 3, "at-foot");
        }

        /// <summary>Shows the figures of this moment beside a thin line.</summary>
        public void Read(float? clock)
        {
            at = clock; MarkDirtyRepaint(); reading.style.display = clock == null ? DisplayStyle.None : DisplayStyle.Flex; if (clock is not { } t) return; reading.Clear(); foreach (var l in lines.OrderByDescending(l => l.Past.At(l.Values, t)))
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore }; row.AddToClassList("chart-row"); var dot = new VisualElement { pickingMode = PickingMode.Ignore }; dot.AddToClassList("chart-dot"); dot.style.backgroundColor = l.Color; row.Add(dot); var n = new Label($"{l.Past.At(l.Values, t):0}") { pickingMode = PickingMode.Ignore }; row.Add(n); reading.Add(row);
            }
            float x = Point(t, 0).x; bool flip = x > contentRect.width * .7f; reading.style.left = flip ? StyleKeyword.Auto : x + 8; reading.style.right = flip ? contentRect.width - x + 8 : StyleKeyword.Auto;
        }

        void Draw(MeshGenerationContext c)
        {
            var r = contentRect; if (!(r.width > 80) || lines.Count == 0) return; var p = c.painter2D; float floor = r.height - Under;
            void Fill(float x0, float x1, float y0, float y1, Color color) { p.fillColor = color; p.BeginPath(); p.MoveTo(new Vector2(x0, y0)); p.LineTo(new Vector2(x1, y0)); p.LineTo(new Vector2(x1, y1)); p.LineTo(new Vector2(x0, y1)); p.ClosePath(); p.Fill(); }
            if (winters) for (int w = 1; w <= Balance.Winters; w++) { float a = Year.Begins(w), b = w == Balance.Winters ? until : Mathf.Min(until, a + Balance.WinterSeconds); if (a < until) Fill(Point(a, 0).x, Point(b, 0).x, Over, floor, new Color(.62f, .76f, .86f, w == Balance.Winters ? .17f : .11f)); }
            p.lineWidth = 1; for (float v = 0; v <= top + .01f; v += step) { float y = Mathf.Round(Point(0, v).y) + .5f; p.strokeColor = new Color(1, .93f, .8f, v == 0 ? .34f : .1f); p.BeginPath(); p.MoveTo(new Vector2(Left, y)); p.LineTo(new Vector2(r.width - Right, y)); p.Stroke(); }
            if (at is { } t) { float x = Point(t, 0).x; p.strokeColor = new Color(.87f, .76f, .55f, .8f); p.BeginPath(); p.MoveTo(new Vector2(x, Over)); p.LineTo(new Vector2(x, floor)); p.Stroke(); }
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; foreach (bool shade in new[] { true, false }) for (int i = lines.Count - 1; i >= 0; i--) // your own line lies on top
            {
                var l = lines[i]; int n = l.Values.Count; if (n == 0) continue; p.lineWidth = shade ? 5 : i == 0 ? 3 : 2.4f; p.strokeColor = shade ? new Color(0, 0, 0, .45f) : l.Color; p.BeginPath(); float end = l.Past.Fell >= 0 ? l.Past.Fell : until; int skip = Mathf.Max(1, n / 160);
                p.MoveTo(Point(Mathf.Min(l.Past.Since, end), l.Values[0])); for (int k = skip; k < n; k += skip) { float clock = l.Past.Since + k * Chronicle.Every; if (clock >= end) break; p.LineTo(Point(clock, l.Values[k])); } p.LineTo(Point(end, l.Past.Fell >= 0 ? 0 : l.Values[n - 1])); p.Stroke(); if (shade) continue;
                if (ages) for (int a = 1; a < l.Past.Ages.Count; a++) if (l.Past.Ages[a] >= 0) Dot(Point(l.Past.Ages[a], l.Past.At(l.Values, l.Past.Ages[a])), 4.2f, l.Color);
                if (l.Past.Fell >= 0) { var q = Point(l.Past.Fell, 0); foreach (var (w, color) in new[] { (6f, new Color(0, 0, 0, .7f)), (3f, l.Color) }) { p.lineWidth = w; p.strokeColor = color; p.BeginPath(); p.MoveTo(q + new Vector2(-6, -6)); p.LineTo(q + new Vector2(6, 6)); p.MoveTo(q + new Vector2(6, -6)); p.LineTo(q + new Vector2(-6, 6)); p.Stroke(); } }
                if (at is { } now && now <= end) Dot(Point(now, l.Past.At(l.Values, now)), 4.8f, Color.Lerp(l.Color, Color.white, .45f));
            }
            void Dot(Vector2 q, float size, Color color) { foreach (var (s, fill) in new[] { (size + 1.6f, new Color(.05f, .05f, .05f, 1)), (size, color) }) { p.fillColor = fill; p.BeginPath(); p.Arc(q, s, 0, 360); p.Fill(); } }
        }
    }
}
