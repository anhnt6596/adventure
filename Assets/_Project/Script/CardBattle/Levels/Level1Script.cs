using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Level 1, until it has been won once: the world waits for the player to seat the Fishing Dog, the camera stays with him
// till his first catch, and its meat is for a melee dog, the next card to play. From there the player is on their own.
public class Level1Script : ILevelScript
{
    const string Fisher = "goldmine", Troops = "melee";
    const float CameraDistance = 20f;
    const float FirstCatch = 4f;   // seconds to the first one, sooner than he fishes, for the player waits with him
    const float Landing = 1.4f;    // seconds more, for the fish to reach his bucket

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        if (level.Cleared) return;
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        if (match.Hand.SlotOf(Fisher) >= 0 && match.World.FishSlotCount > 0) await Fish(level, match, ct);
        await TapCardGuide.Run(match, Troops, level.CardFace, level.Overlay, ct);
    }

    static async UniTask Fish(LevelContext level, CardBattleMatch match, CancellationToken ct)
    {
        var world = match.World;
        Vector3 seat = world.FishSlotAt(0);
        match.FollowWithCamera(() => seat, CameraDistance);
        try
        {
            await TapCardGuide.Run(match, Fisher, level.CardFace, level.Overlay, ct, "guide.fish", "guide.fish.place", seat);
            await UniTask.WaitUntil(() => match.State != MatchState.Playing || world.Fishers.Count > 0, cancellationToken: ct);
            if (match.State != MatchState.Playing) return;
            var fisher = world.Fishers[0];
            seat = world.FishSlotAt(fisher.Slot);
            await UniTask.WaitForSeconds(FirstCatch, cancellationToken: ct);
            if (match.State != MatchState.Playing) return;
            fisher.Catch();
            await UniTask.WaitForSeconds(Landing, cancellationToken: ct);
        }
        finally
        {
            match.ReleaseCamera();
        }
    }
}
