using UnityEngine;
using UnityEngine.UIElements;

// A solid arrowhead pointing right; turn it with style.rotate to point anywhere.
public class WaveArrow : VisualElement
{
    const float Size = 26f;
    Color _tint = Color.white;

    public Color Tint
    {
        get => _tint;
        set { if (value == _tint) return; _tint = value; MarkDirtyRepaint(); }
    }

    public WaveArrow()
    {
        pickingMode = PickingMode.Ignore;
        style.width = style.height = Size;
        generateVisualContent += Draw;
    }

    void Draw(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        p.fillColor = _tint;
        p.strokeColor = new Color(0f, 0f, 0f, 0.7f);
        p.lineWidth = 2f;
        p.BeginPath();
        p.MoveTo(new Vector2(Size, Size * 0.5f));
        p.LineTo(new Vector2(Size * 0.1f, Size * 0.08f));
        p.LineTo(new Vector2(Size * 0.32f, Size * 0.5f));
        p.LineTo(new Vector2(Size * 0.1f, Size * 0.92f));
        p.ClosePath();
        p.Fill();
        p.Stroke();
    }
}
