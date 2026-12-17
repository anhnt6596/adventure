using UnityEngine;
using UnityEngine.UIElements;

// A row of stars drawn as shapes, so no font has to carry the glyph: so many lit out of so many, the rest dim.
public sealed class StarRow : VisualElement
{
    static readonly Color Lit = new Color(1f, 0.82f, 0.2f);
    static readonly Color Dim = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color Edge = new Color(0.35f, 0.22f, 0.05f);

    int _lit, _of;
    readonly float _size;

    public StarRow(float size, int of = 3)
    {
        _size = size;
        _of = of;
        pickingMode = PickingMode.Ignore;
        style.height = size;
        style.width = size * of;
        generateVisualContent += Draw;
    }

    public void Show(int lit, int of = -1)
    {
        _lit = lit;
        if (of > 0) { _of = of; style.width = _size * of; }
        MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        float r = _size * 0.46f, inner = r * 0.45f;
        for (int s = 0; s < _of; s++)
        {
            var centre = new Vector2(_size * (s + 0.5f), _size * 0.52f);
            p.BeginPath();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * (-0.5f + i * 0.2f);
                float len = i % 2 == 0 ? r : inner;
                var at = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len;
                if (i == 0) p.MoveTo(at); else p.LineTo(at);
            }
            p.ClosePath();
            p.fillColor = s < _lit ? Lit : Dim;
            p.Fill();
            if (s < _lit)
            {
                p.strokeColor = Edge;
                p.lineWidth = Mathf.Max(1f, _size * 0.06f);
                p.Stroke();
            }
        }
    }
}
