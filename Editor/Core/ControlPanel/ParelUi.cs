using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Core.ControlPanel
{
    /// <summary>
    /// The Control Panel's small building blocks (cards, labels, pills, buttons) on Theme.uss's classes, for tabs to
    /// share. The avatar tab still has its own copies from before this existed.
    /// </summary>
    public static class ParelUi
    {
        public static readonly Color FrameColor = new Color(0.08f, 0.08f, 0.11f, 1f);

        public static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("bk-row");
            return row;
        }

        public static VisualElement Spacer()
        {
            var spacer = new VisualElement();
            spacer.AddToClassList("bk-spacer");
            return spacer;
        }

        public static VisualElement Card(VisualElement parent, string title = null)
        {
            var card = new VisualElement();
            card.AddToClassList("bk-card");
            if (!string.IsNullOrEmpty(title))
            {
                var label = new Label(title);
                label.AddToClassList("bk-card-title");
                card.Add(label);
            }
            parent?.Add(card);
            return card;
        }

        public static Label Bold(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bk-label");
            return label;
        }

        public static Label FieldLabel(string text)
        {
            Label label = Bold(text);
            label.style.marginTop = 10;
            return label;
        }

        public static Label Hint(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bk-hint");
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        public static Label Pill(string text, string modifierClass)
        {
            var pill = new Label(text);
            pill.AddToClassList("bk-pill");
            pill.AddToClassList(modifierClass);
            pill.style.marginRight = 6;
            pill.style.marginBottom = 4;
            return pill;
        }

        public static Button Button(string text, Action onClick, string modifierClass = null)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("bk-btn");
            if (!string.IsNullOrEmpty(modifierClass)) button.AddToClassList(modifierClass);
            return button;
        }

        /// <summary>A property row: the name on the left; what is returned holds the value on the right.</summary>
        public static VisualElement Prop(VisualElement parent, string name)
        {
            var row = new VisualElement();
            row.AddToClassList("bk-prop");
            var label = new Label(name);
            label.AddToClassList("bk-prop-label");
            row.Add(label);
            var value = new VisualElement();
            value.AddToClassList("bk-prop-value");
            row.Add(value);
            parent.Add(row);
            return value;
        }

        /// <summary>A dark frame holding a picture, with <paramref name="emptyText"/> showing while it has none.</summary>
        public static VisualElement PictureFrame(float width, float height, out Image image, string emptyText)
        {
            var frame = new VisualElement();
            frame.style.width = width;
            frame.style.height = height;
            frame.style.flexShrink = 0;
            frame.style.backgroundColor = FrameColor;
            frame.style.overflow = Overflow.Hidden;

            Label empty = Hint(emptyText);
            empty.style.position = Position.Absolute;
            empty.style.left = 0;
            empty.style.right = 0;
            empty.style.top = 0;
            empty.style.bottom = 0;
            empty.style.unityTextAlign = TextAnchor.MiddleCenter;
            frame.Add(empty);

            image = new Image { scaleMode = ScaleMode.ScaleAndCrop };
            image.style.position = Position.Absolute;
            image.style.left = 0;
            image.style.right = 0;
            image.style.top = 0;
            image.style.bottom = 0;
            frame.Add(image);
            return frame;
        }
    }
}
