using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The game's first match: the player is shown how to draw up the dogs on the deck and start the fight, the Admiral gives
// the word and both sides charge. When the first cat falls and the others close in a dog
// calls for help: the Admiral answers, his skill slides onto the screen, not seen until then, and the world waits for the
// player to use it on them. The dogs finish whoever is left, and the cats' base blows up.
public class IntroScript : ILevelScript
{
    public const string Id = "intro";
    const string Troops = "melee";
    const float Breather = 1.2f;     // seconds the fight runs on after the first cat falls, the others coming closer
    const float Alarm = 0.6f;        // seconds the "!" over the dog stands alone before anyone speaks

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        match.AlwaysFollowSkills = true;
        await UniTask.WaitUntil(() => match.State == MatchState.Forming, cancellationToken: ct);
        string admiral = match.Collection.Admiral;
        await level.RevealHud(ct);
        await FormationGuide.Run(level, Troops, ct);
        await UniTask.WaitUntil(() => match.State != MatchState.Forming, cancellationToken: ct);
        await Hold(match, () => DialogueService.Play(level.Overlay, ct, (Speaker.Admiral(admiral), "intro.deploy")));

        await CallForHelp(level, match, admiral, ct);
    }

    // The first cat beaten, the others come on, and the Admiral's skill deals with them.
    static async UniTask CallForHelp(LevelContext level, CardBattleMatch match, string admiral, CancellationToken ct)
    {
        var world = match.World;
        await UniTask.WaitUntil(() => match.State != MatchState.Playing || world.EnemiesDowned >= 1, cancellationToken: ct);
        await UniTask.Delay(System.TimeSpan.FromSeconds(Breather), cancellationToken: ct);
        if (match.State != MatchState.Playing || world.EnemiesStanding == 0) return;
        await Hold(match, async () =>
        {
            using (new HeadBubble(level.Overlay, match.View, () => HeadOf(world), "!"))
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(Alarm), DelayType.UnscaledDeltaTime, cancellationToken: ct);
                await DialogueService.Play(level.Overlay, ct, (Speaker.Card(Troops, right: true), "intro.crowd"),
                    (Speaker.Admiral(admiral), Speaker.AdmiralKey("intro", admiral)));
            }
            match.Hand.MakeReady(match.Hand.SlotOf(admiral));
            await level.RevealSkill(ct);
        });
        await TapCardGuide.Run(match, admiral, level.CardFace, level.Overlay, ct, "guide.admiral.fire",
            "guide.admiral.aim");
    }

    // The world stands still and takes no orders while something is said or shown.
    static async UniTask Hold(CardBattleMatch match, System.Func<UniTask> scene)
    {
        float previousScale = Time.timeScale;
        match.DialogueActive = true;
        Time.timeScale = 0f;
        try { await scene(); }
        finally
        {
            match.DialogueActive = false;
            Time.timeScale = previousScale;
        }
    }

    static Vector3? HeadOf(BattleWorld world)
    {
        foreach (var dog in world.Allies)
            if (dog != null) return dog.transform.position + Vector3.up * (dog.Height * 1.25f);
        return null;
    }
}
