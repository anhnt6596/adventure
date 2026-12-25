using System;
using UnityEngine;
using UnityEngine.UIElements;

// The arrow over the thing worth tapping, its tip where it is told (Kit.uss, .guide-arrow). Given a target it follows
// that by itself, hopping, and hides while the target is null.
public sealed class GuideArrow : VisualElement
{
    const float Width = 72f, Height = 84f;   // as Kit.uss draws it

    public GuideArrow()
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("guide-arrow");
        usageHints = UsageHints.DynamicTransform;
    }

    public GuideArrow(Func<VisualElement> target) : this()
    {
        void Follow()
        {
            var at = target();
            bool shown = at?.panel != null && parent != null && at.worldBound.width > 0f;
            style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            if (!shown) return;
            var box = parent.WorldToLocal(at.worldBound);
            PointAt(new Vector2(box.center.x, box.yMin + 6f - Bob));
        }
        style.display = DisplayStyle.None;
        schedule.Execute(Follow).Every(Kit.EachFrame);
    }

    // The hop over a thing it points at.
    public static float Bob => 12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));

    // up: it stands below the thing. Moved by its translate: a left and top land on whole pixels, and the slow turn of the
    // hop would go in steps.
    public void PointAt(Vector2 tip, bool up = false)
    {
        EnableInClassList("guide-arrow--up", up);
        style.left = style.top = 0f;
        style.translate = new Translate(tip.x - Width / 2f, up ? tip.y : tip.y - Height);
    }
}
