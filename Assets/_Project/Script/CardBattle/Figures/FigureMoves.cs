using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Something for a shot to fly at where there is no foe: it takes no harm.
public sealed class ShotMark : IDamageable
{
    public Vector3 Position { get; set; }
    public float HitRadius => 0.2f;
    public bool IsAlive => true;
    public int Team => Teams.Universal;
    public void TakeDamage(float amount, object source) { }
    public void ApplyKnockback(Vector3 shove) { }
}

// The moves a card's character shows off on the spot, outside a battle, each the one it makes in battle: a troop walks
// and strikes or shoots, the Pea Dog swells and spits, the fisher lands a fish, an admiral casts, the lucky wheel spins. Never being hurt or
// falling. Play plays one at random, not the last one again.
public sealed class FigureMoves : MonoBehaviour
{
    const float WalkTime = 1.8f;
    const float MarkAhead = 3f, MarkHeight = .4f;
    const float TossTime = 1.05f, TossHeight = .9f, TossTurns = 3f;

    readonly List<Func<IEnumerator>> _moves = new List<Func<IEnumerator>>();
    int _last = -1;
    bool _busy;

    // The moves of the card's character, already built under model; null for a card without one.
    public static FigureMoves Of(CardDef card, Transform model)
    {
        var moves = model.gameObject.AddComponent<FigureMoves>();
        var figure = model.GetComponentInChildren<BlockFigure>();
        switch (card.kind)
        {
            case CardKind.Troop when figure != null:
                moves._moves.Add(() => Walk(figure, card.troop.speed));
                moves._moves.Add(() => Attack(figure, card.troop.timing));
                break;
            case CardKind.Shooter when figure != null:
                moves._moves.Add(() => Spit(figure, card.shooter));
                break;
            case CardKind.Fishing when figure != null:
                moves._moves.Add(() => Catch(figure));
                break;
            case CardKind.Haggler when figure != null:
                moves._moves.Add(() => Haggle(figure));
                break;
            case CardKind.Wheel:
                var disc = model.GetComponentInChildren<LuckyDisc>();
                if (disc != null) moves._moves.Add(disc.Spin);
                break;
            case CardKind.Admiral:
                var admiral = model.GetComponentInChildren<AdmiralFigure>();
                if (admiral == null) break;
                string who = AdmiralFigure.NameOf(card.id);
                AdmiralCast cast = null;
                AdmiralCast.Clip clip = null;
                moves._moves.Add(() => Cast(cast ??= new AdmiralCast(admiral, who), clip ??= ClipOf(who)));
                break;
        }
        if (moves._moves.Count > 0) return moves;
        Destroy(moves);
        return null;
    }

    // Nothing while it is still at the last one.
    public void Play()
    {
        if (_busy) return;
        int next = Random.Range(0, _moves.Count);
        if (next == _last) next = (next + 1) % _moves.Count;
        _last = next;
        StartCoroutine(Playing(_moves[next]()));
    }

    IEnumerator Playing(IEnumerator move)
    {
        _busy = true;
        yield return move;
        _busy = false;
    }

    static IEnumerator Walk(BlockFigure figure, float speed)
    {
        figure.Moving = Vector3.forward * speed;
        yield return new WaitForSeconds(WalkTime);
        figure.Moving = Vector3.zero;
    }

    static IEnumerator Attack(BlockFigure figure, AttackTiming timing)
    {
        // No direction: it goes on facing the way it is turned.
        figure.WindUp(Vector3.zero, timing.windup);
        yield return new WaitForSeconds(timing.windup);
        figure.Strike(Vector3.zero);
        if (timing.projectileSpeed > 0f)
            figure.Fire(new ShotMark { Position = figure.transform.position + figure.transform.forward * MarkAhead + Vector3.up * MarkHeight },
                timing.projectileSpeed, 0f, figure);
        while (figure.InBlow) yield return null;
    }

    static IEnumerator Haggle(BlockFigure figure)
    {
        figure.Cast(null);
        do yield return null; while (figure.Busy());
    }

    static IEnumerator Spit(BlockFigure figure, ShooterStats stats)
    {
        for (float t = 0f; t < stats.charge; t += Time.deltaTime)
        {
            PeaDog.Swell(figure, t / stats.charge);
            yield return null;
        }
        PeaDog.Swell(figure, 0f);
        PeaShot.Launch(figure.Muzzle.position, figure.transform.forward, stats, Teams.Player, figure);
    }

    // The rod snaps up with a fish on it, which lets go and lands in his bucket. caught: what is on it instead, a child
    // of the figure.
    internal static IEnumerator Catch(BlockFigure figure, Transform caught = null)
    {
        Transform rod = null, tip = null, fish = null, bucket = null;
        foreach (var part in figure.GetComponentsInChildren<Transform>(true))
            switch (part.name)
            {
                case "Rod": rod = part; break;
                case "RodTip": tip = part; break;
                case "Fish": fish = part; break;
                case "Bucket": bucket = part; break;
            }
        if (caught != null) fish = caught;
        Vector3 Hanging() => figure.transform.InverseTransformPoint(tip.position) + Vector3.down * .2f;
        Vector3 from = default, into = figure.transform.InverseTransformPoint(bucket.position) + Vector3.up * (.05f * bucket.localScale.y);
        const float land = DogShip.LetGo + DogShip.FlyTime;
        for (float t = 0f; t < DogShip.SnapDone; t += Time.deltaTime)
        {
            rod.localRotation = Quaternion.Euler(-(Dog.RodPitch + DogShip.CatchLift(t)), 0f, 0f);
            fish.gameObject.SetActive(t < land);
            if (t < DogShip.LetGo)
            {
                fish.localPosition = from = Hanging();
                fish.localRotation = Quaternion.LookRotation(Vector3.down) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 25f);
                fish.localScale = Vector3.one * Mathf.Clamp01(t / DogShip.SnapUp);
            }
            else if (t < land)
            {
                float k = (t - DogShip.LetGo) / DogShip.FlyTime;
                fish.localPosition = Vector3.Lerp(from, into, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .35f);
                fish.localRotation = Quaternion.LookRotation(Vector3.down) * Quaternion.Euler(k * 280f, 0f, 0f);
            }
            yield return null;
        }
        rod.localRotation = Quaternion.Euler(-Dog.RodPitch, 0f, 0f);
        fish.gameObject.SetActive(false);
    }

    [Serializable]
    sealed class Casts : AdmiralCast.Clip
    {
        public AdmiralCast.Clip[] casts;   // one for each count of what is called, where the count changes it
    }

    static AdmiralCast.Clip ClipOf(string who)
    {
        var all = AdmiralCast.Load<Casts>("Admiral" + who + "Cast");
        return all.casts != null && all.casts.Length > 0 ? all.casts[0] : all;
    }

    // The cast on his feet, without what it brings down. What he throws goes up spinning and comes back to his paw.
    static IEnumerator Cast(AdmiralCast cast, AdmiralCast.Clip clip)
    {
        var (t, end) = AdmiralCast.Standing(clip);
        var prop = cast.Actor.PropPiece;
        float gone = -1f, back = -1f;
        if (prop != null)
            for (int i = 1; i < clip.shown.Length; i++)
                if (clip.shown[i] != clip.shown[i - 1])
                    if (clip.shown[i]) back = clip.time[i]; else gone = clip.time[i - 1];
        for (; t < end; t += Time.deltaTime)
        {
            if (back > 0f && t >= gone + TossTime)
            {
                t = back;   // he only waits for it from here on
                back = -1f;
            }
            cast.PoseStanding(clip, t);
            if (back > 0f && t >= gone)
            {
                float u = (t - gone) / TossTime;
                prop.gameObject.SetActive(true);
                prop.localPosition += Vector3.up * (TossHeight * 4f * u * (1f - u));
                prop.localRotation *= Quaternion.Euler(0f, 360f * TossTurns * u, 0f);
            }
            yield return null;
        }
        cast.Rest();
    }
}
