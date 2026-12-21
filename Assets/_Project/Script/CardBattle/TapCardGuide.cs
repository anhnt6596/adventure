using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: make the player play one card. The world stands still, everything dims but that card on
// the hand bar, and the guide dog says to tap it; tapping it plays it as usual and lets the world run on. A card that is
// placed on the map, once picked up, lifts the dimming and asks for a spot instead; put down again, it is back to
// the card. Finishes once it has been played.
public static class TapCardGuide
{
    public static async UniTask Run(CardBattleMatch match, string cardId, System.Func<string, VisualElement> faceOf,
                                    VisualElement root, CancellationToken ct, string tapKey = "guide.deploy",
                                    string placeKey = "guide.place")
    {
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        int slot = -1;
        for (int i = 0; i < match.Hand.Size; i++)
            if (match.Hand.Get(i)?.id == cardId) slot = i;
        var face = faceOf(cardId);
        if (slot < 0 || face == null) return;

        match.Hand.MakeReady(slot);
        string tapHint = L.Text(tapKey, CardFace.NameOf(match.Hand.Get(slot)));
        string placeHint = L.Text(placeKey);

        var dim = new DimmerCutout { pickingMode = PickingMode.Position };
        dim.style.position = Position.Absolute;
        dim.style.left = dim.style.right = dim.style.top = dim.style.bottom = 0;
        dim.SetAlpha(0.6f);
        // The guide dog says it from the top of the screen, clear of the hand bar and of the field's build ground.
        var hint = new GuideSpeaker { Text = tapHint };
        hint.Place(top: true);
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
        float timeScale = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            // The card can move as the HUD lays out: keep the cut-out on it until it is tapped.
            while (!played && match.State == MatchState.Playing)
            {
                if (match.Selected == slot)
                {
                    // Picked up: the map must take taps now, so no dimming; the dog asks for a spot.
                    dim.style.display = arrow.style.display = DisplayStyle.None;
                    hint.Text = placeHint;
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    continue;
                }
                dim.style.display = arrow.style.display = DisplayStyle.Flex;
                hint.Text = tapHint;
                Rect r = face.worldBound;
                Rect local = root.WorldToLocal(r);
                dim.SetCutout(new Rect(local.x - 6f, local.y - 6f, local.width + 12f, local.height + 12f), 12f);
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 10f;
                arrow.style.left = local.center.x;
                arrow.style.top = local.y - 8f - bob;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        finally
        {
            match.Hand.Played -= OnPlayed;
            dim.RemoveFromHierarchy();
            hint.RemoveFromHierarchy();
            arrow.RemoveFromHierarchy();
            Time.timeScale = match.State == MatchState.Playing ? timeScale : 1f;
        }
    }
}
