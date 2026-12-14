using System.Collections.Generic;
using UnityEngine;

// Shoots one hostile at a time within its range, drawn as a thin ring at its foot. It keeps its target until that
// target dies or leaves range, then takes the nearest one. Locking on to a new target takes a moment, shown as a
// faint line to it, and each shot flies before it hurts.
public class Watchtower : MonoBehaviour
{
    const float ShotHeight = 1.1f;
    const float AimLineWidth = 0.03f;
    static readonly List<IDamageable> Buffer = new List<IDamageable>();
    static readonly Color EnemyTint = new Color(1f, 0.3f, 0.25f);
    static readonly Color PlayerTint = new Color(0.3f, 0.6f, 1f);

    TowerStats _stats;
    Damageable _self;
    IDamageable _target;
    AttackRunner _attack;
    LineRenderer _aimLine;

    Vector3 Muzzle => transform.position + Vector3.up * ShotHeight;

    public static void Attach(BattleStructure structure, TowerStats stats)
    {
        var tower = structure.gameObject.AddComponent<Watchtower>();
        tower._stats = stats;
        tower._self = structure.Health;
        bool mine = structure.Team == Teams.Player;
        Color tint = mine ? PlayerTint : EnemyTint;
        tower._attack = new AttackRunner(stats.timing, stats.damage, stats.attackInterval,
            mine ? BattleColors.PlayerStructure : BattleColors.EnemyStructure, tower, structure.transform, () => tower.Muzzle);
        BattleVisual.Ring(structure.transform, stats.range, new Color(tint.r, tint.g, tint.b, 0.8f));

        var aim = new GameObject("Aim") { layer = BattleVisual.Layer };
        aim.transform.SetParent(structure.transform, false);
        tower._aimLine = aim.AddComponent<LineRenderer>();
        tower._aimLine.sharedMaterial = BattleVisual.LineMaterial;
        tower._aimLine.positionCount = 2;
        tower._aimLine.startWidth = tower._aimLine.endWidth = AimLineWidth;
        tower._aimLine.startColor = tower._aimLine.endColor = new Color(tint.r, tint.g, tint.b, 0.35f);
        tower._aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tower._aimLine.enabled = false;
    }

    void Update()
    {
        if (_stats == null || _self == null || !_self.IsAlive) { if (_aimLine != null) _aimLine.enabled = false; return; }

        if (!_attack.Swinging && !InRange(_target)) _target = Nearest();
        _attack.Tick(_target, InRange(_target), Time.deltaTime);

        _aimLine.enabled = _attack.Aiming && InRange(_target);
        if (_aimLine.enabled)
        {
            _aimLine.SetPosition(0, Muzzle);
            _aimLine.SetPosition(1, _target.Position + Vector3.up * 0.6f);
        }
    }
    bool InRange(IDamageable t)
    {
        if (t == null || !t.IsAlive) return false;
        Vector3 d = t.Position - transform.position;
        d.y = 0f;
        float reach = _stats.range + t.HitRadius;
        return d.sqrMagnitude <= reach * reach;
    }

    IDamageable Nearest()
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, _stats.range, _self.Team, Buffer);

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
