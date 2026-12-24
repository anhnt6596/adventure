using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: make the player play one card. The world stands still, everything dims but that card on
// the hand bar, and the guide dog says to tap it; tapping it plays it as usual and lets the world run on. A card that is
// placed on the map, once picked up, lifts the dimming and asks for a spot instead; put down again, it is back to
// the card. spot: where on the map the arrow then points, if anywhere. still: as in GuideStage. Finishes once it has
// been played.
public static class TapCardGuide
{
    public static async UniTask Run(CardBattleMatch match, string cardId, System.Func<string, VisualElement> faceOf,
                                    VisualElement root, CancellationToken ct, string tapKey = "guide.deploy",
                                    string placeKey = "guide.place", Vector3? spot = null, bool still = true)
    {
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        int slot = match.Hand.SlotOf(cardId);
        var face = faceOf(cardId);
        if (slot < 0 || face == null) return;

        match.Hand.MakeReady(slot);
        string tapHint = L.Text(tapKey, CardFace.NameOf(match.Hand.Get(slot)));
        string placeHint = L.Text(placeKey);

        bool played = false;
        void OnPlayed(int s) { if (s == slot) played = true; }
        match.Hand.Played += OnPlayed;
        using var stage = new GuideStage(match, root, still: still);
        try
        {
            // The card can move as the HUD lays out: keep the light on it until it is tapped.
            while (!played && match.State == MatchState.Playing)
            {
                if (match.Selected == slot)
                {
                    // Picked up: the map must take taps now, so no dimming, and the line asks for a spot.
                    stage.Clear();
                    if (spot is Vector3 at) stage.PointAt(stage.OnScreen(at) + Vector2.down * GuideArrow.Bob);
                    stage.Text = placeHint;
                }
                else
                {
                    stage.Text = tapHint;
                    Rect lit = stage.Light(face);
                    stage.PointAt(new Vector2(lit.center.x, lit.y - 8f - GuideArrow.Bob));
                }
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        finally
        {
            match.Hand.Played -= OnPlayed;
        }
    }
}
