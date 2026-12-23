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
