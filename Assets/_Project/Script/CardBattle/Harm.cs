using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Every blow in a battle is physical or magic, and is cut by the target's armour or its magic resistance to match.
public enum DamageKind { Physical, Magic }

// Whatever a blow is dealt by (a troop, a tower, a wheel): the kind of damage its blows do.
public interface IDealsDamage { DamageKind DamageKind { get; } }

// Whatever can be hit and stands up to it: its two defences.
public interface IDefended
{
    float Armor { get; }
    float MagicResist { get; }
}

// What an ordinary blow comes to, and whether it is a critical one: it travels with whatever carries the blow, and shows
// where that lands (Harm.Deal). A plain number is a plain blow.
public readonly struct Blow
{
    public readonly float Damage;
    public readonly bool Critical;
    public Blow(float damage, bool critical) => (Damage, Critical) = (damage, critical);
    public Blow Times(float k) => new Blow(Damage * k, Critical);
    public static implicit operator Blow(float damage) => new Blow(damage, false);
}

// A wall one side has standing on the field, see-through (WallGhost): what a troop beyond it deals to anyone of that side behind it loses a
// share on the way, whichever way it comes: struck, shot or thrown. Behind several, only the best of them counts.
public sealed class Bulwark
{
    static readonly List<Bulwark> Standing = new List<Bulwark>();
    static readonly Color Chips = new Color(1f, 0.72f, 0.32f);
    const float High = 0.45f;   // where on it a blow shows

    readonly Vector3 _middle, _way;
    readonly float _half, _keeps;
    readonly int _team;
    readonly WallGhost _ghost;

    // way: where it faces, level. half: how far it goes to each side. keeps: the share it takes off.
    public Bulwark(Vector3 middle, Vector3 way, float half, float keeps, int team)
    {
        (_middle, _way, _half, _keeps, _team) = (middle, way, half, keeps, team);
        _ghost = WallGhost.Raise(middle, way, half);
        Standing.Add(this);
    }

    public void Lower()
    {
        Standing.Remove(this);
        if (_ghost != null) _ghost.Sink();
    }

    // The share of a blow that gets through to the target, the wall it met, if any, and where.
    public static float Through(IDamageable target, object source, out Bulwark on, out Vector3 at)
    {
        (on, at) = (null, default);
        float through = 1f;
        if (Standing.Count == 0 || !(source is Troop striker) || striker == null) return through;
        Vector3 from = striker.transform.position, to = target.Position;
        foreach (var wall in Standing)
        {
            if (wall._team != target.Team) continue;
            float before = Vector3.Dot(from - wall._middle, wall._way), behind = Vector3.Dot(to - wall._middle, wall._way);
            if (before <= 0f || behind >= 0f || 1f - wall._keeps >= through) continue;
            Vector3 met = Vector3.Lerp(from, to, before / (before - behind)), off = met - wall._middle;
            off.y = 0f;
            if (off.sqrMagnitude > wall._half * wall._half) continue;
            (on, through) = (wall, 1f - wall._keeps);
            at = new Vector3(met.x, wall._middle.y + High, met.z);
        }
        return through;
    }

    public void Struck(Vector3 at)
    {
        Spray.Burst(at, 6, 0.06f, Chips, 1.6f, 0.25f);
        if (_ghost != null) _ghost.Struck();
    }
}

public static class Harm
{
    // The kind comes off the source; a source that does not say deals physical.
    public static void Deal(IDamageable target, Blow blow, object source)
    {
        if (blow.Critical) HitSpark.Critical(target);
        Deal(target, blow.Damage, KindOf(source), source);
    }

    public static DamageKind KindOf(object source) =>
        source is IDealsDamage dealer ? dealer.DamageKind : DamageKind.Physical;

    public static void Deal(IDamageable target, float amount, DamageKind kind, object source)
    {
        var struck = target is Component c ? c.GetComponent<Troop>() : null;
        bool slips = struck != null && struck.Slips;
        Bulwark.Through(target, source, out Bulwark wall, out Vector3 met);
        wall?.Struck(met);
        target.TakeDamage(slips ? Mathf.Min(SlippedBlow, Of(target, amount, kind, source)) : Of(target, amount, kind, source), source);
        if (slips) struck.SlipAway();
        if (source is Watchtower tower && tower != null) tower.Landed(target);
        if (source is Troop venomous && venomous != null && venomous.Stats != null && venomous.Stats.poison > 0f)
        {
            Poison.Apply(target, venomous.Stats.poisonSeconds, venomous.Stats.poison);
            venomous.Spread();
        }
    }

    const float SlippedBlow = 1f;   // what a blow does to one that slips away from it

    // What a blow comes to on this target, its defences and the rest counted in.
    public static float Of(IDamageable target, float amount, DamageKind kind, object source)
    {
        float defence = 0f;
        if (target is Component c && c.TryGetComponent(out IDefended defended))
            defence = kind == DamageKind.Physical ? defended.Armor : defended.MagicResist;
        // A troop that wrecks buildings hits them harder.
        if (source is Troop troop && troop != null && troop.Stats != null && troop.Stats.structureDamage != 1f
            && target is Component t && t.GetComponentInParent<BattleStructure>() != null)
            amount *= troop.Stats.structureDamage;
        if (source is Troop cruel && cruel != null && cruel.Stats != null && cruel.Stats.cruelty > 0f && target is Component hurt && hurt.TryGetComponent(out Damageable life))
            amount *= 1f + cruel.Stats.cruelty * (1f - Mathf.Clamp01(life.Hp / life.MaxHp));
        Troop struck = target is Component body && body.TryGetComponent(out Troop troopHit) ? troopHit : null;
        if (struck != null) amount *= struck.HurtShare;
        amount *= Taken(defence) * Bulwark.Through(target, source, out _, out _);
        return struck != null ? struck.Shelled(amount) : amount;
    }

    // Something flying through them: every foe it touches here and has not struck yet takes the blow. air, ground: which
    // of the two it meets. loss: the share it loses with each one it has struck, up to lossMost in all.
    public static void Through(Vector3 at, float radius, int team, HashSet<IDamageable> struck, Blow amount, object source, bool air, bool ground,
                               float loss = 0f, float lossMost = 1f)
    {
        using var pooled = ListPool<IDamageable>.Get(out var met);
        CombatWorld.Instance.Overlap(at, radius, team, met);
        foreach (var d in met)
        {
            if (d == null || !d.IsAlive || d.Team == Teams.Universal || !(Troop.IsFlying(d) ? air : ground) || !struck.Add(d)) continue;
            Vector3 body = d.Position;
            Deal(d, amount.Times(1f - Mathf.Min(lossMost, loss * (struck.Count - 1))), source);
            HitSpark.Heavy(new Vector3(body.x, at.y, body.z));
        }
    }

    // The same along a strip, from so far ahead to so far: as Through, or, when it does not go through, only the first it
    // comes to. How far it gets: to its end, or to that one.
    public static float Strip(Vector3 at, Vector3 way, float from, float to, float wide, int team, HashSet<IDamageable> struck, Blow amount,
                              object source, bool air, bool ground, bool through)
    {
        if (to <= from) return to;
        using var pooled = ListPool<IDamageable>.Get(out var met);
        CombatWorld.Instance.OverlapBox(at + way * ((from + to) * 0.5f), way, wide, (to - from) * 0.5f, team, met);
        met.RemoveAll(d => d == null || !d.IsAlive || d.Team == Teams.Universal || !(Troop.IsFlying(d) ? air : ground) || struck.Contains(d));
        if (met.Count == 0) return to;
        float Along(IDamageable d) => Vector3.Dot(d.Position - at, way);
        if (!through)
        {
            var first = met[0];
            foreach (var d in met) if (Along(d) < Along(first)) first = d;
            met.Clear();
            met.Add(first);
            to = Mathf.Clamp(Along(first) - first.HitRadius, from, to);
        }
        foreach (var d in met)
        {
            struck.Add(d);
            Vector3 body = d.Position;
            Deal(d, amount, source);
            HitSpark.Heavy(body + Vector3.up * (ThrownProp.AimHeight + Troop.Lift(d)));
        }
        return through ? to : to - 1e-4f;
    }

    // Everything hostile to the team within the radius (world units) takes the blow; hitsAir: flyers too; troopsOnly: no buildings.
    // full: the share of the radius within which it is whole; past it the blow fades (Fade).
    public static void Area(Vector3 at, float radius, int team, float amount, DamageKind kind, object source = null, bool hitsAir = true,
                            float full = 1f, bool troopsOnly = false)
    {
        // Its own list: a blow may set off another area before this one is done.
        using var pooled = ListPool<IDamageable>.Get(out var caught);
        CombatWorld.Instance.Overlap(at, radius, team, caught);
        foreach (var d in caught)
            if (d != null && d.Team != Teams.Universal && (hitsAir || !Troop.IsFlying(d)) && (!troopsOnly || d is Component c && c.TryGetComponent(out Troop _)))
                Deal(d, amount * Fade(d, at, radius, full), kind, source);
    }

    // The share of a burst's damage a target caught by it takes: all of it within that share of the radius, down to half
    // at the rim, by how near its body comes to the middle.
    public static float Fade(IDamageable target, Vector3 at, float radius, float full)
    {
        if (full >= 1f) return 1f;
        Vector3 off = target.Position - at;
        off.y = 0f;
        return Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(full * radius, radius, off.magnitude - target.HitRadius));
    }

    // The share of a blow that gets through: all of it at 0, half at 100, a third at 200, never none.
    public static float Taken(float defence) => 100f / (100f + Mathf.Max(0f, defence));
}
