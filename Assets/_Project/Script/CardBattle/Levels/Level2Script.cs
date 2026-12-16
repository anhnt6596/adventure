using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Level 2, until it has been won once: the economy lesson. The world waits for the player to build a Gold Mine;
// then the camera stays on the mine until it makes its first gold, and gives the field back.
public class Level2Script : ILevelScript
{
    const string Card = "goldmine";
    const float FollowDistance = 15f;
    const float LingerAfterGold = 1f;

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        if (level.Cleared) return;
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);

        await TapCardGuide.Run(match, Card, level.CardFace, level.Overlay, ct, "build it");
        var well = NewestWell(match.World);
        if (well == null) return;

        bool made = false;
        void OnMade() => made = true;
        well.Made += OnMade;
        match.FollowWithCamera(() => well != null ? well.transform.position : (Vector3?)null, FollowDistance);
        try
        {
            await UniTask.WaitUntil(() => made || well == null, cancellationToken: ct);
            await UniTask.Delay(System.TimeSpan.FromSeconds(LingerAfterGold), cancellationToken: ct);
        }
        finally
        {
            if (well != null) well.Made -= OnMade;
            match.ReleaseCamera();
        }
    }

    // The mine just built: the last structure put up that makes gold.
    static GoldWell NewestWell(BattleWorld world)
    {
        var structures = world.Structures;
        for (int i = structures.Count - 1; i >= 0; i--)
        {
            var well = structures[i] != null ? structures[i].GetComponent<GoldWell>() : null;
            if (well != null) return well;
        }
        return null;
    }
}
