using System;
using UnityEngine;

// The beats of one attack, shared by troops and towers: lock on to a target, wind up, release, then wait out the
// interval. Damage lands at the end of the swing for a melee blow, or when the shot arrives for a ranged one, so
// what is on screen and what happens to the health bar agree.
//
// A swing, once started, always finishes against the target it started on, even if the attacker would rather
// look elsewhere by then; a fresh target restarts the lock.
public class AttackRunner
{
    readonly AttackTiming _timing;
    readonly float _damage, _interval;
    readonly Color _color;
    readonly object _source;
    readonly Transform _owner;
    readonly Func<Vector3> _muzzle;
    readonly BattleVisual _visual;
    readonly Action<IDamageable> _fire;

    IDamageable _swingTarget;
    float _windup, _cooldown;

    public bool Swinging { get; private set; }

    public AttackRunner(AttackTiming timing, float damage, float interval, Color color, object source,
                        Transform owner, Func<Vector3> muzzle, BattleVisual visual = null, Action<IDamageable> fire = null)
    {
        _fire = fire;   // in place of the plain shot or blow, e.g. a lobbed shell
        _timing = timing;
        _damage = damage;
        _interval = interval;
        _color = color;
        _source = source;
        _owner = owner;
        _muzzle = muzzle;
        _visual = timing.projectileSpeed > 0f ? null : visual;   // a shooter stands still; only melee leans and lunges
    }

    // Call every frame with the attacker's current choice of target and whether it is in reach.
    public void Tick(IDamageable target, bool inReach, float dt)
    {
        _cooldown -= dt;

        if (Swinging)
        {
            _windup -= dt;
            if (_windup <= 0f) Release();
            return;
        }

        if (target == null || !inReach || _cooldown > 0f) return;

        Swinging = true;
        _swingTarget = target;
        _windup = _timing.windup;
        _cooldown = _interval;
        if (_visual != null) _visual.WindUp(Toward(target), _timing.windup);
    }

    void Release()
    {
        Swinging = false;
        var target = _swingTarget;
        _swingTarget = null;
        if (target == null || !target.IsAlive) return;

        if (_visual != null) _visual.Strike(Toward(target));
        if (_fire != null) { _fire(target); return; }
        if (_timing.projectileSpeed > 0f)
        {
            BattleShot.Launch(_muzzle(), target, _timing.projectileSpeed, _damage, _color, _source);
            return;
        }
        target.TakeDamage(_damage, _source);
    }

    Vector3 Toward(IDamageable target)
    {
        Vector3 d = target.Position - _owner.position;
        d.y = 0f;
        return d.sqrMagnitude > 1e-6f ? d.normalized : _owner.forward;
    }
}
