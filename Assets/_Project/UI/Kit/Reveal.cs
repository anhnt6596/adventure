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
        rays.schedule.Execute(() => rays.style.rotate = new Rotate(Angle.Degrees(Time.unscaledTime * 7.2f))).Every(Kit.EachFrame);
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
        weather.schedule.Execute(Move).Every(Kit.EachFrame);
        return weather;
    }

    // Reuse the same sparks across consecutive rewards, behind the tiles.
    public sealed class SparkBurst : VisualElement
    {
        IVisualElementScheduledItem _motion;

        public SparkBurst()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = Length.Percent(50);
        }

        public void Stop()
        {
            _motion?.Pause();
            style.opacity = 0;
        }

        public void Play(int count, Color color, float radius)
        {
            Stop();
            while (childCount < count) Add(Part("weather__spark"));
            for (int i = 0; i < childCount; i++)
            {
                var bit = this[i];
                bit.style.display = i < count ? DisplayStyle.Flex : DisplayStyle.None;
                bit.style.width = bit.style.height = 16f + i % 4 * 6f;
                bit.style.unityBackgroundImageTintColor = i % 2 == 0 ? Color.white : color;
            }
            _motion = Kit.Play(this, .76f, t =>
            {
                style.opacity = 1f - t * t;
                float distance = radius * t * (2f - t);
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2.4f;
                    float r = distance * (.75f + .12f * (i % 4));
                    this[i].style.translate = new Translate(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r + 80f * t * t);
                }
            });
        }
    }

    // Nothing up to a little too big and back to size, as x runs from 0 to 1.
    public static Scale Pop(float x)
    {
        float u = Mathf.Clamp01(x) - 1f;
        float scale = 1f + u * u * (2.6f * u + 1.6f);
        return new Scale(new Vector3(scale, scale, 1f));
    }

    // The element lands in place after a delay, in seconds.
    public static void Land(VisualElement element, float delay, float seconds = .43f) =>
        Over(element, delay, seconds, x => element.style.scale = Pop(x));

    // Comes into sight; until it begins to, it cannot be pressed either.
    public static void Fade(VisualElement element, float delay, float seconds) => Over(element, delay, seconds, x =>
    {
        element.style.visibility = x > 0f ? Visibility.Visible : Visibility.Hidden;
        element.style.opacity = x;
    });

    // Comes into sight sinking the last bit of the way into its place.
    public static void Drop(VisualElement element, float delay, float seconds) => Over(element, delay, seconds, x =>
    {
        element.style.opacity = x;
        element.style.translate = new Translate(0f, -36f * (1f - x) * (1f - x));
    });

    // Slams in from far too big, a little too small for a moment, then its size.
    public static void Slam(VisualElement element, float delay, float seconds) => Over(element, delay, seconds, x =>
    {
        element.style.opacity = Mathf.Clamp01(x / .6f);
        float scale = x < .6f ? Mathf.Lerp(2.4f, .88f, x / .6f) : Mathf.Lerp(.88f, 1f, (x - .6f) / .4f);
        element.style.scale = new Scale(new Vector3(scale, scale, 1f));
    });

    // Paper bits burst from the middle after a delay, slow down, then sink swaying and flipping, each at its own speed. Once.
    public static VisualElement Confetti(float delay)
    {
        const int Count = 90;
        const float Launch = .6f, Hang = .5f, Longest = 4.8f;
        var all = Part("confetti");
        all.StretchToParentSize();
        var bits = new (VisualElement view, Vector2 burst, Vector2 fall, float seconds, float sway, float swayTime, float flipTime)[Count];
        for (int i = 0; i < Count; i++)
        {
            var bit = Part("confetti__bit");
            bit.usageHints = UsageHints.DynamicTransform;
            bit.style.width = Random.Range(14f, 21f);
            bit.style.height = Random.Range(28f, 42f);
            bit.style.backgroundColor = Paper[i % Paper.Length];
            bit.style.opacity = 0f;
            all.Add(bit);
            bits[i] = (bit, new Vector2(Random.Range(-820f, 820f), Random.Range(-860f, 260f)),
                new Vector2(Random.Range(-118f, 118f), Random.Range(840f, 1080f)), Random.Range(2.6f, Longest),
                Random.Range(16f, 52f), Random.Range(1f, 2.2f), Random.Range(.52f, 1.4f));
        }
        float start = Time.unscaledTime + delay;
        all.schedule.Execute(() =>
        {
            float t = Time.unscaledTime - start;
            if (t < 0f) return;
            float burst = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / Launch), 4f);
            foreach (var b in bits)
            {
                float down = Mathf.Clamp01((t - Hang) / b.seconds);
                Vector2 at = b.burst * burst + b.fall * Mathf.SmoothStep(0f, 1f, down);
                at.x += b.sway * Mathf.Sin(t * Mathf.PI * 2f / b.swayTime);
                b.view.style.translate = new Translate(at.x, at.y);
                b.view.style.scale = new Scale(new Vector3(1f, Mathf.Cos(t * Mathf.PI * 2f / b.flipTime), 1f));
                b.view.style.rotate = new Rotate(Angle.Degrees(b.burst.x + t * b.fall.x));
                b.view.style.opacity = Mathf.Clamp01(t / .05f) * Mathf.Clamp01((1f - down) / .15f);
            }
        }).Every(Kit.EachFrame).Until(() => Time.unscaledTime >= start + Hang + Longest);
        return all;
    }

    static readonly Color[] Paper =
    {
        new Color32(255, 201, 58, 255), new Color32(95, 211, 90, 255), new Color32(74, 156, 255, 255), new Color32(179, 107, 255, 255),
        new Color32(255, 106, 90, 255), new Color32(255, 154, 46, 255), new Color32(67, 214, 255, 255), new Color32(255, 241, 208, 255),
    };

    // step is told how far along it is, 0 to 1, from now until the seconds after the delay are up.
    static void Over(VisualElement element, float delay, float seconds, System.Action<float> step)
    {
        float start = Time.unscaledTime + delay;
        step(0f);
        element.schedule.Execute(() => step(Mathf.Clamp01((Time.unscaledTime - start) / seconds))).Every(Kit.EachFrame)
            .Until(() => Time.unscaledTime >= start + seconds);
    }

    static VisualElement Part(string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        return part;
    }
}
