using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Level 1, until it has been won once: the camera opens close in on the front of the base, where the soldiers will
// come out, and the world waits for the player to play the Melee card; then the camera goes with the two soldiers
// it sends until they come to blows, and gives the field back where it is. From then on, whenever there is gold
// enough for another Melee, an arrow over the card says to buy it.
public class Level1Script : ILevelScript
{
    const string Card = "melee";
    const float FollowDistance = 15f;

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        if (level.Cleared) return;
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        match.FocusCamera(match.World.TroopSpawnPoint, FollowDistance);

        IReadOnlyList<Troop> sent = null;
        void OnDeployed(CardDef card, IReadOnlyList<Troop> troops) { if (card.id == Card && sent == null) sent = troops; }
        match.TroopsDeployed += OnDeployed;
        try
        {
            await TapCardGuide.Run(match, Card, level.CardFace, level.Overlay, ct);
        }
        finally
        {
            match.TroopsDeployed -= OnDeployed;
        }
        if (sent == null || sent.Count == 0) return;

        match.FollowWithCamera(() => Middle(sent), FollowDistance);
        try
        {
            await UniTask.WaitUntil(() => Middle(sent) == null || Any(sent, t => t.Fighting), cancellationToken: ct);
        }
        finally
        {
            match.ReleaseCamera();
        }

        await PointAtBuy(level, ct);
    }

    // While the level lasts: the arrow over the Melee card whenever it can be played.
    static async UniTask PointAtBuy(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        int slot = -1;
        for (int i = 0; i < match.Hand.Size; i++)
            if (match.Hand.Get(i)?.id == Card) slot = i;
        var face = level.CardFace(Card);
        if (slot < 0 || face == null) return;

        var pointer = new CardPointer(level.Overlay, face, "Buy!");
        try
        {
            while (match.State == MatchState.Playing)
            {
                pointer.Show(match.Playable(slot));
                pointer.Tick();
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
        finally
        {
            pointer.Show(false);
        }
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
