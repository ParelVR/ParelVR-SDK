using System;
using System.Collections.Generic;
using ParelVR.AvatarSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Small drawings at the top of an open settings group that show its current values on a body: angles as wedges,
    /// sizes to scale, the game's value as a faint line where it differs. The previews can't run most of these
    /// settings, since the game applies them in its own drivers (docs/advanced-avatar-descriptor.md).
    /// </summary>
    internal static class ParelSettingViews
    {
        private const float PanelWidth = 120f, MostPanelWidth = 170f, PanelHeight = 100f, CaptionHeight = 15f, Gap = 4f, Padding = 6f, Margin = 40f;
        private static GUIStyle _caption;

        public readonly struct Panel
        {
            public readonly string Caption;
            public readonly Action<ParelViewCanvas> Draw;

            public Panel(string caption, Action<ParelViewCanvas> draw)
            {
                Caption = caption;
                Draw = draw;
            }
        }

        private static readonly Dictionary<(Type, string), Func<ParelAvatarSection, Panel[]>> Views = new Dictionary<(Type, string), Func<ParelAvatarSection, Panel[]>>
        {
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.BowMaxSpec.Group)] = s => ParelSpineViews.Spine((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.StepDistanceSpec.Group)] = s => ParelStepViews.Steps((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.KneesOutSpec.Group)] = s => ParelStepViews.Feet((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.RoomWalkStartSpec.Group)] = s => ParelStepViews.RoomWalk((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.ShoulderLiftMaxSpec.Group)] = s => ParelArmViews.Arms((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarBodyIK), ParelAvatarBodyIK.ChestSizeSpec.Group)] = s => ParelArmViews.Trackers((ParelAvatarBodyIK)s),
            [(typeof(ParelAvatarHeadNeck), ParelAvatarHeadNeck.TurnPastSpec.Group)] = s => ParelHeadTurnViews.VrTurn((ParelAvatarHeadNeck)s),
            [(typeof(ParelAvatarHeadNeck), ParelAvatarHeadNeck.DesktopChestSpec.Group)] = s => ParelHeadTurnViews.DesktopLook((ParelAvatarHeadNeck)s),
        };

        private static Color Background => EditorGUIUtility.isProSkin ? new Color(0f, 0f, 0f, 0.2f) : new Color(0f, 0f, 0f, 0.07f);

        /// <summary>The group's view; nothing for groups without one.</summary>
        public static void Draw(ParelAvatarSection section, string group)
        {
            if (!Views.TryGetValue((section.GetType(), group), out Func<ParelAvatarSection, Panel[]> view)) return;
            Panel[] panels = view(section);
            int perRow = Mathf.Clamp(Mathf.FloorToInt((EditorGUIUtility.currentViewWidth - Margin + Gap) / (PanelWidth + Gap)), 1, panels.Length);
            int rows = (panels.Length + perRow - 1) / perRow;
            Rect area = EditorGUI.IndentedRect(EditorGUILayout.GetControlRect(false, rows * (PanelHeight + Gap)));
            if (Event.current.type != EventType.Repaint) return;
            float width = Mathf.Min(MostPanelWidth, (area.width - (perRow - 1) * Gap) / perRow);
            Color handles = Handles.color;
            for (int i = 0; i < panels.Length; i++)
            {
                DrawPanel(panels[i], new Rect(area.x + i % perRow * (width + Gap), area.y + i / perRow * (PanelHeight + Gap), width, PanelHeight));
            }
            Handles.color = handles;
        }

        private static void DrawPanel(Panel panel, Rect slot)
        {
            EditorGUI.DrawRect(slot, Background);
            var drawing = new Rect(slot.x + Padding, slot.y + Padding, slot.width - 2f * Padding, slot.height - CaptionHeight - Padding);
            panel.Draw(new ParelViewCanvas(drawing, new Rect(slot.x, slot.y, slot.width, slot.height - CaptionHeight)));
            _caption ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            GUI.Label(new Rect(slot.x, slot.yMax - CaptionHeight, slot.width, CaptionHeight), panel.Caption, _caption);
        }
    }
}
