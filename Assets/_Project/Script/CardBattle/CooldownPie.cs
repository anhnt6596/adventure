using UnityEngine;
using UnityEngine.UIElements;

// A dark wedge over a card while it recharges: it starts as a full disc at the top and sweeps away clockwise,
// so what is left of it is what is left of the cooldown.
public class CooldownPie : VisualElement
{
    static readonly Color Shade = new Color(0f, 0f, 0f, 0.6f);
    float _fraction;

    public float Fraction
    {
        get => _fraction;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, _fraction)) return;
            _fraction = value;
            MarkDirtyRepaint();
        }
    }

    public CooldownPie()
    {
        pickingMode = PickingMode.Ignore;
        style.position = Position.Absolute;
        style.left = style.top = style.right = style.bottom = 0;
        generateVisualContent += Draw;
    }

    void Draw(MeshGenerationContext ctx)
    {
        if (_fraction <= 0f) return;
        Rect r = contentRect;
        Vector2 c = r.center;
        float radius = 0.5f * Mathf.Sqrt(r.width * r.width + r.height * r.height);   // reaches the corners
        var p = ctx.painter2D;
        p.fillColor = Shade;
        p.BeginPath();
        p.MoveTo(c);
        p.Arc(c, radius, Angle.Degrees(270f - 360f * _fraction), Angle.Degrees(270f), ArcDirection.Clockwise);
        p.ClosePath();
        p.Fill();
    }
}
