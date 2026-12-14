using UnityEngine;

public class BattleHealth : IDamageableConfig
{
    public float MaxHp { get; set; }
    public int Team { get; }
    public BattleHealth(float maxHp, int team) { MaxHp = maxHp; Team = team; }
}

// Anything in a battle that stands still and can be destroyed: bases, barracks, towers, extractors.
public class BattleStructure : Unit
{
    BattleHealth _health;
    BattleVisual _visual;

    public override int Team => _health != null ? _health.Team : Teams.Universal;
    public override IDamageableConfig DamageableConfig => _health;

    public Damageable Health { get; private set; }
    public string Caption { get; private set; }
    public float Height { get; private set; }
    public bool Raised { get; set; }   // up on a pedestal: melee cannot reach it

    public static BattleStructure Build(string name, Vector3 at, StructureStats stats, int team,
                                        PrimitiveType shape, Vector3 size, Color color, Transform parent,
                                        string caption = null, float barGap = HealthBar.DefaultGap)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;

        var structure = go.AddComponent<BattleStructure>();
        structure._health = new BattleHealth(stats.hp, team);
        structure.Caption = caption ?? name;
        // Unity's capsule and cylinder are two units tall at scale 1, cube and sphere one.
        structure.Height = size.y * (shape == PrimitiveType.Cylinder || shape == PrimitiveType.Capsule ? 2f : 1f);

        var body = go.AddComponent<CollisionBody>();
        body.SetRadius(stats.radius);
        body.SetMass(0f);

        structure.Health = go.AddComponent<Damageable>();
        structure.Health.SetHitRadius(stats.radius);

        var visual = structure._visual = BattleVisual.Attach(go, shape, size, color);
        structure.Health.Damaged += _ => visual.Flash();
        structure.Health.Died += _ => Destroy(go);
        HealthBar.Attach(structure.Health, barGap);
        return structure;
    }

    // Built over again: more health, both the ceiling and what it has now, and a taller body, its bar riding up.
    public void Reinforce(float addHp, float heightFactor)
    {
        _health.MaxHp += addHp;
        Health.Heal(addHp);

        float lift = Height * (heightFactor - 1f);
        Height *= heightFactor;
        _visual.StretchUp(heightFactor);
        var bar = GetComponentInChildren<HealthBar>();
        if (bar != null) bar.transform.position += Vector3.up * lift;
    }
}
