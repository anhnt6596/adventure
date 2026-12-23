using System;
using UnityEngine;
using UnityEngine.UIElements;

// The arrow over the thing worth tapping, its tip where it is told (Kit.uss, .guide-arrow). Given a target it follows
// that by itself, hopping, and hides while the target is null.
public sealed class GuideArrow : VisualElement
{
    public GuideArrow()
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("guide-arrow");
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
        schedule.Execute(Follow).Every(16);
    }

    // The hop over a thing it points at.
    public static float Bob => 12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));

    // up: it stands below the thing.
    public void PointAt(Vector2 tip, bool up = false)
    {
        EnableInClassList("guide-arrow--up", up);
        style.left = tip.x;
        style.top = tip.y;
    }
}
