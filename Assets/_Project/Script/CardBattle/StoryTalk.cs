using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;

// What the two sides say in a level (LevelDef.talk): each of its talks once ever, at its round's drawing up or when the level is won.
public static class StoryTalk
{
    // The talks of the rounds, each as its round is drawn up, for as long as the battle lasts.
    public static async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        foreach (var talk in match.Level.talk.Where(t => !t.won).OrderBy(t => t.round))
        {
            if (Said(match, talk)) continue;
            await UniTask.WaitUntil(() => match.State is MatchState.Won or MatchState.Lost
                || match.State == MatchState.Forming && match.Round == talk.round && !match.DialogueActive, cancellationToken: ct);
            if (match.State != MatchState.Forming) return;
            if (talk.throne) match.FaceThrone();
            await match.Hold(() => Say(level.Overlay, match, talk, ct));
            if (talk.throne) match.ShowField();
        }
    }

    // What is still to be said now that the level is won, or null.
    public static LevelTalk AfterWin(CardBattleMatch match) =>
        match.State == MatchState.Won ? match.Level.talk.FirstOrDefault(t => t.won && !Said(match, t)) : null;

    public static UniTask Say(UnityEngine.UIElements.VisualElement root, CardBattleMatch match, LevelTalk talk, CancellationToken ct)
    {
        match.Collection.MarkTutorial(Mark(match, talk));
        return DialogueService.Play(root, ct, talk.lines.Select(l => (Who(match, l.who), l.text)).ToArray());
    }

    // A cat speaks from the right, a dog from the left.
    static Speaker Who(CardBattleMatch match, string id) =>
        id == TalkLine.Boss ? Speaker.Boss(match.World.FortStyle)
        : match.World.Troops.FirstOrDefault(t => t.id == id) is TroopDef cat ? Speaker.Cat(cat)
        : Speaker.Card(id);

    static bool Said(CardBattleMatch match, LevelTalk talk) => match.Collection.TutorialDone(Mark(match, talk));

    static string Mark(CardBattleMatch match, LevelTalk talk) => $"talk.{match.Level.id}.{(talk.won ? "won" : talk.round.ToString())}";
}
