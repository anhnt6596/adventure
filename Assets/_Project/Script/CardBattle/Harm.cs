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

public static class Harm
{
    // The kind comes off the source; a source that does not say deals physical.
    public static void Deal(IDamageable target, float amount, object source) =>
        Deal(target, amount, KindOf(source), source);

    public static DamageKind KindOf(object source) =>
        source is IDealsDamage dealer ? dealer.DamageKind : DamageKind.Physical;

    public static void Deal(IDamageable target, float amount, DamageKind kind, object source)
    {
        float defence = 0f;
        if (target is Component c && c.TryGetComponent(out IDefended defended))
            defence = kind == DamageKind.Physical ? defended.Armor : defended.MagicResist;
        // A troop that wrecks buildings hits them harder.
        if (source is Troop troop && troop != null && troop.Stats != null && troop.Stats.structureDamage != 1f
            && target is Component t && t.GetComponentInParent<BattleStructure>() != null)
            amount *= troop.Stats.structureDamage;
        if (target is Component body && body.TryGetComponent(out Troop struck)) amount *= struck.HurtShare;
        target.TakeDamage(amount * Taken(defence), source);
        if (source is Watchtower tower && tower != null) tower.Landed(target);
    }

    // Everything hostile to the team within the radius (world units) takes the blow; hitsAir: flyers too.
    // full: the share of the radius within which it is whole; past it the blow fades (Fade).
    public static void Area(Vector3 at, float radius, int team, float amount, DamageKind kind, object source = null, bool hitsAir = true,
                            float full = 1f)
    {
        CombatWorld.Instance.Rebuild();
        // Its own list: a blow may set off another area before this one is done.
        using var pooled = ListPool<IDamageable>.Get(out var caught);
        CombatWorld.Instance.Overlap(at, radius, team, caught);
        foreach (var d in caught)
            if (d != null && d.Team != Teams.Universal && (hitsAir || !Troop.IsFlying(d)))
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
