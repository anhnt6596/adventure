using System;
using UnityEngine;
using UnityEngine.UIElements;

// The ship's wheel of the map: a chapter's levels on its rim and its boss at the hub (Docs/ui-mockups/stage-wheel.js, at twice its
// size). The wood and the thickness of all of it are drawn; each level's face is an element, upright whichever way the wheel stands.
public sealed class ShipWheel : VisualElement
{
    public enum Look { Won, Now, Shut }

    public const float Size = 960f;
    const float Out = 326f, Knob = 70f, Hub = 128f;   // how far out the levels are, how large they and the boss
    const float Large = 1.2f;                         // the level to play, against the others; its face the same in StageMap.uss
    const int Deep = 12;                              // the thickness, in layers from the far one to the near
    static readonly Vector2 Lean = new Vector2(8f, 12f);
    static readonly Color OpenSide = new Color32(188, 184, 192, 255), ShutSide = new Color32(125, 131, 164, 255);

    readonly int _rim;
    readonly VisualElement[] _places;
    readonly Color[] _sides;
    readonly float[] _sizes;
    Color _wood = new Color32(255, 197, 102, 255), _shade = new Color32(224, 149, 74, 255);   // by day
    Color _color;
    Func<int, string> _code;
    float _top;

    // The level tapped, by its place in the chapter.
    public event Action<int> Tapped;

    public ShipWheel(int levels)
    {
        _rim = levels - 1;
        _places = new VisualElement[levels];
        _sides = new Color[levels];
        _sizes = new float[levels];
        pickingMode = PickingMode.Ignore;
        AddToClassList("wheel");
        generateVisualContent += Draw;
        for (int i = 0; i < levels; i++)
        {
            int at = i;
            var place = _places[i] = new VisualElement();
            place.AddToClassList("wheel__place");
            place.EnableInClassList("wheel__place--hub", i == _rim);
            place.RegisterCallback<ClickEvent>(_ => Tapped?.Invoke(at));
            Add(place);
        }
    }

    public VisualElement Face(int level) => _places[level][_places[level].childCount - 1];

    // The level at the top of the rim; a fraction on the way from one to the next.
    public float Top
    {
        get => _top;
        set
        {
            _top = value;
            for (int i = 0; i < _rim; i++)
            {
                var at = At(i);
                _places[i].style.translate = new Translate(at.x, at.y);
            }
            MarkDirtyRepaint();
        }
    }

    // The wood in the light of the scene behind it; the levels keep their own colours, to be read at once.
    public void Tint(Color wood, Color shade)
    {
        _wood = wood;
        _shade = shade;
        MarkDirtyRepaint();
    }

    // code: a level's name, by its place.
    public void Show(Color color, Func<int, string> code, Look[] looks, int[] stars)
    {
        _color = color;
        _code = code;
        for (int i = 0; i < _places.Length; i++)
        {
            _places[i].Clear();
            _places[i].Add(Face(i, looks[i], stars[i]));
            _sides[i] = looks[i] == Look.Shut ? ShutSide : OpenSide;
            _sizes[i] = looks[i] == Look.Now ? Large : 1f;
        }
        MarkDirtyRepaint();
    }

    // A level just opened: its open look comes up over the shut one.
    public void Light(int level, float seconds)
    {
        var place = _places[level];
        var old = place[0];
        var face = Face(level, Look.Now, 0);
        place.Add(face);
        float start = Time.unscaledTime;
        IVisualElementScheduledItem motion = null;
        void Step()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / seconds), k = Mathf.SmoothStep(0f, 1f, t);
            face.style.opacity = k;
            _sides[level] = Color.Lerp(ShutSide, OpenSide, k);
            _sizes[level] = Mathf.Lerp(1f, Large, k);
            MarkDirtyRepaint();
            if (t < 1f) return;
            old.RemoveFromHierarchy();
            motion.Pause();
        }
        face.style.opacity = 0f;
        motion = schedule.Execute(Step).Every(Kit.EachFrame);
    }

    VisualElement Face(int level, Look look, int stars)
    {
        var face = Part(null, "wheel__face");
        face.AddToClassList(look switch { Look.Won => "wheel__face--won", Look.Now => "wheel__face--now", _ => "wheel__face--shut" });
        var inner = Part(face, "wheel__inner");
        bool boss = level == _rim;
        if (look == Look.Won && !boss) inner.style.backgroundColor = _color;
        // The one to play stands out by itself: larger, the won one's two colours the other way round, only its number on it.
        bool next = look == Look.Now && !boss;
        if (next)
            inner.style.borderLeftColor = inner.style.borderRightColor = inner.style.borderTopColor = inner.style.borderBottomColor = _color;
        if (boss) Part(inner, "wheel__boss").AddToClassList("icon--goal-cat");
        var code = new Label(_code(level)) { pickingMode = PickingMode.Ignore };
        code.AddToClassList("wheel__code");
        inner.Add(code);
        if (look == Look.Shut) Part(inner, "wheel__lock").AddToClassList("icon--lock");
        else if (!next)
        {
            var row = new StarRow(boss ? 32f : 30f);
            row.Show(stars);
            inner.Add(row);
        }
        return face;
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent?.Add(part);
        return part;
    }

    float Turned(int level) => (level - _top) * 360f / _rim;   // degrees from the top, clockwise

    // From the middle of the wheel.
    Vector2 At(int level)
    {
        if (level == _rim) return Vector2.zero;
        float a = (Turned(level) - 90f) * Mathf.Deg2Rad;
        return Out * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
    }

    // Wood and levels laid together, layer by layer, so that at each crook the two sides meet where the level meets the wood.
    void Draw(MeshGenerationContext context)
    {
        var p = context.painter2D;
        var middle = new Vector2(Size, Size) * .5f;
        for (int layer = 0; layer < Deep; layer++)
        {
            var at = middle + Lean * (1f - layer / (float)Deep);
            DrawWood(p, at, _shade);
            for (int i = 0; i < _rim; i++) Disc(p, at + At(i), Knob * _sizes[i], _sides[i]);
        }
        DrawWood(p, middle, _wood);
    }

    void DrawWood(Painter2D p, Vector2 at, Color color)
    {
        for (int i = 0; i < _rim; i++)
        {
            float turned = Turned(i), a = turned * Mathf.Deg2Rad;
            Vector2 Point(float x, float y) => at + new Vector2(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a));
            // The spoke from the hub to the rim, then the handle standing out beyond its level.
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(Point(-22f, -Hub));
            p.LineTo(Point(-22f, -Out));
            p.LineTo(Point(22f, -Out));
            p.LineTo(Point(22f, -Hub));
            p.ClosePath();
            p.Fill();
            const float Foot = -Out - Knob;
            p.BeginPath();
            p.MoveTo(Point(-16f, Foot + 16f));
            p.LineTo(Point(-26f, Foot - 30f));
            p.Arc(Point(0f, Foot - 30f), 26f, Angle.Degrees(180f + turned), Angle.Degrees(360f + turned));
            p.LineTo(Point(16f, Foot + 16f));
            p.ClosePath();
            p.Fill();
        }
        p.strokeColor = color;
        p.lineWidth = 68f;
        p.BeginPath();
        p.Arc(at, Out, Angle.Degrees(0f), Angle.Degrees(360f));
        p.ClosePath();
        p.Stroke();
        Disc(p, at, Hub + 14f, color);
    }

    static void Disc(Painter2D p, Vector2 at, float radius, Color color)
    {
        p.fillColor = color;
        p.BeginPath();
        p.Arc(at, radius, Angle.Degrees(0f), Angle.Degrees(360f));
        p.ClosePath();
        p.Fill();
    }
}
