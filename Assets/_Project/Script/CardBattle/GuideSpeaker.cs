using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The box a line stands in. In a story someone says it: a face, a name, a tail to the bubble. A guide to playing is the
// text alone, nobody telling it.
public sealed class GuideSpeaker : VisualElement
{
    readonly Label _text;
    readonly Label _name;
    readonly Image _face;
    readonly VisualElement _next;
    readonly IVisualElementScheduledItem _hop;

    public GuideSpeaker(bool story = false)
    {
        pickingMode = PickingMode.Ignore;
        styleSheets.Add(Kit.Style("Dialogue"));
        AddToClassList("dialogue");
        EnableInClassList("dialogue--story", story);

        if (story)
        {
            var rim = new VisualElement { pickingMode = PickingMode.Ignore };
            rim.AddToClassList("dialogue-rim");
            Add(rim);
            var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.AddToClassList("dialogue-portrait");
            _face = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            portrait.Add(_face);
            rim.Add(portrait);
        }

        var bubble = new VisualElement { pickingMode = PickingMode.Ignore };
        bubble.AddToClassList("dialogue-bubble");
        Add(bubble);
        if (story)
        {
            var tail = new VisualElement { pickingMode = PickingMode.Ignore };
            tail.AddToClassList("dialogue-tail");
            bubble.Add(tail);
            _name = new Label { pickingMode = PickingMode.Ignore };
            _name.AddToClassList("kit");
            _name.AddToClassList("dialogue-name");
            bubble.Add(_name);
        }
        _text = new Label { pickingMode = PickingMode.Ignore };
        _text.AddToClassList("body-text");
        _text.AddToClassList("dialogue-text");
        bubble.Add(_text);
        if (!story) return;
        _next = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
        _next.AddToClassList("dialogue-next");
        bubble.Add(_next);
        _hop = _next.schedule.Execute(() => _next.style.translate = new Translate(0f, -GuideArrow.Bob)).Every(Kit.EachFrame);
        ShowNext = false;
    }

    public string Text { set => _text.text = value; }
    public bool ShowNext
    {
        set
        {
            _next.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            if (value) _hop.Resume(); else _hop.Pause();
        }
    }

    public void SetSpeaker(Speaker who)
    {
        EnableInClassList("dialogue--right", who.Right);
        EnableInClassList("dialogue--card", who.Drawn);
        _face.image = who.Face;
        _name.text = L.Text(who.NameKey);
    }

    // Narrows a line of several rows as far as it keeps their number, so no row is left with a word alone.
    public void Balance(string message, int steps)
    {
        _text.style.maxWidth = StyleKeyword.None;
        float wide = _text.parent.contentRect.width;
        if (float.IsNaN(wide) || wide <= 0f) return;
        float Rows(string text, float width) =>
            _text.MeasureTextSize(text, width, MeasureMode.AtMost, 0f, MeasureMode.Undefined).y;
        float height = Rows(message, wide);
        if (height <= Rows("A", wide) * 1.5f) return;
        float narrow = 0f;
        for (int i = 0; i < steps; i++)
        {
            float middle = (narrow + wide) / 2f;
            if (Rows(message, middle) > height + 1f) narrow = middle;
            else wide = middle;
        }
        // The label's own padding is outside what was measured, and half typed a row comes out a little wider.
        const float Spare = 14f;
        _text.style.maxWidth = Mathf.Ceil(wide) + _text.resolvedStyle.paddingLeft + _text.resolvedStyle.paddingRight + Spare;
    }

    public void Place(bool top)
    {
        style.top = top ? 40f : StyleKeyword.Auto;
        style.bottom = top ? StyleKeyword.Auto : 170f;
    }
}
