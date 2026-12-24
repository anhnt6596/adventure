using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The game's first match: the player is shown how to draw up the dogs on the deck and start the fight, the Admiral gives
// the word and both sides charge. When the first cat falls, before the others are upon him, a dog
// calls for help: the Admiral answers, his skill slides onto the screen, not seen until then, and both sides stand waiting for the
// player to use it on them; from then on they fight, slowed as long as the camera is on the skill (SkillShot). The dogs finish whoever is left, and the cats' base blows up. Beaten, the player starts over from the drawing up, as often as it takes.
public class IntroScript : ILevelScript
{
    public const string Id = "intro";
    const string Troops = "melee";
    const float Breather = 1.2f;     // seconds the fight runs on at most after the first cat falls, the others coming closer
    const float Near = 1.3f;         // tiles from a dog to the next cat at which he calls, far enough for the skill to strike before the cats do
    const float Settle = 0.8f;       // seconds for the camera to come back to the deck after a loss
    const float Alarm = 0.6f;        // seconds the "!" over the dog stands alone before anyone speaks

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await UniTask.WaitUntil(() => match.State == MatchState.Forming, cancellationToken: ct);
        string admiral = match.Collection.Admiral;
        await level.RevealHud(ct);
        while (true)
        {
            await FormationGuide.Run(level, Troops, ct);
            await UniTask.WaitUntil(() => match.State != MatchState.Forming, cancellationToken: ct);
            int downed = match.World.EnemiesDowned;
            await match.Hold(() => DialogueService.Play(level.Overlay, ct, (Speaker.Admiral(admiral), "intro.deploy")));
            await CallForHelp(level, match, admiral, downed, ct);
            await UniTask.WaitUntil(() => match.State != MatchState.Playing, cancellationToken: ct);
            if (match.State != MatchState.Resting) return;
            await UniTask.Delay(System.TimeSpan.FromSeconds(Settle), cancellationToken: ct);
            match.StartOver();
        }
    }

    // The first cat beaten, the others come on, and the Admiral's skill deals with them.
    static async UniTask CallForHelp(LevelContext level, CardBattleMatch match, string admiral, int downed, CancellationToken ct)
    {
        var world = match.World;
        float since = 0f;
        while (match.State == MatchState.Playing && since < Breather)
        {
            // With the first still up it is the second one near him that counts.
            bool beaten = world.EnemiesDowned > downed;
            if (NearADog(world) >= (beaten ? 1 : 2)) break;
            if (beaten) since += Time.deltaTime;
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
        if (match.State != MatchState.Playing || world.EnemiesStanding == 0) return;
        world.AtEase = true;
        try { await AskAdmiral(level, match, admiral, ct); }
        finally { world.AtEase = false; }
    }

    static async UniTask AskAdmiral(LevelContext level, CardBattleMatch match, string admiral, CancellationToken ct)
    {
        await match.Hold(async () =>
        {
            using (new HeadBubble(level.Overlay, match.View, () => HeadOf(match.World), "!"))
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(Alarm), DelayType.UnscaledDeltaTime, cancellationToken: ct);
                await DialogueService.Play(level.Overlay, ct, (Speaker.Card(Troops, right: true), "intro.crowd"),
                    (Speaker.Admiral(admiral), Speaker.AdmiralKey("intro", admiral)));
            }
            match.Hand.MakeReady(match.Hand.SlotOf(admiral));
            await level.RevealSkill(ct);
        }, still: false);
        await TapCardGuide.Run(match, admiral, level.CardFace, level.Overlay, ct, "guide.admiral.fire",
            "guide.admiral.aim", still: false);
    }

    // How many cats are near a dog, for the dog with the most of them.
    static int NearADog(BattleWorld world)
    {
        int most = 0;
        foreach (var dog in world.Allies)
        {
            int near = 0;
            foreach (var cat in world.Enemies)
                if (Vector3.Distance(cat.transform.position, dog.transform.position) <= Near * BattleWorld.Tile) near++;
            most = Mathf.Max(most, near);
        }
        return most;
    }

    static Vector3? HeadOf(BattleWorld world)
    {
        foreach (var dog in world.Allies)
            if (dog != null) return dog.transform.position + Vector3.up * (dog.Height * 1.25f);
        return null;
    }
}
