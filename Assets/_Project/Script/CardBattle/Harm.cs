using UnityEngine;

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
        Deal(target, amount, source is IDealsDamage dealer ? dealer.DamageKind : DamageKind.Physical, source);

    public static void Deal(IDamageable target, float amount, DamageKind kind, object source)
    {
        float defence = 0f;
        if (target is Component c && c.TryGetComponent(out IDefended defended))
            defence = kind == DamageKind.Physical ? defended.Armor : defended.MagicResist;
        // A troop that wrecks buildings hits them harder.
        if (source is Troop troop && troop != null && troop.Stats != null && troop.Stats.structureDamage != 1f
            && target is Component t && t.GetComponentInParent<BattleStructure>() != null)
            amount *= troop.Stats.structureDamage;
        target.TakeDamage(amount * Taken(defence), source);
        if (source is Watchtower tower && tower != null) tower.Landed(target);
    }

    // The share of a blow that gets through: all of it at 0, half at 100, a third at 200, never none.
    public static float Taken(float defence) => 100f / (100f + Mathf.Max(0f, defence));
}
