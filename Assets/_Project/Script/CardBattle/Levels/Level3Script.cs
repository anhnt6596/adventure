using System.Threading;
using Cysharp.Threading.Tasks;

// Level 3: the first brute felled earns a small gold chest, dropped where it fell.
public class Level3Script : ILevelScript
{
    const int ChestGold = 10;

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await UniTask.WaitUntil(() => match.World != null, cancellationToken: ct);
        var world = match.World;

        bool felled = false;
        UnityEngine.Vector3 fellAt = default;
        void OnSpawned(Troop troop)
        {
            if (!world.IsBrute(troop)) return;
            world.EnemySpawned -= OnSpawned;
            troop.GetComponent<Damageable>().Died += _ =>
            {
                fellAt = troop.transform.position;
                felled = true;
            };
        }
        world.EnemySpawned += OnSpawned;
        try
        {
            await UniTask.WaitUntil(() => felled || match.State == MatchState.Won || match.State == MatchState.Lost,
                cancellationToken: ct);
        }
        finally
        {
            world.EnemySpawned -= OnSpawned;
        }
        if (felled && match.State == MatchState.Playing) world.DropChest(fellAt, ChestGold);
    }
}
