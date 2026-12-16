using UnityEngine;
using UnityEngine.UIElements;

// A tutorial's voice: the Dog Kingdom's radio announcer, her face beside a speech bubble saying what to do. Placed by whoever shows it, at the top
// or the bottom of the screen, out of the way of what it points at.
public sealed class GuideSpeaker : VisualElement
{
    const float Face = 110f;
    const string Name = "Dog Kingdom Radio";
    readonly Label _text;

    public GuideSpeaker()
    {
        pickingMode = PickingMode.Ignore;
        style.position = Position.Absolute;
        style.left = style.right = 0;
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.Center;
        style.alignItems = Align.Center;

        var face = new Image { image = CardPortrait.Of(TroopFigure.AnnouncerDog), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
        face.style.width = face.style.height = Face;
        face.style.backgroundColor = new Color(0.98f, 0.92f, 0.75f);
        face.style.borderTopLeftRadius = face.style.borderTopRightRadius = face.style.borderBottomLeftRadius =
            face.style.borderBottomRightRadius = Face * 0.5f;
        face.style.borderLeftWidth = face.style.borderRightWidth = face.style.borderTopWidth = face.style.borderBottomWidth = 4f;
        face.style.borderLeftColor = face.style.borderRightColor = face.style.borderTopColor = face.style.borderBottomColor =
            new Color(0.35f, 0.24f, 0.12f);
        Add(face);

        var column = new VisualElement { pickingMode = PickingMode.Ignore };
        column.style.marginLeft = 14f;
        column.style.alignItems = Align.FlexStart;
        Add(column);

        var name = new Label(Name) { pickingMode = PickingMode.Ignore };
        name.style.marginBottom = 4f;
        name.style.paddingLeft = name.style.paddingRight = 10f;
        name.style.paddingTop = name.style.paddingBottom = 2f;
        name.style.fontSize = 16;
        name.style.unityFontStyleAndWeight = FontStyle.Bold;
        name.style.color = Color.white;
        name.style.backgroundColor = new Color(0.92f, 0.42f, 0.6f);
        name.style.borderTopLeftRadius = name.style.borderTopRightRadius = name.style.borderBottomLeftRadius =
            name.style.borderBottomRightRadius = 10f;
        column.Add(name);

        var bubble = new VisualElement { pickingMode = PickingMode.Ignore };
        bubble.style.maxWidth = 520f;
        bubble.style.paddingLeft = bubble.style.paddingRight = 18f;
        bubble.style.paddingTop = bubble.style.paddingBottom = 12f;
        bubble.style.backgroundColor = Color.white;
        bubble.style.borderTopLeftRadius = bubble.style.borderTopRightRadius = bubble.style.borderBottomLeftRadius =
            bubble.style.borderBottomRightRadius = 16f;
        bubble.style.borderLeftWidth = bubble.style.borderRightWidth = bubble.style.borderTopWidth = bubble.style.borderBottomWidth = 3f;
        bubble.style.borderLeftColor = bubble.style.borderRightColor = bubble.style.borderTopColor = bubble.style.borderBottomColor =
            new Color(0.35f, 0.24f, 0.12f);
        column.Add(bubble);

        _text = new Label { pickingMode = PickingMode.Ignore };
        _text.style.fontSize = 24;
        _text.style.unityFontStyleAndWeight = FontStyle.Bold;
        _text.style.color = new Color(0.2f, 0.14f, 0.08f);
        _text.style.whiteSpace = WhiteSpace.Normal;
        bubble.Add(_text);
    }

    public string Text { set => _text.text = value; }

    // Near the top of the screen, or near the bottom.
    public void Place(bool top)
    {
        style.top = top ? 40f : StyleKeyword.Auto;
        style.bottom = top ? StyleKeyword.Auto : 170f;
    }
}
