using System.Collections.Generic;
using UnityEngine;

// A tower: picks the nearest hostile in range, drawn as a thin ring at its foot, and keeps it until it dies or
// leaves range. How it hurts depends on its kind: an arrow tower shoots one target; a mortar lobs a shell at where
// the target stands, which bursts on landing and hurts everything round it; a laser holds a beam on its target and
// hurts it every moment the beam is on.
public class Watchtower : MonoBehaviour
{
    const float ShotHeight = 0.7f;
    const float BeamWidth = 0.08f;
    static readonly List<IDamageable> Buffer = new List<IDamageable>();
    static readonly Color EnemyTint = new Color(1f, 0.3f, 0.25f);
    static readonly Color PlayerTint = new Color(0.3f, 0.6f, 1f);

    TowerStats _stats;
    Damageable _self;
    IDamageable _target;
    AttackRunner _attack;
    LineRenderer _beam, _ring;
    Color _tint, _shot;
    float _reach, _damage, _interval;

    public TowerDef Def { get; private set; }
    public int Level { get; private set; }   // upgrades bought so far
    public TowerUpgrade NextUpgrade => Def != null && Level < Def.upgrades.Length ? Def.upgrades[Level] : null;

    Vector3 Muzzle => transform.position + Vector3.up * ShotHeight;

    public static Watchtower Attach(BattleStructure structure, TowerDef def)
    {
        var tower = structure.gameObject.AddComponent<Watchtower>();
        var stats = def.stats;
        tower.Def = def;
        tower._stats = stats;
        tower._self = structure.Health;
        bool mine = structure.Team == Teams.Player;
        tower._tint = mine ? PlayerTint : EnemyTint;
        tower._shot = mine ? BattleColors.PlayerStructure : BattleColors.EnemyStructure;
        if (stats.kind == TowerKind.Beam) tower._beam = Beam(structure.transform, tower._tint);
        tower.Apply(stats.range, stats.damage, stats.attackInterval);
        return tower;
    }

    // Takes the next upgrade's numbers.
    public void Upgrade()
    {
        var next = NextUpgrade;
        if (next == null) return;
        Level++;
        Apply(next.range, next.damage, next.attackInterval);
    }

    void Apply(float range, float damage, float interval)
    {
        _reach = range * BattleWorld.Tile;
        _damage = damage;
        _interval = interval;
        if (_beam == null)
        {
            System.Action<IDamageable> fire = null;
            if (_stats.kind == TowerKind.Mortar)
                fire = t => BattleShell.Launch(Muzzle, t.Position, _stats.flightTime, _damage,
                    _stats.splash * BattleWorld.Tile, _self.Team, _shot, this);
            _attack = new AttackRunner(_stats.timing, _damage, _interval, _shot, this, transform, () => Muzzle, null, fire);
        }
        if (_ring != null) Destroy(_ring.gameObject);
        _ring = BattleVisual.Ring(transform, _reach, new Color(_tint.r, _tint.g, _tint.b, 0.8f));
    }

    static LineRenderer Beam(Transform parent, Color tint)
    {
        var go = new GameObject("Beam") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = BattleVisual.LineMaterial;
        line.positionCount = 2;
        line.startWidth = line.endWidth = BeamWidth;
        line.startColor = line.endColor = tint;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.enabled = false;
        return line;
    }

    void Update()
    {
        if (_stats == null || _self == null || !_self.IsAlive) { if (_beam != null) _beam.enabled = false; return; }

        if (_beam != null)
        {
            if (!InRange(_target)) _target = Nearest();
            bool on = InRange(_target);
            _beam.enabled = on;
            if (!on) return;
            _beam.SetPosition(0, Muzzle);
            _beam.SetPosition(1, _target.Position + Vector3.up * 0.3f);
            _target.TakeDamage(_damage * Time.deltaTime, this);
            return;
        }

        if (!_attack.Swinging && !InRange(_target)) _target = Nearest();
        _attack.Tick(_target, InRange(_target), Time.deltaTime);
    }

    bool InRange(IDamageable t)
    {
        if (t == null || !t.IsAlive) return false;
        Vector3 d = t.Position - transform.position;
        d.y = 0f;
        float reach = _reach + t.HitRadius;
        return d.sqrMagnitude <= reach * reach;
    }

    IDamageable Nearest()
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, _reach, _self.Team, Buffer);

        IDamageable best = null;
        float bestSq = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (d == null || d.Team == Teams.Universal || !InRange(d)) continue;
            float sq = (d.Position - transform.position).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = d; }
        }
        return best;
    }
}
