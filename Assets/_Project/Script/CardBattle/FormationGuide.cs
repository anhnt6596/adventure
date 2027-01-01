using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: walks the player through drawing up for a formation battle. The card is lit until it is picked,
// the deck's squares then show where it may go, the arrow over the best of them, and once its troop stands there (or nothing more fits) the button that starts the fight is lit,
// whatever other cards the player has. Dragging does as well as tapping at every step, even before the lesson begins.
// Finishes when the fight is on.
public static class FormationGuide
{
    // The troops shown being dragged onto the deck, each the first time it can be, and what that is remembered by.
    static readonly (string card, string mark)[] Dragged = { ("ranged", "formation.add"), ("snack", "formation.add.snack") };

    // The first battle a new troop is still among the cards in, whichever that is: the arrow points at its card, and goes once
    // it is picked up. It is over as soon as it stands there, however it got there.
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
            while (match.State == MatchState.Forming && match.OpenPlace != null && !match.Standing(card))
            {
                if (match.Selected >= 0 || match.Moving) stage.Clear(Spot(match, stage, card));
                else
                {
                    Rect lit = stage.Light(face);
                    stage.PointAt(new Vector2(lit.center.x, lit.y - 8f - GuideArrow.Bob));
                }
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        if (match.Standing(card)) match.Collection.MarkTutorial(mark);
    }

    // Over the square to put the card on, while it is the one picked up or dragged.
    static Vector2? Spot(CardBattleMatch match, GuideStage stage, CardDef card) =>
        match.Hand.Get(match.Selected) == card && match.BestPlace(card) is Vector3 at ? stage.Over(at) : null;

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
                stage.Clear(Spot(match, stage, taught));   // the field takes the touches now
                stage.Text = L.Text("guide.form.place");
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
