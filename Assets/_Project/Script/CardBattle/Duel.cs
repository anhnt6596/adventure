using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// A duel (FormationRound.duel): the two chiefs have their say and the round is drawn up, both still in their seats. As the armies
// charge, the boss rises from his throne and comes down the stairs and the player's admiral gets up from his chair and walks down
// to the deck; each joins the battle as his feet reach the first square of it.
public static class Duel
{
    const float AdmiralPace = 1.5f;                  // world units a second
    const float OffChair = 0.15f, Across = 0.35f;    // shares of the admiral's way: down from his chair's floor; over to his column

    public static async UniTask Run(LevelContext level, CancellationToken ct)
    {
        var match = level.Match;
        await StoryTalk.BeforeDuel(level, ct);
        match.NextRound();
        await UniTask.WaitUntil(() => match.State != MatchState.Forming, cancellationToken: ct);
        await UniTask.WhenAll(BossDown(match, ct), AdmiralDown(match, ct));
    }

    // Until the battle is over: whoever is still on his way then stops.
    static bool On(CardBattleMatch match) => match.State == MatchState.Playing;

    static async UniTask BossDown(CardBattleMatch match, CancellationToken ct)
    {
        if (!match.BossComing) return;
        Vector3 at = await BossWalk(match, ct);
        if (!On(match)) return;
        match.BossLands(at);
        if (match.World.Fort != null && match.World.Fort.Boss is BlockFigure seated && seated != null) seated.gameObject.SetActive(false);
    }

    // Down the stairs and onto the first square before them: where that is.
    static async UniTask<Vector3> BossWalk(CardBattleMatch match, CancellationToken ct)
    {
        var fort = match.World.Fort;
        var figure = fort != null ? fort.Boss : null;
        if (figure == null || !(figure.Moves is IEnthroned moves)) return match.BossSpot(match.World.Field.Middle);
        var at = figure.transform.parent;
        Vector3 from = at.position, way = at.forward, to = match.BossSpot(match.World.Field.Middle);   // no farther than the front row
        float ground = fort.transform.position.y, far = Vector3.Dot(to - from, way);
        from.y = ground;
        moves.Rise();
        for (float t = 0f; On(match); t += Time.deltaTime)
        {
            var (high, ahead) = moves.Down(t, fort.Scale);
            Vector3 was = at.position;
            at.position = from + way * Mathf.Min(ahead, far) + Vector3.up * high;
            Vector3 gone = at.position - was;
            gone.y = 0f;
            figure.Moving = figure.InBlow || Time.deltaTime <= 0f ? Vector3.zero : gone / Time.deltaTime;
            if (high < 1e-3f || ahead >= far) break;
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
        to = match.BossSpot(at.position);
        await Walk(match, figure, at, to, moves.Pace, ct);
        return to;
    }

    static async UniTask Walk(CardBattleMatch match, BlockFigure figure, Transform at, Vector3 to, float pace, CancellationToken ct)
    {
        while (On(match) && (to - at.position).sqrMagnitude > 1e-6f)
        {
            Vector3 way = to - at.position;
            way.y = 0f;
            if (way.sqrMagnitude > 1e-4f) figure.Aim(way);
            figure.Moving = way.normalized * pace;
            at.position = Vector3.MoveTowards(at.position, to, pace * Time.deltaTime);
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
        figure.Moving = Vector3.zero;
        figure.Aim(at.forward);
    }

    static async UniTask AdmiralDown(CardBattleMatch match, CancellationToken ct)
    {
        if (!match.ChampionComing) return;
        var (walker, at) = await AdmiralWalk(match, match.Champion, ct);
        if (!On(match)) return;
        match.ChampionLands(at);
        if (walker != null) Object.Destroy(walker);
    }

    // Down the keep's steps to his place on the deck: what walked there, and where that is.
    static async UniTask<(GameObject walker, Vector3 at)> AdmiralWalk(CardBattleMatch match, CardDef card, CancellationToken ct)
    {
        var world = match.World;
        var seated = world.Ship != null ? world.Ship.Officer(AdmiralFigure.NameOf(card.id)) : null;
        if (seated == null) return (null, match.ChampionSpot);
        seated.Standing = true;
        await UniTask.Delay(System.TimeSpan.FromSeconds(AdmiralFigure.MoveTime), cancellationToken: ct);
        Vector3 from = seated.transform.TransformPoint(seated.StandingOrigin), to = match.ChampionSpot;
        var walker = BattleVisual.Loose("AdmiralDown");
        var at = walker.transform;
        at.SetPositionAndRotation(from, Quaternion.LookRotation(world.Downwind));
        var figure = BlockFigure.Create(card.troop.playerFigure, at, ModelScales.Of(card.troop.playerFigure));
        seated.gameObject.SetActive(false);

        // Over to his column first, then on down the middle.
        Vector3 ahead = at.forward, side = at.right;
        float far = Vector3.Dot(to - from, ahead), over = Vector3.Dot(to - from, side), time = Mathf.Abs(far) / AdmiralPace;
        for (float t = Time.deltaTime; t < time && On(match); t += Time.deltaTime)
        {
            float u = t / time;
            Vector3 was = at.position, next = from + ahead * (far * u) + side * (over * Mathf.SmoothStep(0f, 1f, u / Across));
            next.y = Mathf.Lerp(from.y, to.y + world.StepHeight(next), Mathf.SmoothStep(0f, 1f, u / OffChair));
            at.position = next;
            Vector3 gone = next - was;
            gone.y = 0f;
            if (Time.deltaTime > 0f && gone.sqrMagnitude > 1e-8f)
            {
                figure.Moving = gone / Time.deltaTime;
                figure.Aim(gone);
            }
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
        await Walk(match, figure, at, to, AdmiralPace, ct);
        return (walker, to);
    }
}
