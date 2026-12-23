using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The first time a ranged troop is at hand on the ship, in whichever level that is: the world stands still until the
// player has dragged it up onto a hut, where it guards the ship.
public static class HutLesson
{
    const string Id = "hut";
    const float CameraDistance = 20f;
    const float Trip = 1.4f;   // seconds the arrow takes from the card up to the hut

    public static async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        if (match.Collection.TutorialDone(Id)) return;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        await UniTask.Delay(1000, cancellationToken: ct);   // battle time: a level's own opening guide comes first

        int slot = -1, hut = -1;
        await UniTask.WaitUntil(() => match.State != MatchState.Playing || Ready(match, out slot, out hut), cancellationToken: ct);
        if (match.State != MatchState.Playing) return;
        var card = match.Hand.Get(slot);
        var face = level.CardFace(card.id);
        if (face == null) return;

        bool posted = false;
        void OnPlayed(int s) { if (s == slot) posted = true; }
        match.Hand.Played += OnPlayed;
        match.HutOnly = slot;
        Vector3 top = match.World.HutTop(hut);
        match.FollowWithCamera(() => top, CameraDistance);
        using var stage = new GuideStage(match, level.Overlay, 0.4f);
        stage.Text = L.Text("guide.hut", CardFace.NameOf(card));
        try
        {
            while (!posted && match.State == MatchState.Playing)
            {
                Vector2 goal = stage.OnScreen(top + Vector3.up * 0.9f);
                if (match.Dragging)
                {
                    stage.Clear();
                    stage.PointAt(goal + Vector2.down * GuideArrow.Bob);
                }
                else
                {
                    Vector2 from = stage.Light(face).center;
                    stage.PointAt(Vector2.Lerp(from, goal, Mathf.SmoothStep(0f, 1f, Mathf.Repeat(Time.unscaledTime / Trip, 1f) * 1.25f)));
                }
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            if (posted) match.Collection.MarkTutorial(Id);
        }
        finally
        {
            match.Hand.Played -= OnPlayed;
            match.HutOnly = -1;
            match.ReleaseCamera();
        }
    }

    // A ranged troop the player can send in now, with room for it on a hut, and nothing else going on.
    static bool Ready(CardBattleMatch match, out int slot, out int hut)
    {
        slot = hut = -1;
        if (Time.timeScale <= 0f || match.DialogueActive || match.Paused || match.Dragging || match.Selected >= 0) return false;
        foreach (int s in match.Hand.BarSlots)
        {
            var card = match.Hand.Get(s);
            if (!BattleWorld.CanDefend(card) || !match.Hand.Ready(s) || !match.Economy.CanAfford(match.CostOf(card))) continue;
            for (int i = 0; i < match.World.HutCount; i++)
                if (match.World.CanPostDefender(card, i)) { (slot, hut) = (s, i); return true; }
        }
        return false;
    }
}
