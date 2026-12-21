using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class GuideSpeaker : VisualElement
{
    readonly Label _text;
    readonly Label _name;
    readonly Image _face;
    readonly Label _next;

    public GuideSpeaker(bool story = false)
    {
        pickingMode = PickingMode.Ignore;
        styleSheets.Add(Resources.Load<StyleSheet>("Dialogue"));
        AddToClassList("dialogue");
        EnableInClassList("dialogue--story", story);

        var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
        portrait.AddToClassList("dialogue-portrait");
        _face = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
        portrait.Add(_face);
        Add(portrait);

        var bubble = new VisualElement { pickingMode = PickingMode.Ignore };
        bubble.AddToClassList("dialogue-bubble");
        Add(bubble);
        var tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("dialogue-tail");
        bubble.Add(tail);
        _name = new Label { pickingMode = PickingMode.Ignore };
        _name.AddToClassList("kit");
        _name.AddToClassList("dialogue-name");
        bubble.Add(_name);
        _text = new Label { pickingMode = PickingMode.Ignore };
        _text.AddToClassList("body-text");
        _text.AddToClassList("dialogue-text");
        bubble.Add(_text);
        _next = new Label("▼") { pickingMode = PickingMode.Ignore };
        _next.AddToClassList("dialogue-next");
        bubble.Add(_next);
        ShowNext = false;
        if (!story) SetSpeaker(TroopFigure.AnnouncerDog, "speaker.radio", false);
    }

    public string Text { set => _text.text = value; }
    public bool ShowNext { set => _next.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

    public void SetSpeaker(TroopFigure figure, string speakerKey, bool right)
    {
        EnableInClassList("dialogue--right", right);
        _face.image = CardPortrait.Of(figure);
        _name.text = L.Text(speakerKey);
    }

    public void Place(bool top)
    {
        style.top = top ? 40f : StyleKeyword.Auto;
        style.bottom = top ? StyleKeyword.Auto : 170f;
    }
}
