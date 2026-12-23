using System;
using UnityEngine;
using UnityEngine.UIElements;

// The pieces of a big moment (a battle's result, a new card): the title on a ribbon, light turning behind it, sparks,
// and things landing in place.
public static class Reveal
{
    // The ribbon is a picture (Kit.uss, .ribbon__title), of another colour on some screens; its middle grows with the title.
    public static VisualElement Ribbon(string title)
    {
        var ribbon = Part("ribbon");
        var label = new Label(title) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("ribbon__title");
        ribbon.Add(label);
        return ribbon;
    }

    // Broad rays from the middle, fading outward, turning slowly.
    public static VisualElement Rays()
    {
        var rays = Part("rays");
        rays.usageHints = UsageHints.DynamicTransform;
        rays.schedule.Execute(() => rays.style.rotate = new Rotate(Angle.Degrees(Time.unscaledTime * 7.2f))).Every(16);
        return rays;
    }

    // Sparks and paper bits floating up, or rain coming down.
    public static VisualElement Weather(bool rain)
    {
        const int Count = 48;
        var weather = Part("weather");
        weather.StretchToParentSize();
        var bits = new VisualElement[Count];
        for (int i = 0; i < Count; i++)
        {
            bool paper = !rain && i % 5 == 4;
            var bit = bits[i] = Part(rain ? "weather__drop" : paper ? "weather__paper" : "weather__spark");
            bit.usageHints = UsageHints.DynamicTransform;
            bit.style.left = Length.Percent(100f * (i * 71 % 99) / 99f);
            bit.style.top = Length.Percent(100f * (i * 37 % 97) / 97f);
            if (!rain && !paper)
            {
                bit.style.width = bit.style.height = 8f + i % 4 * 6f;
                if (i % 3 == 2) bit.style.unityBackgroundImageTintColor = Color.white;
            }
            weather.Add(bit);
        }
        void Move()
        {
            for (int i = 0; i < Count; i++)
            {
                float t = Mathf.Repeat(Time.unscaledTime / (rain ? 1.15f : 3f) + i * .37f, 1f);
                bits[i].style.translate = rain ? new Translate(96f - 192f * t, -252f + 504f * t) : new Translate(0f, 72f - 164f * t);
                if (!rain) bits[i].style.opacity = Mathf.Sin(t * Mathf.PI);
            }
        }
        Move();
        weather.schedule.Execute(Move).Every(16);
        return weather;
    }

    // Nothing up to a little too big and back to size, as x runs from 0 to 1.
    public static Scale Pop(float x)
    {
        float u = Mathf.Clamp01(x) - 1f;
        float scale = 1f + u * u * (2.6f * u + 1.6f);
        return new Scale(new Vector3(scale, scale, 1f));
    }

    // The element lands in place after a delay, in seconds.
    public static void Land(VisualElement element, float delay, float seconds = .43f)
    {
        float start = Time.unscaledTime + delay;
        element.style.scale = Pop(0f);
        element.schedule.Execute(() => element.style.scale = Pop((Time.unscaledTime - start) / seconds)).Every(16)
            .Until(() => Time.unscaledTime >= start + seconds);
    }

    static VisualElement Part(string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        return part;
    }
}
