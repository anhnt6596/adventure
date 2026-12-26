using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Some shapes of the map's scene, drawn once in the light of the moment and then only moved, turned, stretched and faded. It stands on
// the parent's 0,0 and is placed in the mockup's units.
public class MapPicture : VisualElement
{
    public const float Unit = 2f;   // of the panel, to one of the mockup

    protected readonly MapDrawing Drawing;
    readonly MapDrawing.Shape[] _shapes;
    readonly int[] _fills, _strokes, _behind;
    protected readonly Vector2 Zero;   // the mockup's 0,0, from this element's corner
    protected MapLight Light;
    readonly bool _tinted;

    public MapPicture(MapDrawing drawing, MapDrawing.Shape[] shapes, Rect? room = null)
    {
        Drawing = drawing;
        _shapes = shapes;
        pickingMode = PickingMode.Ignore;
        style.position = Position.Absolute;
        var box = room ?? Around(shapes);
        style.left = box.x * Unit;
        style.top = box.y * Unit;
        style.width = box.width * Unit;
        style.height = box.height * Unit;
        Zero = -box.position * Unit;
        style.transformOrigin = new TransformOrigin(Zero.x, Zero.y);
        _fills = Array.ConvertAll(shapes, s => drawing.IndexOf(s.fill));
        _strokes = Array.ConvertAll(shapes, s => drawing.IndexOf(s.stroke));
        _behind = Array.ConvertAll(shapes, s => drawing.IndexOf(s.over));
        _tinted = room != null || Array.Exists(shapes, s => s.alpha < 1f || s.fill.StartsWith("@")) ||
                  Array.Exists(_fills, i => i >= 0) || Array.Exists(_strokes, i => i >= 0);
        if (shapes.Length > 0) generateVisualContent += Draw;
    }

    static Rect Around(MapDrawing.Shape[] shapes)
    {
        if (shapes.Length == 0) return new Rect(0f, 0f, 1f, 1f);
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        foreach (var shape in shapes)
            for (int i = 0; i < shape.v.Length; i += 2)
            {
                var at = new Vector2(shape.v[i], shape.v[i + 1]);
                low = Vector2.Min(low, at - Vector2.one * shape.wide);
                high = Vector2.Max(high, at + Vector2.one * shape.wide);
            }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    public void Lit(MapLight light)
    {
        bool first = Light == null;
        Light = light;
        if (_tinted || first) MarkDirtyRepaint();
    }

    // ---- where it is ----

    public void Place(float x, float y) => style.translate = new Translate(x * Unit, y * Unit);
    public void Stretch(float x, float y) => style.scale = new Scale(new Vector3(x, y, 1f));
    public void Turn(float degrees) => style.rotate = new Rotate(Angle.Degrees(degrees));

    int _part = -1;
    float _own = 1f, _shown = -1f;

    // part: the scene's value it shows by, if it does.
    public void FadeBy(int part) => _part = part;

    // How strongly the motion lets it show; gone altogether, it is not drawn.
    public float Own
    {
        set
        {
            _own = value;
            Fade();
        }
    }

    public bool Shown => _shown > 0f;

    public void Fade()
    {
        float shown = (_part >= 0 && Light != null ? Light.Value(_part) : 1f) * _own;
        if (shown < .004f) shown = 0f;
        if (Mathf.Approximately(shown, _shown)) return;
        if (shown > 0f != _shown > 0f || _shown < 0f) style.display = shown > 0f ? DisplayStyle.Flex : DisplayStyle.None;
        _shown = shown;
        style.opacity = shown;
    }

    // ---- the shapes ----

    protected Vector2 At(float x, float y) => Zero + new Vector2(x, y) * Unit;

    Color Paint(string own, int named) => named >= 0 ? Light.Colors[named] : MapLight.Hex(own);

    void Draw(MeshGenerationContext context)
    {
        if (Light == null) return;
        for (int i = 0; i < _shapes.Length; i++)
        {
            var shape = _shapes[i];
            var behind = _behind[i] >= 0 ? Light.Colors[_behind[i]] : Color.black;
            if (shape.fill.StartsWith("@"))
            {
                var gradient = Array.Find(Drawing.gradients, g => g.id == shape.fill.Substring(1));
                if (gradient.r > 0f) Beams(context, shape, gradient);
                else Glow(context, shape, gradient, behind);
                continue;
            }
            bool filled = shape.fill.Length > 0;
            var color = MapLight.Veil(filled ? Paint(shape.fill, _fills[i]) : Paint(shape.stroke, _strokes[i]), shape.alpha, behind);
            if (shape.dots)
            {
                Dots(context, shape, color);
                continue;
            }
            var p = context.painter2D;
            p.BeginPath();
            int n = 0;
            Vector2 Next() => At(shape.v[n++], shape.v[n++]);
            foreach (char op in shape.ops)
                switch (op)
                {
                    case 'M': p.MoveTo(Next()); break;
                    case 'L': p.LineTo(Next()); break;
                    case 'C':
                        Vector2 a = Next(), b = Next();
                        p.BezierCurveTo(a, b, Next());
                        break;
                    default: p.ClosePath(); break;
                }
            if (filled)
            {
                p.fillColor = color;
                p.Fill();
                continue;
            }
            p.strokeColor = color;
            p.lineWidth = shape.wide * Unit;
            p.lineCap = shape.round ? LineCap.Round : LineCap.Butt;
            p.lineJoin = shape.round ? LineJoin.Round : LineJoin.Miter;
            p.Stroke();
        }
    }

    // ---- meshes, for what a painter has not or is slow at ----

    protected static Vertex Corner(Vector2 at, Color color) => new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = color };

    protected static Color Clear(Color color)
    {
        color.a = 0f;
        return color;
    }

    protected static readonly List<Vertex> Corners = new List<Vertex>();
    static readonly List<ushort> Sides = new List<ushort>();

    static void Triangle(int a, int b, int c)
    {
        Sides.Add((ushort)a);
        Sides.Add((ushort)b);
        Sides.Add((ushort)c);
    }

    // Between two rows of corners, laid one after the other.
    protected static void Band(int from, int to, int count)
    {
        for (int i = 0; i + 1 < count; i++)
        {
            Triangle(from + i, to + i, to + i + 1);
            Triangle(from + i, to + i + 1, from + i + 1);
        }
    }

    protected static void Upload(MeshGenerationContext context)
    {
        if (Corners.Count > 0)
        {
            var mesh = context.Allocate(Corners.Count, Sides.Count);
            foreach (var corner in Corners) mesh.SetNextVertex(corner);
            foreach (ushort side in Sides) mesh.SetNextIndex(side);
        }
        Corners.Clear();
        Sides.Clear();
    }

    static (Color color, float alpha) On(MapDrawing.Gradient gradient, float at, Func<string, Color> paint)
    {
        var stops = gradient.stops;
        int i = 1;
        while (i < stops.Length - 1 && stops[i].at < at) i++;
        float k = Mathf.InverseLerp(stops[i - 1].at, stops[i].at, at);
        return (Color.Lerp(paint(stops[i - 1].color), paint(stops[i].color), k), Mathf.Lerp(stops[i - 1].alpha, stops[i].alpha, k));
    }

    Color Named(string name)
    {
        int i = Drawing.IndexOf(name);
        return i >= 0 ? Light.Colors[i] : MapLight.Hex(name);
    }

    // A light round a middle, fading outward.
    void Glow(MeshGenerationContext context, MapDrawing.Shape shape, MapDrawing.Gradient gradient, Color behind)
    {
        const int Around = 64, Rings = 20;
        var box = MapPicture.Around(new[] { shape });
        var middle = box.center;
        float far = box.width * .5f - shape.wide;
        for (int ring = 0; ring <= Rings; ring++)
        {
            float k = ring / (float)Rings;
            var (color, alpha) = On(gradient, k, Named);
            color = MapLight.Veil(color, alpha, behind);
            for (int i = 0; i <= Around; i++)
            {
                float a = i * 2f * Mathf.PI / Around;
                Corners.Add(Corner(At(middle.x + far * k * Mathf.Cos(a), middle.y + far * k * Mathf.Sin(a)), color));
            }
            if (ring > 0) Band((ring - 1) * (Around + 1), ring * (Around + 1), Around + 1);
        }
        Upload(context);
    }

    // The sun's beams, each from its middle out; the sides run off over a line's width, so that they are smooth.
    void Beams(MeshGenerationContext context, MapDrawing.Shape shape, MapDrawing.Gradient gradient)
    {
        const int Rings = 10;
        for (int beam = 0; beam + 5 < shape.v.Length; beam += 6)
        {
            Vector2 one = new Vector2(shape.v[beam + 2], shape.v[beam + 3]), other = new Vector2(shape.v[beam + 4], shape.v[beam + 5]);
            float far = one.magnitude;
            Vector2 a = one.normalized, b = other.normalized, out1 = new Vector2(a.y, -a.x), out2 = new Vector2(-b.y, b.x);
            int first = Corners.Count;
            for (int ring = 0; ring <= Rings + 1; ring++)
            {
                float r = ring > Rings ? far : Mathf.Lerp(12f, gradient.r, ring / (float)Rings);
                var color = On(gradient, Mathf.Min(1f, r / gradient.r), Named).color;
                void Add(Vector2 at, Color c) => Corners.Add(Corner(At(at.x, at.y), c));
                const float Soft = .35f;
                Add(a * r + out1 * Soft, Clear(color));
                Add(a * r - out1 * Soft, color);
                Add(b * r - out2 * Soft, color);
                Add(b * r + out2 * Soft, Clear(color));
                if (ring > 0) Band(first + (ring - 1) * 4, first + ring * 4, 4);
            }
        }
        Upload(context);
    }

    // Snow and sparks: small discs with a soft rim.
    void Dots(MeshGenerationContext context, MapDrawing.Shape shape, Color color)
    {
        const int Around = 12;
        const float Soft = .35f;
        for (int i = 0; i + 1 < shape.v.Length; i += 2)
        {
            int first = Corners.Count;
            float x = shape.v[i], y = shape.v[i + 1], r = shape.wide * .5f;
            Corners.Add(Corner(At(x, y), color));
            for (int k = 0; k < Around; k++)
            {
                float a = k * 2f * Mathf.PI / Around, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Corners.Add(Corner(At(x + (r - Soft) * c, y + (r - Soft) * s), color));
                Corners.Add(Corner(At(x + (r + Soft) * c, y + (r + Soft) * s), Clear(color)));
                int at = first + 1 + 2 * k, next = first + 1 + 2 * ((k + 1) % Around);
                Triangle(first, at, next);
                Triangle(at, at + 1, next + 1);
                Triangle(at, next + 1, next);
            }
        }
        Upload(context);
    }
}
