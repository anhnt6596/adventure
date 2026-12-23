using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The game's first match: the Admiral gives the word, the world waits for the player to send in one dog, the hand
// bar goes away and the camera goes with the dog to the end of the match. When the first cat falls the next wave, three cats, comes at once, and once they are close to the dog
// it calls for help: the Admiral answers, his skill slides onto the screen, not seen until then, and the world waits
// for the player to use it on them. The dog finishes them and goes on to the enemy base.
public class IntroScript : ILevelScript
{
    public const string Id = "intro";
    const string Troops = "melee";
    const int Crowd = 3;             // cats in the second wave
    const float CatsNear = 2.5f;     // tiles from the dog to the nearest of them when the world stops for the call for help
    const float Alarm = 0.6f;        // seconds the "!" over the dog stands alone before anyone speaks
    const float FollowDistance = 15f;
    const float LookAhead = 1f;      // tiles in front of the dog, toward the enemy, that the camera is centred on as it walks

    public async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        match.AlwaysFollowSkills = true;
        await UniTask.WaitUntil(() => match.State == MatchState.Playing, cancellationToken: ct);
        string admiral = match.Collection.Admiral;
        await Hold(match, async () =>
        {
            await DialogueService.Play(level.Overlay, ct, (Speaker.Admiral(admiral), "intro.deploy"));
            await level.RevealHud(ct);
        });

        var dogs = new List<Troop>();
        void OnDeployed(CardDef card, IReadOnlyList<Troop> troops) { if (card.id == Troops) dogs.AddRange(troops); }
        match.TroopsDeployed += OnDeployed;
        try
        {
            await TapCardGuide.Run(match, Troops, level.CardFace, level.Overlay, ct);
            match.FollowWithCamera(() => View(match.World, dogs), FollowDistance);
            await level.HideHand(ct);   // one dog is all this match asks for
            await Crowded(level, match, admiral, dogs, ct);
            await UniTask.WaitUntil(() => match.State != MatchState.Playing || Standing(dogs) == null, cancellationToken: ct);
        }
        finally
        {
            match.TroopsDeployed -= OnDeployed;
            match.ReleaseCamera();
        }
    }

    // The first cat beaten, three more come on, and the Admiral's skill deals with them.
    static async UniTask Crowded(LevelContext level, CardBattleMatch match, string admiral, List<Troop> dogs, CancellationToken ct)
    {
        var world = match.World;
        await UniTask.WaitUntil(() => world.EnemiesDowned >= 1, cancellationToken: ct);
        world.Waves.CallNext();
        await UniTask.WaitUntil(() => world.EnemiesStanding >= Crowd, cancellationToken: ct);
        await UniTask.WaitUntil(() => match.State != MatchState.Playing || Standing(dogs) is not Troop dog
            || ToNearestCat(world, dog.transform.position) is not Vector3 way
            || way.magnitude <= CatsNear * BattleWorld.Tile, cancellationToken: ct);
        if (match.State != MatchState.Playing) return;
        await Hold(match, async () =>
        {
            using (new HeadBubble(level.Overlay, match.View, () => HeadOf(Standing(dogs)), "!"))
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

    // What the camera is centred on: a little in front of the first dog sent in that still stands, and from when a cat
    // is that near, midway between the two, so it slides into the fight as they close in. Null once no dog stands.
    static Vector3? View(BattleWorld world, List<Troop> dogs)
    {
        var dog = Standing(dogs);
        if (dog == null) return null;
        float ahead = LookAhead * BattleWorld.Tile;
        Vector3 at = dog.transform.position, lead = world.EnemyBasePosition - world.PlayerBasePosition;
        lead.y = 0f;
        lead = lead.normalized * ahead;
        if (ToNearestCat(world, at) is Vector3 way && way.sqrMagnitude * 0.25f < lead.sqrMagnitude) lead = way * 0.5f;
        return at + lead;
    }

    static Troop Standing(List<Troop> dogs) => dogs.Find(d => d != null && d.isActiveAndEnabled);

    static Vector3? HeadOf(Troop dog) =>
        dog != null ? dog.transform.position + Vector3.up * (dog.Height * 1.25f) : (Vector3?)null;

    // The way along the ground to the cat nearest a point; null when there is none.
    static Vector3? ToNearestCat(BattleWorld world, Vector3 from)
    {
        Vector3? nearest = null;
        foreach (var cat in world.Enemies)
        {
            if (cat == null) continue;
            Vector3 way = cat.transform.position - from;
            way.y = 0f;
            if (nearest is not Vector3 best || way.sqrMagnitude < best.sqrMagnitude) nearest = way;
        }
        return nearest;
    }
}
