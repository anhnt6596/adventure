using System.Collections.Generic;
using UnityEngine;

// A shooter card's dog, planted on the road or a bridge: it swells up for its charge, then spits one pea at the
// nearest enemy on the ground in range and shrinks back. Charged with nobody to shoot, it holds its breath.
public class PeaDog : MonoBehaviour
{
    const float DogHeight = 1.1f;    // in body widths
    const float SwellBy = 0.35f;      // how much bigger its head grows over a charge
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    BattleWorld _world;
    ShooterStats _stats;
    Damageable _self;
    BlockFigure _dog;
    float _width, _charged;

    public static PeaDog Attach(BattleStructure structure, BattleWorld world, ShooterStats stats, float width,
                                Vector3 facing)
    {
        var dog = structure.gameObject.AddComponent<PeaDog>();
        dog._world = world;
        dog._stats = stats;
        dog._self = structure.Health;
        dog._width = width;

        var body = new GameObject("PeaDog") { layer = BattleVisual.Layer }.transform;
        body.SetParent(structure.transform, false);
        body.localScale = Vector3.one * width;
        dog._dog = BlockFigure.Create(TroopFigure.PeaDog, body, DogHeight);
        dog._dog.Aim(facing);
        structure.Health.Damaged += _ => dog._dog.Flash();
        return dog;
    }

    public float Height => DogHeight * _width;

    void Update()
    {
        if (_self == null || !_self.IsAlive || _world == null || !_world.Playing) return;
        _charged = Mathf.Min(1f, _charged + Time.deltaTime / _stats.charge);
        Swell(_dog, _charged);

        // Turned to the nearest enemy while it swells, so the pea leaves the way it faces.
        var target = Nearest();
        if (target == null) return;
        Vector3 toward = target.Position - transform.position;
        _dog.Aim(toward);
        if (_charged < 1f) return;
        PeaShot.Launch(_dog.Muzzle.position, toward, _stats, _self.Team, this);
        _charged = 0f;
    }

    // Its head at this much of a charge, 0 to 1.
    public static void Swell(BlockFigure dog, float charged) =>
        dog.Head.localScale = Vector3.one * (1f + SwellBy * charged * charged);

    IDamageable Nearest()
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, _stats.range * BattleWorld.Tile, _self.Team, Buffer);
        IDamageable best = null;
        float bestSq = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (!PeaShot.Hits(d, _self.Team)) continue;
            float sq = (d.Position - transform.position).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = d; }
        }
        return best;
    }
}

// A pea: flies straight on along the ground and hits the first enemy on the ground it meets, or is gone after its
// reach. It passes under flyers.
public class PeaShot : MonoBehaviour
{
    const float Size = 0.22f;
    const float HitRadius = 0.15f;
    static readonly Color PeaColor = new Color(0.45f, 0.8f, 0.25f);
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    Vector3 _dir;
    float _speed, _left, _damage;
    int _team;
    object _source;

    public static void Launch(Vector3 from, Vector3 dir, ShooterStats stats, int team, object source)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-6f) return;
        var go = new GameObject("Pea") { layer = BattleVisual.Layer };
        go.transform.position = from;
        var mesh = BattleVisual.Model(go.transform, PrimitiveType.Sphere, Vector3.one * Size, PeaColor);
        mesh.transform.localPosition = Vector3.zero;
        var pea = go.AddComponent<PeaShot>();
        pea._dir = dir.normalized;
        pea._speed = stats.shotSpeed * BattleWorld.Tile;
        pea._left = stats.reach * BattleWorld.Tile;
        pea._damage = stats.damage;
        pea._team = team;
        pea._source = source;
    }

    // What a pea can hit: a living enemy on the ground that is not a prize.
    public static bool Hits(IDamageable d, int team)
    {
        if (d == null || !d.IsAlive || d.Team == Teams.Universal || d.Team == team || Troop.IsFlying(d)) return false;
        return !(d is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Loot);
    }

    void Update()
    {
        float step = Mathf.Min(_left, _speed * Time.deltaTime);
        transform.position += _dir * step;
        _left -= step;

        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, HitRadius, _team, Buffer);
        foreach (var d in Buffer)
        {
            if (!Hits(d, _team)) continue;
            Harm.Deal(d, _damage, _source);
            Destroy(gameObject);
            return;
        }
        if (_left <= 0f) Destroy(gameObject);
    }
}
