using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    // A live picture of an element that stands elsewhere: the same shape, words and badges, whatever sticks out of it included.
    // The element itself is not touched: it keeps its place, its parent and its touches. Follow is asked every frame, so a
    // button pressed in or a number counting shows here too.
    public sealed class ElementMirror : VisualElement
    {
        static readonly StyleList<TimeValue> AtOnce = new(new System.Collections.Generic.List<TimeValue> { new(0f) });
        VisualElement _source;

        public ElementMirror()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.width = style.height = 0f;
            style.transformOrigin = new TransformOrigin(0f, 0f);
        }

        public void Follow(VisualElement source)
        {
            var from = source.hierarchy.parent;
            if (from == null || parent == null || float.IsNaN(source.layout.width)) return;
            if (source != _source)
            {
                Drop();
                _source = source;
                for (var e = source; e != null; e = e.hierarchy.parent)
                    for (int i = 0; i < e.styleSheets.count; i++)
                        if (!styleSheets.Contains(e.styleSheets[i])) styleSheets.Add(e.styleSheets[i]);
                hierarchy.Add(Copy(source));
            }
            // Stands where the source's parent does, at its scale.
            Vector2 origin = parent.WorldToLocal(from.LocalToWorld(Vector2.zero));
            float scale = (parent.WorldToLocal(from.LocalToWorld(Vector2.right)) - origin).magnitude;
            style.left = origin.x;
            style.top = origin.y;
            style.scale = new Scale(new Vector2(scale, scale));
            Match(source, hierarchy[0], Vector2.zero);
        }

        public void Drop()
        {
            if (_source == null) return;
            _source = null;
            hierarchy.Clear();
            styleSheets.Clear();
        }

        // The classes are for the few styles that cannot be read off an element (overflow, text auto size).
        static VisualElement Copy(VisualElement source)
        {
            VisualElement copy;
            if (source is TextElement) copy = new TextElement { displayTooltipWhenElided = false };
            else copy = new VisualElement { generateVisualContent = source.generateVisualContent };
            copy.userData = source;
            copy.pickingMode = PickingMode.Ignore;
            foreach (string name in source.GetClasses()) copy.AddToClassList(name);
            return copy;
        }

        // inset: an absolute child is placed from inside its parent's border, its layout told from outside it.
        static void Match(VisualElement source, VisualElement copy, Vector2 inset)
        {
            var from = source.resolvedStyle;
            copy.style.display = from.display;
            if (from.display == DisplayStyle.None) return;
            Dress(source, from, copy.style, inset);
            if (source is TextElement words)
            {
                var text = (TextElement)copy;
                text.enableRichText = words.enableRichText;
                text.parseEscapeSequences = words.parseEscapeSequences;
                text.text = words.text;
            }
            else if (copy.generateVisualContent != null) copy.MarkDirtyRepaint();

            int count = source.hierarchy.childCount;
            var border = new Vector2(from.borderLeftWidth, from.borderTopWidth);
            for (int i = 0; i < count; i++)
            {
                var child = source.hierarchy[i];
                if (i >= copy.hierarchy.childCount || copy.hierarchy[i].userData != child)
                {
                    while (copy.hierarchy.childCount > i) copy.hierarchy.RemoveAt(i);
                    copy.hierarchy.Add(Copy(child));
                }
                Match(child, copy.hierarchy[i], border);
            }
            while (copy.hierarchy.childCount > count) copy.hierarchy.RemoveAt(count);
        }

        static void Dress(VisualElement source, IResolvedStyle from, IStyle to, Vector2 inset)
        {
            to.transitionDuration = AtOnce;
            to.transitionDelay = AtOnce;

            Rect at = source.layout;
            to.position = Position.Absolute;
            to.left = at.x - inset.x;
            to.top = at.y - inset.y;
            to.right = to.bottom = StyleKeyword.Auto;
            to.width = at.width;
            to.height = at.height;
            to.minWidth = to.minHeight = 0f;
            to.maxWidth = to.maxHeight = StyleKeyword.None;
            to.marginLeft = to.marginRight = to.marginTop = to.marginBottom = 0f;
            to.paddingLeft = from.paddingLeft;
            to.paddingRight = from.paddingRight;
            to.paddingTop = from.paddingTop;
            to.paddingBottom = from.paddingBottom;
            to.overflow = source.style.overflow;
            to.transformOrigin = new TransformOrigin(from.transformOrigin.x, from.transformOrigin.y);
            to.translate = new Translate(from.translate.x, from.translate.y);
            to.rotate = from.rotate;
            to.scale = from.scale;
            to.opacity = from.opacity;
            to.visibility = from.visibility;

            to.backgroundColor = from.backgroundColor;
            to.backgroundImage = from.backgroundImage;
            to.unityBackgroundImageTintColor = from.unityBackgroundImageTintColor;
            to.backgroundPositionX = from.backgroundPositionX;
            to.backgroundPositionY = from.backgroundPositionY;
            to.backgroundRepeat = from.backgroundRepeat;
            to.backgroundSize = from.backgroundSize;
            to.unitySliceLeft = from.unitySliceLeft;
            to.unitySliceRight = from.unitySliceRight;
            to.unitySliceTop = from.unitySliceTop;
            to.unitySliceBottom = from.unitySliceBottom;
            to.unitySliceScale = from.unitySliceScale;
            to.unitySliceType = from.unitySliceType;

            to.borderLeftWidth = from.borderLeftWidth;
            to.borderRightWidth = from.borderRightWidth;
            to.borderTopWidth = from.borderTopWidth;
            to.borderBottomWidth = from.borderBottomWidth;
            to.borderLeftColor = from.borderLeftColor;
            to.borderRightColor = from.borderRightColor;
            to.borderTopColor = from.borderTopColor;
            to.borderBottomColor = from.borderBottomColor;
            to.borderTopLeftRadius = from.borderTopLeftRadius;
            to.borderTopRightRadius = from.borderTopRightRadius;
            to.borderBottomLeftRadius = from.borderBottomLeftRadius;
            to.borderBottomRightRadius = from.borderBottomRightRadius;

            if (source is not TextElement) return;
            to.color = from.color;
            to.fontSize = from.fontSize;
            to.unityFont = from.unityFont;
            to.unityFontDefinition = from.unityFontDefinition;
            to.unityFontStyleAndWeight = from.unityFontStyleAndWeight;
            to.unityTextAlign = from.unityTextAlign;
            to.unityTextAutoSize = source.style.unityTextAutoSize;
            to.unityTextOutlineColor = from.unityTextOutlineColor;
            to.unityTextOutlineWidth = from.unityTextOutlineWidth;
            to.textShadow = from.textShadow;
            to.letterSpacing = from.letterSpacing;
            to.wordSpacing = from.wordSpacing;
            to.unityParagraphSpacing = from.unityParagraphSpacing;
            to.whiteSpace = from.whiteSpace;
            to.textOverflow = from.textOverflow;
            to.unityTextOverflowPosition = from.unityTextOverflowPosition;
        }
    }
}
