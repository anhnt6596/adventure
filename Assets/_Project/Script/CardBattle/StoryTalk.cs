using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;

// What the two sides say in a level (LevelDef.talk): each of its talks once ever, at its round's drawing up or when the level is won; a duel's, before it and after, every time.
public static class StoryTalk
{
    // The talks of the rounds, each as its round is drawn up, for as long as the battle lasts.
    public static async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        foreach (var talk in match.Level.talk.Where(t => !t.won && !t.before).OrderBy(t => t.round))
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

    // Before the next round, a duel, is drawn up, and every time, for it belongs to the fight: the camera cuts from one to the other as they speak. An admiral who stays in his chair says nothing.
    public static async UniTask BeforeDuel(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        var talk = match.Level.talk.FirstOrDefault(t => t.before && t.round == match.Round + 1);
        if (talk == null) return;
        var lines = talk.lines.Where(l => l.who != TalkLine.Admiral || match.Champion != null).ToArray();
        await match.Hold(() => DialogueService.Play(level.Overlay, ct, lines.Select(l => (Who(match, l.who), l.text)).ToArray(), i =>
        {
            if (i > 0 && lines[i].who == lines[i - 1].who) return;
            if (lines[i].who == TalkLine.Admiral) match.FaceAdmiral(0f);
            else match.FaceThrone(0f);
        }), still: false);
    }

    // What is still to be said now that the level is won, or null.
    public static LevelTalk AfterWin(CardBattleMatch match) =>
        match.State == MatchState.Won ? match.Level.talk.FirstOrDefault(t => t.won && (match.HasDuel || !Said(match, t))) : null;

    public static UniTask Say(UnityEngine.UIElements.VisualElement root, CardBattleMatch match, LevelTalk talk, CancellationToken ct)
    {
        match.Collection.MarkTutorial(Mark(match, talk));
        return DialogueService.Play(root, ct, talk.lines.Select(l => (Who(match, l.who), l.text)).ToArray());
    }

    // A cat speaks from the right, a dog from the left.
    static Speaker Who(CardBattleMatch match, string id) =>
        id == TalkLine.Admiral ? Speaker.Admiral(match.Collection.Admiral)
        : id == TalkLine.Boss && string.IsNullOrEmpty(match.Level.boss) ? Speaker.Boss(match.World.FortStyle)
        : id == TalkLine.Boss ? Speaker.Cat(match.World.TroopById(match.Level.boss))
        : match.World.Troops.FirstOrDefault(t => t.id == id) is TroopDef cat ? Speaker.Cat(cat)
        : Speaker.Character(id);

    static bool Said(CardBattleMatch match, LevelTalk talk) => match.Collection.TutorialDone(Mark(match, talk));

    // By its level and moment, and its turn when there are several at that one.
    static string Mark(CardBattleMatch match, LevelTalk talk)
    {
        int before = match.Level.talk.TakeWhile(t => t != talk).Count(t => t.won == talk.won && t.round == talk.round);
        return $"talk.{match.Level.id}.{(talk.won ? "won" : talk.round.ToString())}" + (before > 0 ? "." + before : "");
    }
}
