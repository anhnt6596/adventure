using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: make the player play one card. The world stands still, everything dims but that card on
// the hand bar, and a hint says to tap it; tapping it plays it as usual and lets the world run on. A card that is
// placed on the map, once picked up, lifts the dimming and asks for a spot instead; put down again, it is back to
// the card. Finishes once it has been played.
public static class TapCardGuide
{
    const string PlaceHint = "Tap a free spot on the grid to build it";

    public static async UniTask Run(CardBattleMatch match, string cardId, System.Func<string, VisualElement> faceOf,
                                    VisualElement root, CancellationToken ct, string verb = "send it in")
    {
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        int slot = -1;
        for (int i = 0; i < match.Hand.Size; i++)
            if (match.Hand.Get(i)?.id == cardId) slot = i;
        var face = faceOf(cardId);
        if (slot < 0 || face == null) return;

        match.Hand.MakeReady(slot);
        float timeScale = Time.timeScale;
        Time.timeScale = 0f;

        var dim = new DimmerCutout { pickingMode = PickingMode.Position };
        dim.style.position = Position.Absolute;
        dim.style.left = dim.style.right = dim.style.top = dim.style.bottom = 0;
        dim.SetAlpha(0.6f);
        string tapHint = $"Tap the {match.Hand.Get(slot).displayName} card to {verb}";
        var hint = new Label(tapHint) { pickingMode = PickingMode.Ignore };
        hint.style.position = Position.Absolute;
        hint.style.fontSize = 24;
        hint.style.unityFontStyleAndWeight = FontStyle.Bold;
        hint.style.color = Color.white;
        hint.style.unityTextOutlineWidth = 1.5f;
        hint.style.unityTextOutlineColor = Color.black;
        hint.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        var arrow = new Label("▼") { pickingMode = PickingMode.Ignore };
        arrow.style.position = Position.Absolute;
        arrow.style.fontSize = 40;
        arrow.style.color = new Color(1f, 0.85f, 0.2f);
        arrow.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        root.Add(dim);
        root.Add(hint);
        root.Add(arrow);

        bool played = false;
        void OnPlayed(int s) { if (s == slot) played = true; }
        match.Hand.Played += OnPlayed;
        try
        {
            // The card can move as the HUD lays out: keep the cut-out on it until it is tapped.
            while (!played)
            {
                if (match.Selected == slot)
                {
                    // Picked up: the map must take taps now, so no dimming; the hint moves up to ask for a spot.
                    dim.style.display = arrow.style.display = DisplayStyle.None;
                    hint.text = PlaceHint;
                    hint.style.left = Length.Percent(50);
                    hint.style.top = Length.Percent(18);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    continue;
                }
                dim.style.display = arrow.style.display = DisplayStyle.Flex;
                hint.text = tapHint;
                Rect r = face.worldBound;
                Rect local = new Rect(root.WorldToLocal(r.position), r.size);
                dim.SetCutout(new Rect(local.x - 6f, local.y - 6f, local.width + 12f, local.height + 12f), 12f);
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 10f;
                arrow.style.left = local.center.x;
                arrow.style.top = local.y - 8f - bob;
                hint.style.left = local.center.x;
                hint.style.top = local.y - 64f;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        finally
        {
            match.Hand.Played -= OnPlayed;
            dim.RemoveFromHierarchy();
            hint.RemoveFromHierarchy();
            arrow.RemoveFromHierarchy();
            Time.timeScale = timeScale;
        }
    }
}
