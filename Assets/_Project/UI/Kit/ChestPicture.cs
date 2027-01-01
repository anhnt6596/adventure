using UnityEngine;
using UnityEngine.UIElements;

// A chest whose lid comes off: it rocks while it waits to be opened, then the lid flies up and away.
public sealed class ChestPicture : VisualElement
{
    readonly float _windup, _turn;
    readonly Vector2 _flight;
    readonly bool _premium, _gear;
    public int Sparks => _premium ? 17 : 10;
    public Color SparkColor => _gear ? new Color32(119, 235, 189, 255)
        : _premium ? new Color32(228, 160, 255, 255) : new Color32(255, 203, 105, 255);
    readonly VisualElement _lid;

    public ChestPicture(ChestDef chest)
    {
        _premium = chest.id == "premium";
        _gear = chest.id == "gear";
        (_windup, _flight, _turn) = chest.id switch
        {
            "premium" => (.31f, new Vector2(0, -64), -14f),
            "gear" => (.195f, new Vector2(-32, -70), -60f),
            _ => (.21f, new Vector2(38, -82), 93f)
        };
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

    public void Wait(float clock)
    {
        style.rotate = new Rotate(Angle.Degrees(2f * Mathf.Sin(clock * 2.1f)));
        style.translate = new Translate(0, Length.Percent(-1.5f * (1f - Mathf.Cos(clock * 2.1f))));
    }

    // The popup reveals the drops when the lid has cleared the chest.
    public bool Open(float elapsed, out bool launched)
    {
        float prep = Mathf.Clamp01(elapsed / _windup);
        launched = elapsed >= _windup;
        float t = Mathf.Clamp01((elapsed - _windup) / (_gear ? .39f : .44f));
        float shake = launched ? 0f : Mathf.Sin(prep * Mathf.PI * 2f);
        style.rotate = new Rotate(Angle.Degrees(shake * (_premium ? 0f : _gear ? -2f : -6f)));
        float lift = _premium && !launched ? -3f * Mathf.Sin(prep * Mathf.PI) : 0f;
        style.translate = new Translate(0, Length.Percent(lift));
        float squash = Mathf.SmoothStep(0f, 1f, prep) * (1f - Mathf.Clamp01(t * 3f));
        style.scale = new Scale(new Vector3(1f + .1f * squash, 1f - .14f * squash, 1f));
        float k = t * (2f - t);
        _lid.style.translate = new Translate(Length.Percent(_flight.x * k), Length.Percent(_flight.y * k));
        _lid.style.rotate = new Rotate(Angle.Degrees(_turn * k));
        style.opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, t));
        return t >= 1f;
    }
}
