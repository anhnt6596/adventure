using System.Collections.Generic;
using UnityEngine;

// A tower: picks the nearest hostile in range (drawn only while the tower is being placed, see CardBattleMatch)
// and keeps it until it dies or leaves range. How it hurts depends on its kind: an arrow tower shoots one target; a mortar lobs a shell at where
// the target stands, which bursts on landing and hurts everything round it; a gatling fires rounds fast and straight
// at it, each hurting the first hostile it touches.
public class Watchtower : MonoBehaviour, IDealsDamage
{
    const float ShotHeight = 0.7f;
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    TowerStats _stats;
    bool _poisons;   // one of the player's arrow shooters: its arrows carry the deck's poison, if any

    // An arrow of this tower has hit: the deck's poison, if it has any, goes into the troop it hit.
    public void Landed(IDamageable target)
    {
        if (_poisons && _world != null) Poison.Apply(target, _world.ArrowPoisonSeconds, _world.ArrowPoison);
    }
    public DamageKind DamageKind => _stats != null ? _stats.damageKind : DamageKind.Physical;
    Damageable _self;
    IDamageable _target;
    AttackRunner _attack;
    Color _shot;
    float _reach, _damage, _interval, _rangeScale;

    ISwingView _look;

    public TowerDef Def { get; private set; }
    public float Reach => _reach;   // world units, as it shoots
    Transform _origin;
    BattleWorld _world;
    public Transform Post => _origin;   // the guard's own spot on a base, if it is one
    public Vector3 Origin
    {
        get
        {
            Vector3 at = _origin != null ? _origin.position : transform.position;
            at.y = 0f;
            return at;
        }
    }

    Vector3 Muzzle => _look is ILobberView lobber ? lobber.Muzzle
        : _look is IGatlingView gatling ? gatling.Muzzle
        : transform.position + Vector3.up * ShotHeight;

    // look: a body that animates each shot and, if it is a shooter, lets the shot go itself (an archer hut), or if
    // it is a lobber, gives the shells their muzzle, look and burst (a mortar pit); without one the tower stands
    // still and shoots from its top.
    // origin: where its reach is measured
    // from when that is not the structure's middle (a guard on its post of a base).
    public static Watchtower Attach(BattleWorld world, BattleStructure structure, TowerDef def, float rangeScale = 1f,
                                    ISwingView look = null, Transform origin = null)
    {
        var tower = structure.gameObject.AddComponent<Watchtower>();
        tower._world = world;
        tower._look = look;
        tower._origin = origin;
        var stats = def.stats;
        tower._rangeScale = rangeScale;
        tower.Def = def;
        tower._stats = stats;
        tower._self = structure.Health;
        bool mine = structure.Team == Teams.Player;
        tower._poisons = mine && stats.kind == TowerKind.Arrow;
        tower._shot = mine ? BattleColors.PlayerStructure : BattleColors.EnemyStructure;
        tower.Apply(stats.range, stats.damage, stats.attackInterval);
        return tower;
    }

    void Apply(float range, float damage, float interval)
    {
        _reach = range * _rangeScale * BattleWorld.Tile;
        _damage = damage;
        _interval = interval;
        System.Action<IDamageable> fire = null;
        if (_stats.kind == TowerKind.Mortar)
            fire = t => BattleShell.Launch(Muzzle, t.Position, _stats.flightTime, _damage,
                _stats.splash * BattleWorld.Tile, _self.Team, _shot, this, _look as ILobberView, _stats.hitsAir);
        else if (_stats.kind == TowerKind.Gatling)
            fire = t => GatlingShot.Launch(Muzzle, t.Position + Vector3.up * (0.3f + Troop.Lift(t)),
                _stats.timing.projectileSpeed, _damage, _self.Team, this, _look as IGatlingView);
        else if (_look is IShooterView shooter)
            fire = t =>
            {
                shooter.Shoot(t, _stats.timing.projectileSpeed, _damage, this);
            };
        _attack = new AttackRunner(_stats.timing, _damage, _interval, _shot, this, transform, () => Muzzle,
            _look, fire, _stats.burst, _stats.burstGap);
    }

    void Update()
    {
        // Once the match is won or lost, the towers hold their fire like everything else.
        if (_stats == null || _self == null || !_self.IsAlive || _world == null || !_world.Playing) return;

        if (!_attack.Swinging && !InRange(_target)) _target = Nearest();
        _attack.Tick(_target, InRange(_target), Time.deltaTime);
    }

    // Another stands in the place of the one it is shooting at.
    public void Redirect(IDamageable from, IDamageable to)
    {
        if (_target != from) return;
        _target = to;
        _attack.Redirect(from, to);
    }

    bool InRange(IDamageable t)
    {
        if (t == null || !t.IsAlive) return false;
        if (_stats.kind == TowerKind.Mortar && Troop.IsFlying(t)) return false;   // a lobbed shell bursts on the ground
        if (Troop.IsInYard(t)) return false;
        Vector3 d = t.Position - Origin;
        d.y = 0f;
        float reach = _reach + t.HitRadius;
        return d.sqrMagnitude <= reach * reach;
    }

    IDamageable Nearest()
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(Origin, _reach, _self.Team, Buffer);

        IDamageable best = null;
        float bestSq = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (d == null || d.Team == Teams.Universal || !InRange(d) || IsLoot(d)) continue;
            float sq = (d.Position - Origin).sqrMagnitude;
            if (Troop.IsFlying(d)) sq -= 100000f;   // flyers first: few things can reach them, so whatever can, does
            if (sq < bestSq) { bestSq = sq; best = d; }
        }
        return best;
    }

    static bool IsLoot(IDamageable d) => d is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Loot;
}
