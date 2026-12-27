using System;
using UnityEngine;
using UnityEngine.UIElements;

// The arrow over the thing worth tapping, its tip where it is told: golden, with a glow that swells and sinks (Kit.uss,
// .guide-arrow). A lesson's is big. Given a target it is a smaller one that follows that by itself, hopping, and hides
// while the target is null; Aside is that too, but quiet: red, with no glow, and from the right.
public sealed class GuideArrow : VisualElement
{
    public const float Height = 175f;   // a lesson's
    const float Share = 6f / 7f;        // its width to its height, as the picture's
    readonly float _width, _height;
    readonly bool _aside;

    public GuideArrow(float height = Height) : this(height, false) { }

    GuideArrow(float height, bool aside)
    {
        _aside = aside;
        EnableInClassList("guide-arrow--aside", aside);
        (_width, _height) = (height * Share, height);
        (style.width, style.height) = (_width, _height);
        pickingMode = PickingMode.Ignore;
        styleSheets.Add(Kit.Style("Dialogue"));   // its own: the battle's screen carries none
        AddToClassList("guide-arrow");
        usageHints = UsageHints.DynamicTransform;
        if (aside) return;   // its picture is its own
        var glow = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicColor };
        glow.AddToClassList("guide-arrow__glow");
        Add(glow);
        var body = new VisualElement { pickingMode = PickingMode.Ignore };
        body.AddToClassList("guide-arrow__body");
        Add(body);
        schedule.Execute(() => glow.style.opacity = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 5f)).Every(Kit.EachFrame);
    }

    const float Hint = 112f;
    public GuideArrow(Func<VisualElement> target) : this(Hint) => Follow(target);

    // A suggestion, not a lesson.
    const float Quiet = 84f;
    public static GuideArrow Aside(Func<VisualElement> target)
    {
        var arrow = new GuideArrow(Quiet, true);
        arrow.Follow(target);
        return arrow;
    }

    void Follow(Func<VisualElement> target)
    {
        void Step()
        {
            var at = target();
            bool shown = at?.panel != null && parent != null && at.worldBound.width > 0f;
            style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            if (!shown) return;
            var box = parent.WorldToLocal(at.worldBound);
            if (_aside) style.translate = new Translate(box.xMax + 4f + Bob + (_height - _width) / 2f, box.center.y - _height / 2f);   // lying on its side about its middle
            else PointAt(new Vector2(box.center.x, box.yMin + 6f - Bob));
        }
        style.display = DisplayStyle.None;
        schedule.Execute(Step).Every(Kit.EachFrame);
    }

    // The hop over a thing it points at.
    public static float Bob => 12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));

    // Coming into sight, it drops onto the thing: the last move the eye catches.
    const float DropTime = 0.35f, DropFrom = 150f;
    float _shownAt = float.NegativeInfinity;
    public bool Shown
    {
        set
        {
            if (value && style.display == DisplayStyle.None) _shownAt = Time.unscaledTime;
            style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    // up: it stands below the thing. Moved by its translate: a left and top land on whole pixels, and the slow turn of the
    // hop would go in steps.
    public void PointAt(Vector2 tip, bool up = false)
    {
        EnableInClassList("guide-arrow--up", up);
        style.left = style.top = 0f;
        float k = Mathf.Clamp01((Time.unscaledTime - _shownAt) / DropTime), off = DropFrom * (1f - k) * (1f - k);
        style.opacity = Mathf.Clamp01(k * 2f);
        style.translate = new Translate(tip.x - _width / 2f, up ? tip.y + off : tip.y - _height - off);
    }
}
