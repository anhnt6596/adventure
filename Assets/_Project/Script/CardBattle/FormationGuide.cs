using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: walks the player through drawing up for a formation battle. The card is lit until it is picked,
// a place is pointed at, and once its troop stands there (or nothing more fits) the button that starts the fight is lit,
// whatever other cards the player has. Dragging does as well as tapping at every step, even before the lesson begins.
// Finishes when the fight is on.
public static class FormationGuide
{
    // The troops shown being dragged onto the deck, each the first time it can be, and what that is remembered by.
    static readonly (string card, string mark)[] Dragged = { ("ranged", "formation.add"), ("snack", "formation.add.snack") };
    const float Trip = 1.4f;   // seconds the arrow takes from the card to its place

    // The first battle a new troop is still among the cards in, whichever that is: shown being dragged onto the deck. It is
    // over as soon as it stands there, however it got there.
    public static async UniTask AddNew(LevelContext level, CancellationToken ct)
    {
        foreach (var (card, mark) in Dragged)
            if (!level.Match.Collection.TutorialDone(mark)) await Drag(level, card, mark, ct);
    }

    static async UniTask Drag(LevelContext level, string id, string mark, CancellationToken ct)
    {
        var match = level.Match;
        if (match.Hand.SlotOf(id) < 0) return;
        await UniTask.WaitUntil(() => match.State == MatchState.Forming && !match.DialogueActive, cancellationToken: ct);
        var card = match.Hand.Get(match.Hand.SlotOf(id));
        var face = level.CardFace(id);
        if (card == null || face == null) return;
        if (!match.Standing(card))
        {
            if (!match.HasRoom(card)) return;
            using var stage = new GuideStage(match, level.Overlay, still: false);
            stage.Text = L.Text("guide.form.drag", CardFace.NameOf(card));
            while (match.State == MatchState.Forming && match.OpenPlace is Vector3 at && !match.Standing(card))
            {
                Vector2 goal = stage.OnScreen(at) + Vector2.down * GuideArrow.Bob;
                if (match.Selected >= 0 || match.Moving)
                {
                    stage.Clear();
                    stage.PointAt(goal);
                }
                else
                {
                    Vector2 from = stage.Light(face).center;
                    stage.PointAt(Vector2.Lerp(from, goal, Mathf.SmoothStep(0f, 1f, Mathf.Repeat(Time.unscaledTime / Trip, 1f) * 1.25f)));
                }
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        if (match.Standing(card)) match.Collection.MarkTutorial(mark);
    }

    public static async UniTask Run(LevelContext level, string cardId, CancellationToken ct)
    {
        var match = level.Match;
        var face = level.CardFace(cardId);
        if (face == null || level.FightButton == null) return;
        var taught = match.Hand.Get(match.Hand.SlotOf(cardId));
        string card = L.Text("guide.form.card", CardFace.NameOf(taught));

        using var stage = new GuideStage(match, level.Overlay, still: false);
        while (match.State == MatchState.Forming)
        {
            if (match.Selected >= 0 || match.Moving)
            {
                stage.Clear();   // the field takes the touches now
                stage.Text = L.Text("guide.form.place");
                if (match.OpenPlace is Vector3 at) stage.PointAt(stage.OnScreen(at) + Vector2.down * GuideArrow.Bob);
            }
            else
            {
                bool ready = !match.HasRoom(taught);
                stage.Text = ready ? L.Text("guide.form.fight") : card;
                Rect lit = stage.Light(ready ? level.FightButton : face);
                stage.PointAt(new Vector2(lit.center.x, lit.y - 8f - GuideArrow.Bob));
            }
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }
}
