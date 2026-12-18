using System.Threading;
using Cysharp.Threading.Tasks;

// The game's first match: the world waits for the player to send in the dogs, which meet the first cat. When it
// falls the next wave, two cats, comes at once, and once they are on their way the world waits again for the
// player to fire the Admiral's cannon on them. The dogs finish them and go on to the enemy base.
public class IntroScript : ILevelScript
{
    public const string Id = "intro";
    const string Troops = "melee";
    const string Shell = "admiral";
    const float CatsComeOn = 2.5f;   // seconds the two cats walk before the world stops for the cannon

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        await TapCardGuide.Run(match, Troops, level.CardFace, level.Overlay, ct);

        var world = match.World;
        await UniTask.WaitUntil(() => world.EnemiesDowned >= 1, cancellationToken: ct);
        world.Waves.CallNext();
        await UniTask.WaitUntil(() => world.EnemiesStanding >= 2, cancellationToken: ct);
        await UniTask.Delay(System.TimeSpan.FromSeconds(CatsComeOn), cancellationToken: ct);
        if (match.State != MatchState.Playing) return;
        await TapCardGuide.Run(match, Shell, level.CardFace, level.Overlay, ct, "fire it",
            "Tap the cats to drop it on them");
    }
}
