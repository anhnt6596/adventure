using UnityEngine;

public class BattleHealth : IDamageableConfig
{
    public float MaxHp { get; set; }
    public int Team { get; }
    public BattleHealth(float maxHp, int team) { MaxHp = maxHp; Team = team; }
}

// Anything in a battle that stands still and can be destroyed: bases, barracks, towers, gold mines.
public class BattleStructure : Unit, IDefended
{
    BattleHealth _health;
    BattleVisual _visual;

    public override int Team => _health != null ? _health.Team : Teams.Universal;
    public override IDamageableConfig DamageableConfig => _health;

    public Damageable Health { get; private set; }
    public float Armor { get; private set; }
    public float MagicResist { get; private set; }
    public string Caption { get; private set; }
    public float Height { get; private set; }
    public bool Raised { get; set; }   // up on a pedestal: melee cannot reach it
    public bool Loot { get; set; }     // a prize, not a foe: towers leave it, troops take it last
    public bool Barrier { get; set; }  // a wall across the way: enemies go round it, and bite it only when held up

    public static BattleStructure Build(string name, Vector3 at, StructureStats stats, int team,
                                        PrimitiveType shape, Vector3 size, Color color, Transform parent,
                                        string caption = null, float barGap = HealthBar.DefaultGap)
    {
        var structure = Raise(name, at, stats, team, parent, caption);
        // Unity's capsule and cylinder are two units tall at scale 1, cube and sphere one.
        structure.Height = size.y * (shape == PrimitiveType.Cylinder || shape == PrimitiveType.Capsule ? 2f : 1f);

        var visual = structure._visual = BattleVisual.Attach(structure.gameObject, shape, size, color);
        structure.Health.Damaged += _ => visual.Flash();
        HealthBar.Attach(structure.Health, barGap);
        return structure;
    }

    // One whose body the caller puts up itself (an archer hut): body builds it and answers its height. The body
    // goes up before the health bar, which rides above its tallest part.
    public static BattleStructure Build(string name, Vector3 at, StructureStats stats, int team, Transform parent,
                                        System.Func<BattleStructure, float> body, string caption = null,
                                        float barGap = HealthBar.DefaultGap)
    {
        var structure = Raise(name, at, stats, team, parent, caption);
        structure.Height = body(structure);
        HealthBar.Attach(structure.Health, barGap);
        return structure;
    }

    // A bare one for a body to be built on and pictured (a card's portrait): no health, no collision, no bar.
    public static BattleStructure Stand(Transform parent)
    {
        var go = new GameObject("Stand");
        go.transform.SetParent(parent, false);
        var structure = go.AddComponent<BattleStructure>();
        structure.Health = go.AddComponent<Damageable>();
        return structure;
    }

    static BattleStructure Raise(string name, Vector3 at, StructureStats stats, int team, Transform parent,
                                 string caption)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;

        var structure = go.AddComponent<BattleStructure>();
        structure._health = new BattleHealth(stats.hp, team);
        structure.Armor = stats.armor;
        structure.MagicResist = stats.magicResist;
        structure.Caption = caption ?? name;

        var body = go.AddComponent<CollisionBody>();
        body.SetRadius(stats.radius);
        body.SetMass(0f);

        structure.Health = go.AddComponent<Damageable>();
        structure.Health.SetHitRadius(stats.radius);
        structure.Health.Died += _ => Destroy(go);
        HitSpark.Watch(structure.Health, 0.4f);
        return structure;
    }

    // Half the side of a square footprint (a base), 0 for a round one: troops line up along its walls and measure
    // their reach to them, and its body is the square, not a circle in it.
    public float SquareHalf { get; private set; }
    // The footprint's half sizes along world x and z (x, y here): the same both ways for a square, longer one way
    // for the ship, whose perimeter wall stands further out in front than its keep's sides. Zero for a round one.
    public Vector2 RectHalf { get; private set; }

    public void MakeSquare(float half) => MakeRect(half, half);

    public void MakeRect(float halfX, float halfZ)
    {
        SquareHalf = Mathf.Max(halfX, halfZ);
        RectHalf = new Vector2(halfX, halfZ);
        GetComponent<CollisionBody>().SetRect(RectHalf * 2f);
    }

    // Built over again: more health, both the ceiling and what it has now, and a taller body, its bar riding up.
    public void Reinforce(float addHp, float heightFactor)
    {
        _health.MaxHp += addHp;
        Health.Heal(addHp);

        if (_visual != null) _visual.StretchUp(heightFactor);
        Grow(Height * (heightFactor - 1f));
    }

    // The body has stood up taller by lift: the height follows, and the bar rides up with it.
    public void Grow(float lift)
    {
        Height += lift;
        var bar = GetComponentInChildren<HealthBar>();
        if (bar != null) bar.transform.position += Vector3.up * lift;
    }
}
