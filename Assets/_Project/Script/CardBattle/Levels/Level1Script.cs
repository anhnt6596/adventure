using System.Threading;
using Cysharp.Threading.Tasks;

// Level 1, until it has been won once: the world waits for the player to send in the bone thrower, which goes up
// and breaks the gold chest on the bridge. From there the player is on their own.
public class Level1Script : ILevelScript
{
    const string Card = "ranged";

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        if (level.Cleared) return;
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        await TapCardGuide.Run(match, Card, level.CardFace, level.Overlay, ct);
    }
}
