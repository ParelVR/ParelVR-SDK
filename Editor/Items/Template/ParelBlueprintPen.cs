using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// Drawing in metres on a technical sheet: <see cref="Origin"/> is where (0, 0) lands in pixels and
    /// <see cref="Scale"/> how many pixels a metre is; y goes up. Lines are plain, dashed (hidden or keep-out edges)
    /// or dash-dot (centre lines and limits), the way a drawing office draws them.
    /// </summary>
    internal sealed class ParelBlueprintPen
    {
        public Vector2 Origin;
        public float Scale;
        private readonly Painter2D painter;

        public ParelBlueprintPen(Painter2D painter, Vector2 origin, float scale)
        {
            this.painter = painter;
            Origin = origin;
            Scale = scale;
        }

        public Vector2 Px(float x, float y) => new Vector2(Origin.x + x * Scale, Origin.y - y * Scale);

        public void Line(float x0, float y0, float x1, float y1, Color colour, float width, float[] pattern = null)
        {
            Polyline(new List<Vector2> { new Vector2(x0, y0), new Vector2(x1, y1) }, colour, width, pattern, false);
        }

        public void Circle(Vector2 centre, float radius, Color colour, float width, float[] pattern = null) =>
            Arc(centre, radius, 0f, Mathf.PI * 2f, colour, width, pattern);

        public void Arc(Vector2 centre, float radius, float from, float to, Color colour, float width, float[] pattern = null)
        {
            int steps = Mathf.Max(12, Mathf.CeilToInt(Mathf.Abs(to - from) * radius * Scale / 4f));
            var points = new List<Vector2>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps);
                points.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
            Polyline(points, colour, width, pattern, false);
        }

        /// <summary>The band between two circles round <paramref name="centre"/>, filled.</summary>
        public void Band(Vector2 centre, float inner, float outer, Color fill)
        {
            const int Steps = 160;
            painter.fillColor = fill;
            painter.BeginPath();
            for (int i = 0; i <= Steps; i++) Point(centre, outer, i * Mathf.PI * 2f / Steps, i == 0);
            for (int i = Steps; i >= 0; i--) Point(centre, inner, i * Mathf.PI * 2f / Steps, false);
            painter.ClosePath();
            painter.Fill(FillRule.OddEven);
        }

        public void Rect(float x0, float y0, float x1, float y1, Color fill)
        {
            painter.fillColor = fill;
            painter.BeginPath();
            painter.MoveTo(Px(x0, y0));
            painter.LineTo(Px(x1, y0));
            painter.LineTo(Px(x1, y1));
            painter.LineTo(Px(x0, y1));
            painter.ClosePath();
            painter.Fill();
        }

        /// <summary>A dimension: extension lines from the two points out to the dimension line, ticks at both ends.</summary>
        public void Dimension(Vector2 a, Vector2 b, Vector2 offset, Color colour)
        {
            Vector2 a2 = a + offset, b2 = b + offset;
            Vector2 push = offset.sqrMagnitude > 0f ? offset.normalized * (4f / Scale) : Vector2.zero;
            Line(a.x + push.x, a.y + push.y, a2.x + push.x * 1.5f, a2.y + push.y * 1.5f, colour, 0.8f);
            Line(b.x + push.x, b.y + push.y, b2.x + push.x * 1.5f, b2.y + push.y * 1.5f, colour, 0.8f);
            Line(a2.x, a2.y, b2.x, b2.y, colour, 1f);
            Tick(a2, b2 - a2, colour);
            Tick(b2, a2 - b2, colour);
        }

        // An architectural tick: a short slash across the end of the dimension line.
        private void Tick(Vector2 at, Vector2 along, Color colour)
        {
            Vector2 d = along.normalized;
            var slash = new Vector2(d.x + d.y, d.y - d.x).normalized * (5f / Scale);
            Line(at.x - slash.x, at.y - slash.y, at.x + slash.x, at.y + slash.y, colour, 1.4f);
        }

        /// <summary>Hatching under a floor line, from <paramref name="x0"/> to <paramref name="x1"/> at height <paramref name="y"/>.</summary>
        public void Ground(float x0, float x1, float y, Color colour)
        {
            Line(x0, y, x1, y, colour, 1.6f);
            float step = 10f / Scale;
            for (float x = x0 + step; x <= x1; x += step) Line(x, y, x - step * 0.8f, y - step * 0.8f, colour, 0.7f);
        }

        private void Point(Vector2 centre, float radius, float angle, bool first)
        {
            Vector2 p = Px(centre.x + Mathf.Cos(angle) * radius, centre.y + Mathf.Sin(angle) * radius);
            if (first) painter.MoveTo(p);
            else painter.LineTo(p);
        }

        // Points are in metres; a pattern is dash and gap lengths in pixels.
        private void Polyline(List<Vector2> points, Color colour, float width, float[] pattern, bool closed)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            if (pattern == null || pattern.Length == 0)
            {
                painter.BeginPath();
                painter.MoveTo(Px(points[0].x, points[0].y));
                for (int i = 1; i < points.Count; i++) painter.LineTo(Px(points[i].x, points[i].y));
                if (closed) painter.ClosePath();
                painter.Stroke();
                return;
            }
            Dashed(points, pattern);
        }

        private void Dashed(List<Vector2> points, float[] pattern)
        {
            int slot = 0;
            float left = pattern[0];
            bool on = true;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = Px(points[i - 1].x, points[i - 1].y), b = Px(points[i].x, points[i].y);
                float length = Vector2.Distance(a, b), done = 0f;
                while (done < length)
                {
                    float take = Mathf.Min(left, length - done);
                    if (on)
                    {
                        painter.BeginPath();
                        painter.MoveTo(Vector2.Lerp(a, b, done / length));
                        painter.LineTo(Vector2.Lerp(a, b, (done + take) / length));
                        painter.Stroke();
                    }
                    done += take;
                    left -= take;
                    if (left > 0.0001f) continue;
                    slot = (slot + 1) % pattern.Length;
                    left = pattern[slot];
                    on = slot % 2 == 0;
                }
            }
        }
    }
}
