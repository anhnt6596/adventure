using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Words that jump up in the middle of the screen and go by themselves: what could not be done and why ("3 stars needed to
// skip"). What was just given flies to where it is kept instead (PrizeFlight). The one way every screen says such a thing: Toast.Show(this, ...). One at a time: a new one takes the
// place of the last. What belongs to one thing on the screen, and stands by it until the next tap, is no toast (RewardSlot.Explained).
public static class Toast
{
    const float Seconds = 1.6f, Rise = .12f, Leave = .8f;   // Rise, Leave: shares of it
    const float From = 28f;

    static VisualElement _shown;

    public static void Show(VisualElement on, string text)
    {
        var root = on?.panel?.visualTree;
        if (root == null) return;
        _shown?.RemoveFromHierarchy();
        var layer = _shown = new VisualElement { pickingMode = PickingMode.Ignore };
        layer.styleSheets.Add(Kit.Style("Toast"));
        layer.AddToClassList("kit");
        layer.AddToClassList("toast");
        var plate = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
        plate.AddToClassList("toast__plate");
        plate.Add(new Label(text) { pickingMode = PickingMode.Ignore });
        layer.Add(plate);
        root.Add(layer);

        float start = Time.unscaledTime;
        void Step()
        {
            float t = (Time.unscaledTime - start) / Seconds;
            if (t >= 1f) { layer.RemoveFromHierarchy(); return; }
            float up = Mathf.Clamp01(t / Rise);
            plate.style.opacity = t < Rise ? up : Mathf.Clamp01((1f - t) / (1f - Leave));
            plate.style.translate = new Translate(0f, From * (1f - up) * (1f - up));
        }
        Step();
        layer.schedule.Execute(Step).Every(Kit.EachFrame);
    }
}
