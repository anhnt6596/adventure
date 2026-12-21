using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The game's first match: the world waits for the player to send in the dogs, the camera goes with the two of them
// until they come to blows with the first cat, and gives the field back where it is. When it
// falls the next wave, two cats, comes at once, and once they are on their way the world waits again for the
// player to fire the Admiral's cannon on them. The dogs finish them and go on to the enemy base.
public class IntroScript : ILevelScript
{
    public const string Id = "intro";
    const string Troops = "melee";
    const float CatsComeOn = 2.5f;   // seconds the two cats walk before the world stops for the cannon
    const float FollowDistance = 15f;

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        float previousScale = Time.timeScale;
        match.DialogueActive = true;
        Time.timeScale = 0f;
        try
        {
            await DialogueService.Play(level.Overlay, ct,
                (TroopFigure.AnnouncerDog, "speaker.radio", false, "intro.radio.deploy"));
            await level.RevealHud(ct);
        }
        finally
        {
            match.DialogueActive = false;
            Time.timeScale = previousScale;
        }

        IReadOnlyList<Troop> sent = null;
        void OnDeployed(CardDef card, IReadOnlyList<Troop> troops) { if (card.id == Troops && sent == null) sent = troops; }
        match.TroopsDeployed += OnDeployed;
        try
        {
            await TapCardGuide.Run(match, Troops, level.CardFace, level.Overlay, ct);
        }
        finally
        {
            match.TroopsDeployed -= OnDeployed;
        }
        if (sent != null && sent.Count > 0)
        {
            match.FollowWithCamera(() => Middle(sent), FollowDistance);
            try
            {
                await UniTask.WaitUntil(() => Middle(sent) == null || Any(sent, t => t.Fighting), cancellationToken: ct);
            }
            finally
            {
                match.ReleaseCamera();
            }
        }

        var world = match.World;
        await UniTask.WaitUntil(() => world.EnemiesDowned >= 1, cancellationToken: ct);
        world.Waves.CallNext();
        await UniTask.WaitUntil(() => world.EnemiesStanding >= 2, cancellationToken: ct);
        await UniTask.Delay(System.TimeSpan.FromSeconds(CatsComeOn), cancellationToken: ct);
        if (match.State != MatchState.Playing) return;
        await TapCardGuide.Run(match, match.Collection.Admiral, level.CardFace, level.Overlay, ct, "guide.admiral.fire",
            "guide.admiral.aim");
    }

    // Where the ones still standing are, together; null once none are.
    static Vector3? Middle(IReadOnlyList<Troop> troops)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (var t in troops)
            if (t != null && t.isActiveAndEnabled) { sum += t.transform.position; n++; }
        return n > 0 ? sum / n : (Vector3?)null;
    }

    static bool Any(IReadOnlyList<Troop> troops, System.Func<Troop, bool> test)
    {
        foreach (var t in troops) if (t != null && t.isActiveAndEnabled && test(t)) return true;
        return false;
    }
}
