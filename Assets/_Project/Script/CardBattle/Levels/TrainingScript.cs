using System.Threading;
using Cysharp.Threading.Tasks;

// The practice match after the towers lesson: the world waits while the player builds the arrow tower on the build
// grid, then the waves come at it.
public class TrainingScript : ILevelScript
{
    const string Card = "arrow";

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        await TapCardGuide.Run(match, Card, level.CardFace, level.Overlay, ct, "guide.tower.build");
    }
}
