using UnityEngine;
using UnityEngine.UIElements;

// A prize's picture hopping up from where it was won and flying to where it is kept.
public static class PrizeFlight
{
    const int CoinsFlown = 5;   // coins go as a handful, anything else as one

    // A prize won, from its picture to its store; one with none on the page stays put. nth: its place among those won together, each a little after the last.
    public static void Go(VisualElement host, CardBattleConfig config, Prize prize, string card, Vector2 from, VisualElement to, int nth = 0)
    {
        if (to == null) return;
        for (int i = 0; i < (prize.kind == PrizeKind.DogCoin ? CoinsFlown : 1); i++)
            Go(host, PrizeIcon.Of(prize, config, card), from, to, .07f * nth + .06f * i);
    }

    // host: what it flies over. from: in the panel's space. delay: seconds before it sets off.
    public static void Go(VisualElement host, VisualElement icon, Vector2 from, VisualElement to, float delay = 0f)
    {
        icon.pickingMode = PickingMode.Ignore;
        icon.AddToClassList("prize-flight");
        host.Add(icon);
        Vector2 start = host.WorldToLocal(from);
        float began = Time.unscaledTime + delay;
        void Move()
        {
            float t = Mathf.Max(0f, (Time.unscaledTime - began) / .52f);
            if (t >= 1f) { icon.RemoveFromHierarchy(); return; }
            float go = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.23f, 1f, t));
            var at = Vector2.Lerp(start, host.WorldToLocal(to.worldBound.center), go);
            icon.style.left = at.x;
            icon.style.top = at.y - 36f * Mathf.Sin(Mathf.Clamp01(t / .46f) * Mathf.PI);
            icon.style.scale = new Scale(Vector3.one * Mathf.Lerp(t < .23f ? 1f + 1.5f * t : 1.35f, .6f, go));
        }
        Move();
        icon.schedule.Execute(Move).Every(Kit.EachFrame);
    }
}
