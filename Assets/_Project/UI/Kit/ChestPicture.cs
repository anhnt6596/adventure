using UnityEngine;
using UnityEngine.UIElements;

// A chest whose lid comes off: it rocks while it waits to be opened, then the lid flies up and away.
public sealed class ChestPicture : VisualElement
{
    const float Rock = 5f;   // degrees
    readonly VisualElement _lid;

    public ChestPicture(ChestDef chest)
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("chest-picture");
        AddToClassList("chest-picture--" + chest.id);   // a kind with its own look has a style for it
        Part("chest-picture__base");
        _lid = Part("chest-picture__lid");
    }

    VisualElement Part(string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList("chest-picture__part");
        part.AddToClassList(cls);
        Add(part);
        return part;
    }

    public void Wait(float clock) =>
        style.rotate = new Rotate(Angle.Degrees(Mathf.Sin(clock * 18f) * Rock * (.5f + .5f * Mathf.Abs(Mathf.Sin(clock * 2f)))));

    // k from 0, shut, to 1, the lid gone.
    public void Open(float k)
    {
        style.rotate = new Rotate(Angle.Degrees(0f));
        float squash = Mathf.Sin(Mathf.Clamp01(k * 2f) * Mathf.PI);
        style.scale = new Scale(new Vector3(1f + .12f * squash, 1f - .1f * squash, 1f));
        _lid.style.translate = new Translate(60f * k, -460f * k);
        _lid.style.rotate = new Rotate(Angle.Degrees(70f * k));
        _lid.style.opacity = 1f - k * k;
    }
}
