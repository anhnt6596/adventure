using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Level 2, until it has been won once: the economy lesson. Once the match is on, the camera goes to the gold mine
// the passive card had built and stays on it until it makes its first gold, then gives the field back.
public class Level2Script : ILevelScript
{
    const float FollowDistance = 15f;
    const float LingerAfterGold = 1f;

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        if (level.Cleared) return;
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);

        var well = FirstWell(match.World);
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

    // The mine the match started with: the first structure that makes gold.
    static GoldWell FirstWell(BattleWorld world)
    {
        foreach (var s in world.Structures)
        {
            var well = s != null ? s.GetComponent<GoldWell>() : null;
            if (well != null) return well;
        }
        return null;
    }
}
