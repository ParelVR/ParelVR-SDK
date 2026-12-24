using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ParelVR.SDK.Core.ControlPanel;
using ParelVR.SDK.Items.Build;
using ParelVR.SDK.Items.Template;
using ParelVR.SDK.Items.Validation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static ParelVR.SDK.Core.ControlPanel.ParelUi;

namespace ParelVR.SDK.Items.UI
{
    public sealed partial class ItemsBuilderTab
    {
        private TextField _name;
        private TextField _description;
        private TextField _tags;
        private Image _picture;
        private Texture2D _pictureTexture;
        private byte[] _pictureBytes;
        private bool _picturePng;
        private List<ParelItemCheck> _checks = new List<ParelItemCheck>();

        private void BuildPickCard(VisualElement parent)
        {
            VisualElement card = Card(parent, Cosmetics ? "Portal Frame" : "Prop");
            if (_roots.Count == 0)
            {
                card.Add(Hint(Cosmetics
                    ? "There is no Portal Frame in the open scenes. Start from the starter frame (a plain steel ring at the right size, to replace with your model), or add a Portal Frame component to your own model's root."
                    : "There is no Prop in the open scenes. Start from the starter torch, or add a Prop Descriptor to your own model's root."));
                VisualElement buttons = Row();
                buttons.style.marginTop = 8;
                buttons.Add(Button(Cosmetics ? "New Portal Frame" : "New Prop", () =>
                {
                    _current = Cosmetics ? ParelItemTemplates.NewPortalFrame() : ParelItemTemplates.NewProp();
                    Render();
                }, "bk-btn-primary"));
                if (Cosmetics) AddTemplateButtons(buttons);
                card.Add(buttons);
                return;
            }

            var names = _roots.Select(r => r.name).ToList();
            var picker = new DropdownField(Cosmetics ? "Frame" : "Prop", names, Mathf.Max(0, _roots.IndexOf(_current)));
            picker.AddToClassList("bk-field");
            picker.RegisterValueChangedCallback(evt =>
            {
                int index = names.IndexOf(evt.newValue);
                _current = index >= 0 ? _roots[index] : _current;
                _pictureTexture = null;
                _pictureBytes = null;
                Render();
            });
            card.Add(picker);
            string id = RootOf(_current)?.ItemId;
            card.Add(Hint(string.IsNullOrEmpty(id) ? "Not published yet." : "Publishes to " + id + "."));
            if (!Cosmetics) return;
            VisualElement row = Row();
            row.style.marginTop = 8;
            AddTemplateButtons(row);
            card.Add(row);
        }

        private static void AddTemplateButtons(VisualElement row)
        {
            row.Add(Button("Blueprint (m / cm)", ParelPortalFrameBlueprint.Open));
            row.Add(Button("Export Template OBJ", ParelFrameObjExport.Export));
        }

        private void BuildDetailsCard(VisualElement parent)
        {
            VisualElement card = Card(parent, "Details");
            Draft draft = DraftFor(_current);
            _name = DraftField(card, "Name", draft.name, 60, false, v => draft.name = v);
            _description = DraftField(card, "Description", draft.description, 500, true, v => draft.description = v);
            _tags = DraftField(card, "Tags", draft.tags, 120, false, v => draft.tags = v);
            card.Add(Hint("Tags: up to 10, separated by commas. Buyers search by name, tags and creator."));

            card.Add(FieldLabel("Market picture"));
            VisualElement row = Row();
            row.style.alignItems = Align.FlexStart;
            row.Add(PictureFrame(256, 144, out _picture, "No picture yet"));
            if (_pictureTexture != null) _picture.image = _pictureTexture;
            var buttons = new VisualElement();
            buttons.style.marginLeft = 12;
            buttons.Add(Button("Frame it automatically", () => SetPicture(ParelItemPicture.Framed(_current))));
            buttons.Add(Button("Use the Scene View", () => SetPicture(ParelItemPicture.SceneView())));
            buttons.Add(Button("Choose an image...", ChoosePicture));
            row.Add(buttons);
            card.Add(row);
        }

        private static readonly List<string> VisibilityLabels = new List<string> { "Public", "Private" };

        private void BuildVisibilityCard(VisualElement parent)
        {
            VisualElement card = Card(parent, "Visibility");
            Draft draft = DraftFor(_current);
            var field = new DropdownField(VisibilityLabels, draft.listed ? 0 : 1);
            field.AddToClassList("bk-field");
            card.Add(field);
            Label hint = Hint(VisibilityHint(draft.listed));
            card.Add(hint);
            field.RegisterValueChangedCallback(evt =>
            {
                draft.listed = evt.newValue == VisibilityLabels[0];
                hint.text = VisibilityHint(draft.listed);
            });
        }

        private static string VisibilityHint(bool listed) => listed
            ? "Anyone can find it on the Market once staff approve it. It is free; a price in Credits (ParelVR+) is set in the Content Manager."
            : "Not on the Market. Only you can use it.";

        // What was typed for each item, kept while the panel redraws.
        private sealed class Draft
        {
            public string name, description = "", tags = "";
            public bool listed = true;
        }

        private readonly Dictionary<GameObject, Draft> _drafts = new Dictionary<GameObject, Draft>();

        private Draft DraftFor(GameObject root)
        {
            if (!_drafts.TryGetValue(root, out Draft draft)) _drafts[root] = draft = new Draft { name = root.name };
            return draft;
        }

        private static TextField DraftField(VisualElement card, string label, string value, int max, bool multiline, Action<string> changed)
        {
            var field = new TextField(label) { value = value ?? "", maxLength = max, multiline = multiline };
            field.AddToClassList("bk-field");
            if (multiline) field.style.minHeight = 60;
            field.RegisterValueChangedCallback(evt => changed(evt.newValue));
            card.Add(field);
            return field;
        }

        private void SetPicture(Texture2D texture)
        {
            if (texture == null) return;
            _pictureTexture = texture;
            _pictureBytes = texture.EncodeToPNG();
            _picturePng = true;
            if (_picture != null) _picture.image = texture;
        }

        private void ChoosePicture()
        {
            string path = EditorUtility.OpenFilePanelWithFilters("Market picture", "", new[] { "Images", "png,jpg,jpeg" });
            if (string.IsNullOrEmpty(path)) return;
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length > 10 * 1024 * 1024)
            {
                EditorUtility.DisplayDialog("Market picture", "That image is over 10 MB. Use a smaller one.", "OK");
                return;
            }
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(bytes)) return;
            _pictureTexture = texture;
            _pictureBytes = bytes;
            _picturePng = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
            _picture.image = texture;
        }

        private void BuildChecksCard(VisualElement parent)
        {
            VisualElement card = Card(parent, "Checks");
            _checks = ParelItemChecks.Run(_current, out ParelItemStats stats);
            card.Add(Hint($"{stats.Triangles:N0} triangles · {stats.MaterialSlots} material slots · " +
                          (stats.HasRenderers ? $"{ParelItemChecks.Both(stats.LocalBounds.size.x)} wide, {ParelItemChecks.Both(stats.LocalBounds.size.y)} tall" : "nothing drawn")));
            if (_checks.Count == 0) card.Add(Pill("Ready to publish", "bk-pill-good"));
            foreach (ParelItemCheck check in _checks.OrderByDescending(c => c.Blocks)) card.Add(CheckRow(check));
            card.Add(Button("Check again", Render));
        }

        private static VisualElement CheckRow(ParelItemCheck check)
        {
            VisualElement row = Row();
            row.style.alignItems = Align.FlexStart;
            row.style.marginTop = 6;
            Label pill = Pill(check.Blocks ? "Fix" : "Note", check.Blocks ? "bk-pill-bad" : "bk-pill-warn");
            pill.style.flexShrink = 0;
            row.Add(pill);
            Label text = Hint(check.Message);
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            row.Add(text);
            if (check.Focus != null)
            {
                Button select = Button("Select", () =>
                {
                    Selection.activeObject = check.Focus;
                    EditorGUIUtility.PingObject(check.Focus);
                });
                select.style.flexShrink = 0;
                row.Add(select);
            }
            return row;
        }
    }
}
