using System;
using UnityEngine;

// The body an attack animates: AttackRunner calls WindUp as the swing starts and Strike as the blow lands.
public interface ISwingView
{
    void WindUp(Vector3 direction, float duration);
    void Strike(Vector3 direction);
}

// A body with a heavier blow of its own to show: raised higher and held there before it comes down.
public interface IHeavySwingView : ISwingView
{
    void HeavyWindUp(Vector3 direction, float duration);
}

// A body that also lets the shot go itself, from its own hands and with its own missile: an archer hut.
public interface IShooterView : ISwingView
{
    void Shoot(IDamageable target, float speed, float damage, object source);
}

// A body that lobs shells, from its own muzzle and dressed as it likes, and shows their burst itself: a mortar pit.
public interface ILobberView : ISwingView
{
    Vector3 Muzzle { get; }
    void Dress(Transform shell);   // once for each shell: they are used again, by every one of the same type
    float ShellScale { get; }
    void Burst(Vector3 at, float radius);
}

// A body that fires a gatling's rounds: from its own muzzle, dressed as it likes; each Strike is one round going.
public interface IGatlingView : ISwingView
{
    Vector3 Muzzle { get; }
    void Dress(Transform round);   // once for each round, as a lobber's shells
}

// The beats of one attack, shared by troops and towers: lock on to a target, wind up, release, then wait out the
// interval. Damage lands at the end of the swing for a melee blow, or when the shot arrives for a ranged one, so
// what is on screen and what happens to the health bar agree.
//
// A volley (burst above 1) fires its shots back to back, each following one wound up for only the burst gap, and
// only then waits out the interval.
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
    readonly ISwingView _visual;
    readonly Action<IDamageable> _fire;
    readonly int _burst;
    readonly float _burstGap;
    int _shot;   // shots of the volley under way already started

    IDamageable _swingTarget;
    Vector3 _swingDir;   // where the blow was aimed, so it still comes down that way if the target goes first
    float _windup, _cooldown;

    public bool Swinging { get; private set; }

    // Times its damage its blows and shots do.
    public float Power { get; set; } = 1f;

    // How often an ordinary blow is a critical one, and how many times its damage that does. Each blow is rolled for as it
    // lands or its shot goes.
    public float CritChance { get; set; }
    public float CritDamage { get; set; } = 1f;
    // The ordinary blow it is striking.
    public Blow Blow => new Blow(_damage * Power * (_critical ? CritDamage : 1f), _critical);
    bool _critical;
    // A skill's shot, so many times its damage, that may be a critical one as an ordinary blow may.
    public Blow Special(float times)
    {
        bool critical = RollCritical();
        return new Blow(_damage * Power * times * (critical ? CritDamage : 1f), critical);
    }
    bool RollCritical()
    {
        bool critical = SureCritical || CritChance > 0f && UnityEngine.Random.value < CritChance;
        SureCritical = false;
        return critical;
    }
    // The next ordinary blow is a critical one for sure.
    public bool SureCritical { get; set; }

    // Times its own pace it goes through a swing and the rest after it, the one under way too. Its body is to play its
    // swing at the same rate (BlockFigure.SwingRate): the seconds a wind-up is given are those at its own pace.
    public float Speed { get; set; } = 1f;

    // Between two shots of a volley.
    public bool MidVolley => _shot > 0;

    // An ordinary blow came down, or shot went, with its target still there.
    public event Action Landed;

    // The next blow is a special one, with a wind-up of its own, and does not wait out the rest after the last. land is given what it was aimed at, null when that is
    // gone, and answers whether the blow hit anything: until one does, the next is special again.
    Func<IDamageable, bool> _special;
    float _specialWindup;
    bool _specialSwing;
    public bool SpecialSwing => Swinging && _specialSwing;   // under way right now

    public void Empower(float windup, Func<IDamageable, bool> land)
    {
        _specialWindup = windup;
        _special = land;
    }

    public AttackRunner(AttackTiming timing, float damage, float attackSpeed, Color color, object source,
                        Transform owner, Func<Vector3> muzzle, ISwingView visual = null, Action<IDamageable> fire = null,
                        int burst = 1, float burstGap = 0f)
    {
        _burst = Mathf.Max(1, burst);
        _burstGap = burstGap;
        _fire = fire;   // in place of the plain shot or blow, e.g. a lobbed shell
        _timing = timing;
        _damage = damage;
        _interval = 1f / attackSpeed;
        _color = color;
        _source = source;
        _owner = owner;
        _muzzle = muzzle;
        _visual = visual;
    }

    // Another stands in the place of the one a swing under way is meant for.
    public void Redirect(IDamageable from, IDamageable to)
    {
        if (_swingTarget == from) _swingTarget = to;
    }

    // Drops the swing under way, as if it had not begun.
    public void Break()
    {
        if (Swinging || MidVolley) _cooldown = 0f;
        Swinging = false;
        _swingTarget = null;
        _shot = 0;
    }

    // Call every frame with the attacker's current choice of target and whether it is in reach.
    public void Tick(IDamageable target, bool inReach, float dt)
    {
        dt *= Speed;
        _cooldown -= dt;

        if (Swinging)
        {
            _windup -= dt;
            if (_windup <= 0f) Release();
            return;
        }

        if (target == null || !inReach)
        {
            _shot = 0;
            return;
        }
        if (_cooldown > 0f && _special == null) return;

        Swinging = true;
        _swingTarget = target;
        _swingDir = Toward(target);
        _windup = _shot > 0 ? Mathf.Min(_timing.windup, _burstGap) : _timing.windup;
        _shot = (_shot + 1) % _burst;
        _cooldown = _shot > 0 ? 0f : _interval;
        _specialSwing = _special != null;
        if (_specialSwing)
        {
            _windup = _specialWindup;
            _cooldown += _specialWindup - _timing.windup;   // the usual rest after it, however long it took to raise
            if (_visual is IHeavySwingView heavy) heavy.HeavyWindUp(_swingDir, _specialWindup);
            else _visual?.WindUp(_swingDir, _specialWindup);
            return;
        }
        if (_visual != null) _visual.WindUp(Toward(target), _timing.windup);
    }

    void Release()
    {
        Swinging = false;
        var target = _swingTarget;
        _swingTarget = null;
        bool there = target != null && target.IsAlive;
        // A blow once wound up always comes down, the animation played to its end, even on empty air.
        if (_visual != null) _visual.Strike(there ? Toward(target) : _swingDir);
        if (_specialSwing)
        {
            _specialSwing = false;
            if (_special(there ? target : null)) _special = null;
            return;
        }
        if (!there) return;
        _critical = RollCritical();
        Landed?.Invoke();
        if (_fire != null) { _fire(target); return; }
        if (_timing.projectileSpeed > 0f)
        {
            BattleShot.Launch(_muzzle(), target, _timing.projectileSpeed, Blow, _color, _source);
            return;
        }
        Harm.Deal(target, Blow, _source);
    }

    Vector3 Toward(IDamageable target)
    {
        Vector3 d = target.Position - _owner.position;
        d.y = 0f;
        return d.sqrMagnitude > 1e-6f ? d.normalized : _owner.forward;
    }
}
