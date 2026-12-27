using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// A battle of several rounds: after each round but the last the next one is drawn up, the navigator explaining it the first time; the fallen are carried off
// meanwhile, for the look of it: nothing waits for them.
public static class RoundBreak
{
    const string Unhurt = "rounds.unhurt", Explained = "rounds.rule";
    const float Settle = 0.8f;   // seconds for the camera to come back

    public static async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        while (true)
        {
            await UniTask.WaitUntil(() => match.State is MatchState.Resting or MatchState.Won or MatchState.Lost, cancellationToken: ct);
            if (match.State != MatchState.Resting) return;
            CarryOff(level, ct).Forget();
            await UniTask.Delay(TimeSpan.FromSeconds(Settle), cancellationToken: ct);
            var lines = Lines(match);
            if (lines.Length > 0) await match.Hold(() => DialogueService.Play(level.Overlay, ct, lines), still: false);
            if (match.DuelNext) await Duel.Run(level, ct);
            else match.NextRound();
        }
    }

    // Nothing to see when nobody fell.
    static async UniTaskVoid CarryOff(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        if (match.Hurt.Count == 0 || match.World.Ship == null) return;
        var run = StretcherRun.Go(match.World.Ship, match.Hurt.Select(c => c.troop.playerFigure).ToList());
        HeadBubble complaint = null;
        try
        {
            while (run != null && !run.Done)
            {
                if (complaint == null && run.Complaint.HasValue)
                    complaint = new HeadBubble(level.Overlay, match.View, () => run != null ? run.Complaint : null, Core.UI.L.Text("round.dragged"), words: true);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        finally
        {
            complaint?.Dispose();
            if (run != null) UnityEngine.Object.Destroy(run.gameObject);
        }
    }

    static (Speaker, string)[] Lines(CardBattleMatch match)
    {
        var lines = new List<(Speaker, string)>();
        if (match.Hurt.Count == 0)
        {
            if (First(match, Unhurt)) lines.Add((Speaker.Navigator, "round.unhurt"));
        }
        else if (First(match, Explained))
        {
            if (match.Hurt.Count == 2) lines.Add((Speaker.Navigator, "round.faker"));
            lines.Add((Speaker.Navigator, "round.rule"));
        }
        return lines.ToArray();
    }

    static bool First(CardBattleMatch match, string id)
    {
        if (match.Collection.TutorialDone(id)) return false;
        match.Collection.MarkTutorial(id);
        return true;
    }
}
