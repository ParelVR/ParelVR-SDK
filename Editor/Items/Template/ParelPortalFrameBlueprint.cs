using System.Collections.Generic;
using ParelVR.ItemSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Spec = ParelVR.ItemSDK.ParelPortalFrameSpec;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// The portal frame drawing: front and side views at the reference size with every measurement a modeller needs,
    /// in metres and centimetres, and a title block. Drawn from <see cref="ParelPortalFrameSpec"/>, so it is always
    /// the game's numbers.
    /// </summary>
    public sealed class ParelPortalFrameBlueprint : EditorWindow
    {
        private static readonly Color Paper = new Color(0.955f, 0.945f, 0.918f);
        private static readonly Color Ink = new Color(0.13f, 0.14f, 0.16f);
        private static readonly Color Faint = new Color(0.13f, 0.14f, 0.16f, 0.45f);
        private static readonly Color Keep = new Color(0.78f, 0.22f, 0.16f);
        private static readonly Color Limit = new Color(0.72f, 0.5f, 0.06f);
        private static readonly Color BandFill = new Color(0.13f, 0.14f, 0.16f, 0.12f);

        private static readonly float[] Dash = { 7f, 4f };
        private static readonly float[] DashDot = { 14f, 3f, 2f, 3f };

        private VisualElement sheet;
        private readonly List<Label> labels = new List<Label>();

        [MenuItem("ParelVR/Cosmetics/Portal Frame Blueprint", false, 51)]
        public static void Open()
        {
            var window = GetWindow<ParelPortalFrameBlueprint>("Portal Frame Blueprint");
            window.minSize = new Vector2(860f, 560f);
        }

        private void CreateGUI()
        {
            rootVisualElement.style.backgroundColor = Paper;
            sheet = new VisualElement();
            sheet.style.flexGrow = 1;
            sheet.generateVisualContent += Draw;
            sheet.RegisterCallback<GeometryChangedEvent>(_ => Relabel());
            rootVisualElement.Add(sheet);
        }

        private const float BlockW = 268f, Margin = 36f, Gap = 36f, VerticalLabel = 22f;
        // Front view's reach past the outer limit: the centre-height dimension on the left, two height dimensions on the right.
        private const float FrontLeft = 0.5f, FrontRight = 0.85f, SideLeft = 0.45f;

        // Both views share one scale, side by side from the left, with the title block in the top right clear of them.
        private (ParelBlueprintPen front, ParelBlueprintPen side) Pens(Painter2D painter)
        {
            Rect r = sheet.contentRect;
            float lim = Spec.MaxRadius, d = Spec.MaxHalfDepth;
            float tall = Spec.CentreHeight + lim;
            float metres = lim * 2f + FrontLeft + FrontRight + SideLeft + d * 2f;
            float fixedPx = Margin + VerticalLabel + Gap + 14f + BlockW + 24f;
            float scale = Mathf.Min((r.height - 120f) / tall, (r.width - fixedPx) / metres);
            float floor = r.height - 64f;
            float frontX = Margin + (lim + FrontLeft) * scale;
            float sideX = frontX + (lim + FrontRight) * scale + VerticalLabel + Gap + (d + SideLeft) * scale;
            return (new ParelBlueprintPen(painter, new Vector2(frontX, floor), scale), new ParelBlueprintPen(painter, new Vector2(sideX, floor), scale));
        }

        private void Draw(MeshGenerationContext context)
        {
            var (front, side) = Pens(context.painter2D);
            if (front.Scale <= 0f) return;
            Border(context.painter2D);
            Front(front);
            Side(side);
        }

        private void Border(Painter2D painter)
        {
            Rect r = sheet.contentRect;
            painter.strokeColor = Ink;
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(12f, 12f));
            painter.LineTo(new Vector2(r.width - 12f, 12f));
            painter.LineTo(new Vector2(r.width - 12f, r.height - 12f));
            painter.LineTo(new Vector2(12f, r.height - 12f));
            painter.ClosePath();
            painter.Stroke();
        }

        private static void Front(ParelBlueprintPen pen)
        {
            Vector2 c = new Vector2(0f, Spec.CentreHeight);
            float lim = Spec.MaxRadius, below = Mathf.Asin(Spec.CentreHeight / lim);
            pen.Band(c, Spec.RingInner, Spec.RingOuter, BandFill);
            pen.Circle(c, Spec.RingInner, Faint, 1f);
            pen.Circle(c, Spec.RingOuter, Faint, 1f);
            pen.Circle(c, Spec.OpeningRadius, Ink, 1.6f);
            pen.Circle(c, Spec.ClearRadius, Keep, 1.2f, Dash);
            pen.Arc(c, lim, -below, Mathf.PI + below, Limit, 1.2f, DashDot);
            pen.Ground(-lim - 0.3f, lim + 0.3f, 0f, Ink);
            pen.Line(-lim - 0.15f, c.y, lim + 0.15f, c.y, Faint, 0.8f, DashDot);
            pen.Line(0f, -0.1f, 0f, c.y + lim + 0.15f, Faint, 0.8f, DashDot);
            Figure(pen, 0f);

            pen.Dimension(new Vector2(-Spec.OpeningRadius, c.y), new Vector2(Spec.OpeningRadius, c.y), new Vector2(0f, -0.34f), Ink);
            pen.Dimension(new Vector2(-lim, c.y), new Vector2(lim, c.y), new Vector2(0f, lim + 0.28f), Limit);
            pen.Dimension(new Vector2(-lim, 0f), new Vector2(-lim, c.y), new Vector2(-FrontLeft, 0f), Ink);
            pen.Dimension(new Vector2(lim, 0f), new Vector2(lim, c.y + Spec.RingOuter), new Vector2(0.45f, 0f), Ink);
            pen.Dimension(new Vector2(lim, 0f), new Vector2(lim, c.y + lim), new Vector2(FrontRight, 0f), Limit);
            float sign = Spec.SignHeight;
            pen.Line(-0.35f, sign, 0.35f, sign, Ink, 1.4f);
            pen.Line(0f, sign, 0f, sign + 0.18f, Ink, 1.4f);
        }

        // The reference player, 1.75 m tall, standing in the doorway.
        private static void Figure(ParelBlueprintPen pen, float x)
        {
            float h = Spec.ReferencePlayerHeight;
            pen.Circle(new Vector2(x, h - 0.12f), 0.11f, Ink, 1.2f);
            pen.Line(x - 0.2f, h - 0.27f, x + 0.2f, h - 0.27f, Ink, 1.2f);
            pen.Line(x - 0.2f, h - 0.27f, x - 0.17f, 0.82f, Ink, 1.2f);
            pen.Line(x + 0.2f, h - 0.27f, x + 0.17f, 0.82f, Ink, 1.2f);
            pen.Line(x - 0.14f, 0.9f, x - 0.13f, 0f, Ink, 1.2f);
            pen.Line(x + 0.14f, 0.9f, x + 0.13f, 0f, Ink, 1.2f);
            pen.Line(x - 0.14f, 0.9f, x + 0.14f, 0.9f, Ink, 1.2f);
        }

        private static void Side(ParelBlueprintPen pen)
        {
            float d = Spec.MaxHalfDepth, top = Spec.CentreHeight + Spec.MaxRadius, c = Spec.CentreHeight;
            float ringBottom = c - Spec.RingOuter, ringTop = c + Spec.RingOuter;
            pen.Rect(-0.12f, ringBottom, 0.12f, c - Spec.RingInner, BandFill);
            pen.Rect(-0.12f, c + Spec.RingInner, 0.12f, ringTop, BandFill);
            pen.Line(-d, 0f, -d, top, Limit, 1.2f, DashDot);
            pen.Line(d, 0f, d, top, Limit, 1.2f, DashDot);
            pen.Line(-d, top, d, top, Limit, 1.2f, DashDot);
            pen.Line(0f, c - Spec.ClearRadius, 0f, c + Spec.ClearRadius, Keep, 1.2f, Dash);
            pen.Line(-d - 0.2f, c, d + 0.2f, c, Faint, 0.8f, DashDot);
            pen.Ground(-d - SideLeft, d + 0.15f, 0f, Ink);
            pen.Dimension(new Vector2(-d, top), new Vector2(d, top), new Vector2(0f, 0.25f), Limit);
            pen.Dimension(new Vector2(-0.12f, ringBottom), new Vector2(0.12f, ringBottom), new Vector2(0f, -0.3f), Ink);
        }

        private void Relabel()
        {
            foreach (Label label in labels) label.RemoveFromHierarchy();
            labels.Clear();
            var (front, side) = Pens(null);
            if (front.Scale <= 0f) return;
            FrontLabels(front);
            SideLabels(side);
            TitleBlock();
            sheet.MarkDirtyRepaint();
        }

        private void FrontLabels(ParelBlueprintPen pen)
        {
            float c = Spec.CentreHeight, lim = Spec.MaxRadius;
            Text("FRONT", pen.Px(-lim - 0.3f, c + lim + 0.55f), 12, true);
            Text("Opening Ø " + Spec.Both(Spec.OpeningRadius * 2f), pen.Px(-0.9f, c - 0.38f), 11, false, Ink, true);
            Text("Keep clear: doorway Ø " + Spec.Both(Spec.ClearRadius * 2f), pen.Px(-0.95f, c + Spec.ClearRadius - 0.38f), 10, false, Keep);
            Text("Outer limit Ø " + Spec.Both(lim * 2f), pen.Px(-0.8f, c + lim + 0.32f), 11, false, Limit, true);
            Text("Built-in ring\n" + Spec.Both(Spec.RingInner) + " to\n" + Spec.Both(Spec.RingOuter) + "\nfrom the middle", pen.Px(-Spec.RingOuter * 0.71f - 1.1f, c + Spec.RingOuter * 0.71f + 0.15f), 10, false, Faint, true);
            Upright(Spec.Both(c), pen.Px(-lim - FrontLeft, c * 0.5f), Ink);
            Upright(Spec.Both(c + Spec.RingOuter), pen.Px(lim + 0.45f, (c + Spec.RingOuter) * 0.5f), Ink);
            Upright(Spec.Both(c + lim), pen.Px(lim + FrontRight, (c + lim) * 0.5f), Limit);
            Text("World card", pen.Px(0.42f, Spec.SignHeight + 0.12f), 10);
            Text("Player " + Spec.Both(Spec.ReferencePlayerHeight), pen.Px(0.25f, 1.15f), 10);
            Text("Floor · origin under the middle", pen.Px(lim - 1.9f, -0.1f), 10);
        }

        private void SideLabels(ParelBlueprintPen pen)
        {
            float d = Spec.MaxHalfDepth, top = Spec.CentreHeight + Spec.MaxRadius;
            Text("SIDE", pen.Px(-d - 0.45f, top + 0.55f), 12, true);
            Text("Depth\n" + Spec.Both(d * 2f), pen.Px(-d, top + 0.68f), 10, false, Limit);
            Text("Ring " + Spec.Both(0.24f), pen.Px(0.2f, -0.2f), 10, false, Faint);
            Text("Doorway plane", pen.Px(0.08f, Spec.CentreHeight + 0.2f), 10, false, Keep);
            Text("Players walk\nthrough along Z", pen.Px(d + 0.08f, Spec.CentreHeight - 0.25f), 10, false, Faint);
        }

        private void TitleBlock()
        {
            Rect r = sheet.contentRect;
            var block = new Label(
                "PARELVR · PORTAL FRAME · REFERENCE SIZE\n" +
                "Units        metres (centimetres)\n" +
                "Model at     player 1.75 m, opening Ø 3.50 m\n" +
                "In the game  scaled evenly, 0.90× to 2.23×\n" +
                "             (openings 3.15 m to 7.80 m)\n" +
                "Origin       on the floor, under the middle\n" +
                "Axes         X right · Y up · Z through\n" +
                "Triangles    " + Spec.MaxTrianglesPc.ToString("N0") + " PC · " + Spec.MaxTrianglesQuest.ToString("N0") + " Quest");
            block.style.position = Position.Absolute;
            block.style.right = 24f;
            block.style.top = 24f;
            block.style.width = BlockW;
            block.style.whiteSpace = WhiteSpace.Pre;
            block.style.paddingLeft = 10f;
            block.style.paddingRight = 10f;
            block.style.paddingTop = 8f;
            block.style.paddingBottom = 8f;
            block.style.borderTopWidth = block.style.borderBottomWidth = block.style.borderLeftWidth = block.style.borderRightWidth = 1.2f;
            block.style.borderTopColor = block.style.borderBottomColor = block.style.borderLeftColor = block.style.borderRightColor = Ink;
            block.style.color = Ink;
            block.style.fontSize = 10;
            block.style.unityFontDefinition = FontDefinition.FromFont(MonoFont());
            sheet.Add(block);
            labels.Add(block);
        }

        private static Font mono;

        // The title block lines up in columns, so it is set in the system's monospaced font.
        private static Font MonoFont()
        {
            if (mono == null) mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Menlo", "DejaVu Sans Mono", "Courier New" }, 11);
            return mono != null ? mono : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private const float UprightLength = 150f;

        // A vertical dimension's figure, read from below, just right of its line and centred on it.
        private void Upright(string text, Vector2 middle, Color colour)
        {
            var label = new Label(text);
            label.style.position = Position.Absolute;
            label.style.width = UprightLength;
            label.style.height = 16f;
            label.style.left = middle.x + 3f;
            label.style.top = middle.y + UprightLength * 0.5f;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.fontSize = 11;
            label.style.color = colour;
            label.style.transformOrigin = new TransformOrigin(0f, 0f);
            label.style.rotate = new Rotate(-90f);
            sheet.Add(label);
            labels.Add(label);
        }

        private void Text(string text, Vector2 at, int size, bool heading = false, Color? colour = null, bool onPaper = false)
        {
            var label = new Label(text);
            label.style.position = Position.Absolute;
            label.style.left = at.x;
            label.style.top = at.y - size;
            label.style.fontSize = size;
            label.style.color = colour ?? Ink;
            label.style.unityFontStyleAndWeight = heading ? FontStyle.Bold : FontStyle.Normal;
            label.style.letterSpacing = heading ? 2f : 0f;
            label.style.paddingLeft = label.style.paddingRight = 2f;
            if (onPaper) label.style.backgroundColor = Paper;
            sheet.Add(label);
            labels.Add(label);
        }
    }
}
