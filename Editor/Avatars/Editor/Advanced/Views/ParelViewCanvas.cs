using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// One panel of a settings view. It draws in the panel's own units with y up, fitted into the panel: forward is up in
    /// views from above and right in views from the side. Angles are in degrees, counted from up toward right.
    /// </summary>
    internal sealed class ParelViewCanvas
    {
        private const float ArcStep = 7.5f;
        public static readonly float[] Sides = { -1f, 1f };
        private static GUIStyle _label;
        private readonly Rect _drawing, _labels;
        private Vector2 _origin;
        private float _scale = 1f;

        /// <summary>Draws fitted into <paramref name="drawing"/>; labels may use all of <paramref name="labels"/>.</summary>
        public ParelViewCanvas(Rect drawing, Rect labels)
        {
            _drawing = drawing;
            _labels = labels;
        }

        public static Color Body => EditorGUIUtility.isProSkin ? new Color(0.74f, 0.74f, 0.74f) : new Color(0.3f, 0.3f, 0.3f);
        public static Color Value => EditorGUIUtility.isProSkin ? new Color(1f, 0.77f, 0.25f) : new Color(0.78f, 0.45f, 0f);
        public static Color Game => Faint(Body, 0.45f);

        public static Color Faint(Color colour, float alpha) => new Color(colour.r, colour.g, colour.b, colour.a * alpha);

        public static Vector2 Dir(float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>Shows <paramref name="units"/> (from its lower left corner) centred in the panel, at one scale both ways.</summary>
        public void Fit(Rect units)
        {
            _scale = Mathf.Min(_drawing.width / units.width, _drawing.height / units.height);
            _origin = _drawing.center + new Vector2(-units.center.x, units.center.y) * _scale;
        }

        public void Line(Color colour, float width, params Vector2[] points)
        {
            var gui = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) gui[i] = Point(points[i]);
            Handles.color = colour;
            Handles.DrawAAPolyLine(width, gui);
        }

        public void Wedge(Color colour, Vector2 at, float radius, float from, float to)
        {
            Handles.color = colour;
            // The polygon fill needs convex pieces, so no piece spans more than 90°.
            int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / 90f));
            for (int piece = 0; piece < pieces; piece++)
            {
                Vector2[] arc = ArcPoints(at, radius, Mathf.Lerp(from, to, (float)piece / pieces), Mathf.Lerp(from, to, (float)(piece + 1) / pieces));
                var fan = new Vector3[arc.Length + 1];
                fan[0] = Point(at);
                for (int i = 0; i < arc.Length; i++) fan[i + 1] = Point(arc[i]);
                Handles.DrawAAConvexPolygon(fan);
            }
        }

        public void Arc(Color colour, float width, Vector2 at, float radius, float from, float to, bool dashed = false)
        {
            Vector2[] arc = ArcPoints(at, radius, from, to);
            if (!dashed)
            {
                Line(colour, width, arc);
                return;
            }
            for (int i = 0; i + 1 < arc.Length; i += 2) Line(colour, width, arc[i], arc[i + 1]);
        }

        public void Ring(Color colour, float width, Vector2 at, float radius, bool dashed = false) => Arc(colour, width, at, radius, 0f, 360f, dashed);

        public void Disc(Color colour, Vector2 at, float radius) => Wedge(colour, at, radius, 0f, 360f);

        public void Box(Color colour, Vector2 min, Vector2 max)
        {
            Handles.color = colour;
            Handles.DrawAAConvexPolygon(Point(min), Point(new Vector2(min.x, max.y)), Point(max), Point(new Vector2(max.x, min.y)));
        }

        /// <summary>A foot seen from above, <paramref name="at"/> its middle, its toes toward <paramref name="facing"/>.</summary>
        public void Foot(Color colour, Vector2 at, float facing, float length)
        {
            Vector2 forward = Dir(facing) * (length * 0.5f), side = Dir(facing + 90f) * (length * 0.19f);
            var outline = new Vector2[17];
            for (int i = 0; i < outline.Length; i++)
            {
                float t = i * Mathf.PI * 2f / (outline.Length - 1);
                outline[i] = at + forward * Mathf.Sin(t) + side * Mathf.Cos(t);
            }
            Line(colour, 1.5f, outline);
        }

        /// <summary>A turn of <paramref name="angle"/> away from <paramref name="from"/>: the rest line, the wedge, the turned line, and the game's line where it differs.</summary>
        public void Turn(Vector2 at, float length, float from, float angle, float game)
        {
            Line(Faint(Body, 0.5f), 1f, at, at + Dir(from) * length);
            Wedge(Faint(Value, 0.3f), at, length * 0.7f, from, from + angle);
            if (!Mathf.Approximately(angle, game)) Line(Game, 1.5f, at, at + Dir(from + game) * length);
            Line(Value, 2.5f, at, at + Dir(from + angle) * length);
        }

        /// <summary>Everything within <paramref name="angle"/> either side of <paramref name="facing"/>, and the game's edges where they differ.</summary>
        public void Within(Vector2 at, float radius, float facing, float angle, float game)
        {
            Wedge(Faint(Value, 0.22f), at, radius, facing - angle, facing + angle);
            Line(Value, 1.5f, at + Dir(facing - angle) * radius, at, at + Dir(facing + angle) * radius);
            Arc(Value, 2f, at, radius, facing - angle, facing + angle);
            if (Mathf.Approximately(angle, game)) return;
            Line(Game, 1.5f, at + Dir(facing - game) * radius, at, at + Dir(facing + game) * radius);
        }

        /// <summary>Text with its <paramref name="anchor"/> point at <paramref name="at"/>, kept inside the panel's label area.</summary>
        public void Label(Vector2 at, string text, TextAnchor anchor, Color colour)
        {
            _label ??= new GUIStyle(EditorStyles.miniLabel) { padding = new RectOffset(1, 1, 0, 0), margin = new RectOffset() };
            _label.normal.textColor = colour;
            var content = new GUIContent(text);
            Vector2 size = _label.CalcSize(content);
            Vector3 point = Point(at);
            float x = point.x - size.x * ((int)anchor % 3) * 0.5f, y = point.y - size.y * ((int)anchor / 3) * 0.5f;
            x = Mathf.Clamp(x, _labels.xMin, Mathf.Max(_labels.xMin, _labels.xMax - size.x));
            y = Mathf.Clamp(y, _labels.yMin, Mathf.Max(_labels.yMin, _labels.yMax - size.y));
            GUI.Label(new Rect(x, y, size.x, size.y), content, _label);
        }

        private Vector3 Point(Vector2 units) => new Vector3(_origin.x + units.x * _scale, _origin.y - units.y * _scale, 0f);

        private static Vector2[] ArcPoints(Vector2 at, float radius, float from, float to)
        {
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / ArcStep));
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++) points[i] = at + Dir(Mathf.Lerp(from, to, (float)i / steps)) * radius;
            return points;
        }
    }
}
