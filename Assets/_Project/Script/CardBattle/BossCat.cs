using System.Collections.Generic;
using UnityEngine;

// A boss level's enemy base: a Persian cat sitting on a flying carpet. While the level's waves come it sits where
// the base would stand and is hit like one, calling the next wave out early each time its health falls through
// one of Hurry At. Once the last wave is out it sets off for the player's base, low enough over the ground for
// melee to reach it: whatever of the player's comes within range stops it and gets fought, and once that is gone
// it flies on, all the way to the base, which it then attacks.
//
// Its attacks: a hairball lobbed at the nearest of the player's things, bursting where it lands. Once flying, a
// gust every so often off the front of the carpet that hurts and throws back what stands there, its mark shown
// on the ground first, and servants called out round it. Below Rage At it does all of it faster, and flies faster.
public class BossCat : MonoBehaviour, IDealsDamage
{
    const float Hover = 0.3f;          // the carpet's height over the ground, in body widths
    const float Bob = 0.04f;           // how far it rises and sinks as it floats
    const float BobSpeed = 2f;
    const float CatHeight = 0.9f;      // in body widths
    const float WindUp = 0.35f;        // the throw drawn back before the hairball goes
    const float ServantSpread = 0.8f;  // servants come out this far either side of it, world units
    static readonly Color Carpet = new Color(0.7f, 0.12f, 0.16f);
    static readonly Color Trim = new Color(0.95f, 0.75f, 0.25f);
    static readonly Color Field = new Color(0.14f, 0.18f, 0.42f);
    static readonly Color Cushion = new Color(0.45f, 0.16f, 0.55f);
    static readonly Color Hairball = new Color(0.85f, 0.8f, 0.72f);
    static readonly Color GustMark = new Color(0.8f, 0.95f, 1f, 0.6f);
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    BattleWorld _world;
    BossDef _def;
    TroopStats _servant;
    Damageable _self;
    Transform _carpet;
    BlockFigure _cat;
    float _width, _hairball, _gust = -1f, _summon, _bob;
    int _hurried;
    bool _flying;

    // The boss of the match being played, if it has one: for the cheats.
    public static BossCat Current { get; private set; }

    public DamageKind DamageKind => DamageKind.Physical;
    public float Height { get; private set; }
    bool Raging => _self.MaxHp > 0f && _self.Hp / _self.MaxHp < _def.rageAt;
    float Pace => Raging ? _def.rageSpeed : 1f;

    // facing: toward the player's base, the way it sits.
    public static BossCat Build(BattleStructure structure, BattleWorld world, BossDef def, TroopStats servant, Vector3 facing)
    {
        var boss = structure.gameObject.AddComponent<BossCat>();
        Current = boss;
        boss._world = world;
        boss._def = def;
        boss._servant = servant;
        boss._self = structure.Health;
        boss._width = def.body.radius * 2f;
        boss._summon = def.summonEvery;

        var root = new GameObject("BossCat") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        facing.y = 0f;
        if (facing.sqrMagnitude > 1e-6f) root.rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
        root.localScale = Vector3.one * boss._width;
        boss._carpet = root;

        // The carpet: a dark field inside a gold border, a medallion in the middle and gold at its corners, a fringe
        // of tassels along both ends and a big tassel hanging from each corner; a velvet cushion on it, and the cat
        // sitting on that.
        BlockFigure.Cube(root, new Vector3(0f, Hover, 0f), new Vector3(1.1f, 0.05f, 1.4f), Carpet);
        BlockFigure.Cube(root, new Vector3(0f, Hover + 0.003f, 0f), new Vector3(0.8f, 0.05f, 1.1f), Field, shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, Hover + 0.006f, 0f), new Vector3(0.32f, 0.05f, 0.32f), Trim,
            new Vector3(0f, 45f, 0f), shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, Hover + 0.009f, 0f), new Vector3(0.16f, 0.05f, 0.16f), Carpet,
            new Vector3(0f, 45f, 0f), shadow: false);
        for (int s = -1; s <= 1; s += 2)
        {
            BlockFigure.Cube(root, new Vector3(s * 0.55f, Hover + 0.01f, 0f), new Vector3(0.06f, 0.05f, 1.4f), Trim);
            BlockFigure.Cube(root, new Vector3(0f, Hover + 0.01f, s * 0.7f), new Vector3(1.1f, 0.05f, 0.06f), Trim);
            for (int t = -1; t <= 1; t += 2)
            {
                BlockFigure.Cube(root, new Vector3(s * 0.33f, Hover + 0.009f, t * 0.48f), new Vector3(0.1f, 0.05f, 0.1f), Trim,
                    new Vector3(0f, 45f, 0f), shadow: false);
                BlockFigure.Cube(root, new Vector3(s * 0.58f, Hover - 0.05f, t * 0.73f), new Vector3(0.07f, 0.1f, 0.07f), Trim);
                BlockFigure.Cube(root, new Vector3(s * 0.58f, Hover - 0.11f, t * 0.73f), new Vector3(0.04f, 0.05f, 0.04f), Carpet);
            }
            for (int i = -4; i <= 4; i++)
                BlockFigure.Cube(root, new Vector3(i * 0.11f, Hover - 0.02f, s * 0.74f), new Vector3(0.035f, 0.07f, 0.04f), Trim);
        }
        BlockFigure.Cube(root, new Vector3(0f, Hover + 0.08f, 0f), new Vector3(0.72f, 0.12f, 0.72f), Cushion);
        BlockFigure.Cube(root, new Vector3(0f, Hover + 0.08f, 0f), new Vector3(0.74f, 0.03f, 0.74f), Trim);
        for (int s = -1; s <= 1; s += 2)
            for (int t = -1; t <= 1; t += 2)
                BlockFigure.Cube(root, new Vector3(s * 0.37f, Hover + 0.08f, t * 0.37f), new Vector3(0.06f, 0.06f, 0.06f), Trim,
                    new Vector3(0f, 45f, 0f));
        var seat = new GameObject("Seat") { layer = root.gameObject.layer }.transform;
        seat.SetParent(root, false);
        seat.localPosition = new Vector3(0f, Hover + 0.14f, 0f);
        boss._cat = BlockFigure.Create(TroopFigure.PersianCat, seat, CatHeight);
        boss._cat.Aim(facing);
        structure.Health.Damaged += _ => boss._cat.Flash();
        structure.Health.Died += _ => Collapse.Go(structure.transform.position, boss._width, boss.Height, root, Carpet, Trim, Cushion);

        boss.Height = (Hover + CatHeight) * boss._width;
        return boss;
    }

    void Update()
    {
        if (_self == null || !_self.IsAlive || _world == null || !_world.Playing) return;
        float dt = Time.deltaTime;
        _bob += dt * BobSpeed;
        _carpet.localPosition = Vector3.up * (Mathf.Sin(_bob) * Bob * _width);

        Hurry();
        if (!_flying && _world.Waves.Over) _flying = true;

        var target = Nearest();
        _hairball -= dt * Pace;
        if (target != null && _hairball <= 0f)
        {
            _hairball = _def.hairballEvery;
            StartCoroutine(Throw(target));
        }
        if (!_flying) return;

        if (_def.gustEvery > 0f)
        {
            if (_gust < 0f) _gust = _def.gustEvery;
            _gust -= dt * Pace;
            if (target != null && _gust <= 0f)
            {
                _gust = _def.gustEvery;
                StartCoroutine(Gust(target));
            }
        }
        if (_def.summonEvery > 0f)
        {
            _summon -= dt * Pace;
            if (_summon <= 0f)
            {
                _summon = _def.summonEvery;
                Summon();
            }
        }
        if (target == null) Fly(dt);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void DebugFly() => _flying = true;
    public void DebugHurt(float share) => _self.TakeDamage(_self.MaxHp * share, null);

    // Each share of Hurry At its health falls through brings the next wave out now.
    void Hurry()
    {
        if (_def.hurryAt == null || _self.MaxHp <= 0f) return;
        float share = _self.Hp / _self.MaxHp;
        while (_hurried < _def.hurryAt.Length && share < _def.hurryAt[_hurried])
        {
            _hurried++;
            _world.Waves.CallNext();
        }
    }

    // Along the way the enemy's troops take to the player's base.
    void Fly(float dt)
    {
        Vector2 dir = _world.AdvanceDirection(_self.Team, transform.position, _def.body.radius);
        if (dir.sqrMagnitude < 1e-6f) return;
        Vector3 step = new Vector3(dir.x, 0f, dir.y);
        transform.position += step * (_def.flySpeed * Pace * BattleWorld.Tile * dt);
        _carpet.rotation = Quaternion.Slerp(_carpet.rotation, Quaternion.LookRotation(step, Vector3.up), dt * 4f);
        _cat.Aim(step);
    }

    // The nearest of the player's things within range, loot left out.
    IDamageable Nearest()
    {
        float reach = _def.range * BattleWorld.Tile;
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, reach, _self.Team, Buffer);
        IDamageable best = null;
        float bestSq = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (d == null || !d.IsAlive || d.Team == Teams.Universal || d.Team == _self.Team) continue;
            if (d is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Loot) continue;
            float sq = (d.Position - transform.position).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = d; }
        }
        // The player's base is square: by its walls it may be in range before its middle is.
        var home = _world.PlayerBase;
        if (best == null && home != null && home.Health.IsAlive)
        {
            Vector3 d = home.transform.position - transform.position;
            float wall = Mathf.Max(Mathf.Abs(d.x) - home.RectHalf.x, Mathf.Abs(d.z) - home.RectHalf.y);
            if (wall <= reach) best = home.Health;
        }
        return best;
    }

    System.Collections.IEnumerator Throw(IDamageable target)
    {
        Vector3 to = target.Position - transform.position;
        _cat.WindUp(to, WindUp);
        yield return new WaitForSeconds(WindUp / Pace);
        if (_self == null || !_self.IsAlive || target == null || !target.IsAlive) yield break;
        _cat.Strike(to);
        Vector3 from = transform.position + Vector3.up * Height;
        BattleShell.Launch(from, target.Position, _def.hairballFlight, _def.hairballDamage,
            _def.hairballSplash * BattleWorld.Tile, _self.Team, Hairball, this);
    }

    // Marked on the ground in front first, then it blows: everything of the player's in the mark is hurt and
    // thrown back, away from the carpet.
    System.Collections.IEnumerator Gust(IDamageable toward)
    {
        Vector3 ahead = toward.Position - transform.position;
        ahead.y = 0f;
        ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : transform.forward;
        float reach = _def.gustReach * BattleWorld.Tile;
        Vector3 centre = transform.position + ahead * (_def.body.radius + reach * 0.5f);
        BlastMark.Show(centre, reach * 0.5f, GustMark);
        _cat.WindUp(ahead, _def.gustWarning);
        yield return new WaitForSeconds(_def.gustWarning / Pace);
        if (_self == null || !_self.IsAlive) yield break;
        _cat.Strike(ahead);
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(centre, reach * 0.5f, _self.Team, Buffer);
        foreach (var d in Buffer)
        {
            if (d == null || !d.IsAlive || d.Team == Teams.Universal || d.Team == _self.Team) continue;
            if (!(d is Damageable body) || body.GetComponent<Troop>() == null) continue;
            Harm.Deal(d, _def.gustDamage, this);
            Vector3 away = d.Position - transform.position;
            away.y = 0f;
            body.ApplyKnockback((away.sqrMagnitude > 1e-6f ? away.normalized : ahead) * (_def.gustPush * BattleWorld.Tile));
        }
    }

    // Servants out either side of the carpet, a step ahead of it.
    void Summon()
    {
        Vector3 forward = _carpet.forward;
        forward.y = 0f;
        Vector3 across = new Vector3(forward.z, 0f, -forward.x);
        for (int i = 0; i < _def.summonCount; i++)
        {
            float side = _def.summonCount == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (float)(_def.summonCount - 1));
            Vector3 at = transform.position + forward * (_def.body.radius + 0.3f) + across * side * ServantSpread;
            // On a bridge deck as well as on land: anywhere a troop can stand, not just where one may be played.
            if (CollisionSystem.Instance != null && !CollisionSystem.Instance.IsWalkable(at)) at = transform.position;
            _world.SpawnTroop("Servant", at, _servant, _self.Team, TroopRole.Offensive);
        }
    }
}
