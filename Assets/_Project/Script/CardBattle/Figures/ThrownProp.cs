using System;
using UnityEngine;

// Something a figure throws or shoots: it flies along a low arc to the target, following it if it moves, and does
// its damage only when it arrives. If the target is gone before then the shot has missed: it keeps to its path to
// where the target last was, then carries on a little past it, dropping and shrinking away. A thrown thing tumbles
// end over end; a shot one (a bolt) flies point first in a straight line, its +z the way it goes. Then it rests for the
// next one of its look.
public class ThrownProp : MonoBehaviour
{
    internal const float AimHeight = 0.25f;
    const float ArcPerDistance = 0.2f;   // height of the arc's top, as a share of the throw's length
    const float Spin = 900f;             // degrees a second
    const float GrowTime = 0.1f;         // swelling to full size after leaving the hand
    const float TrailTime = 0.15f;
    const float MissTime = 0.2f;         // carrying on past a miss, until it has shrunk away
    const float MissCarry = 0.4f;        // share of its speed it carries on with
    const float MissGravity = 9f;

    // Where it leaps on to from what it hit: onto a target's head, height above where that stands, for its damage, or, with
    // no target, to a spot on the ground, where it hops once and is gone.
    public readonly struct Hop
    {
        public readonly IDamageable Target;
        public readonly Vector3 Spot;
        public readonly float Height, Damage;
        public Hop(IDamageable target, float height, float damage) => (Target, Spot, Height, Damage) = (target, target.Position, height, damage);
        public Hop(Vector3 spot) => (Target, Spot, Height, Damage) = (null, spot, 0f, 0f);
    }

    const float HopTime = 0.45f;         // from one to the next near by
    const float HopSpeed = 12f;          // ...and no faster than this to one far off
    const float HopArc = 0.9f;           // height of its arc's top; a long one goes higher, as a throw does
    const float GroundHop = 2.2f;        // how fast it goes up off the ground, a unit a second

    static readonly LoosePool<ThrownProp> Pool = new LoosePool<ThrownProp>("Thrown");

    Action<Transform> _look;
    TrailRenderer _trail;
    Func<IDamageable, Hop?> _next;
    float _height;                       // of the point aimed at, over where the target stands

    IDamageable _target;
    Vector3 _line, _aim;
    float _speed, _travelled, _arc;
    Blow _damage;
    object _source;
    bool _tumble;
    float _scale, _grow, _age;
    Vector3 _velocity;
    float _missed = -1f;   // seconds since it passed a target that had gone; below 0 until then

    // look builds it, and is a kept delegate, the same one each time: its props are used again.
    public static void Launch(Vector3 from, IDamageable target, float speed, Blow damage, object source,
                              Action<Transform> look, float scale, bool tumble = true, float grow = 1f,
                              Color? trail = null, Func<IDamageable, Hop?> next = null)
    {
        var p = Pool.Take(out bool fresh, look);
        p.transform.SetPositionAndRotation(from, Quaternion.identity);
        p.transform.localScale = Vector3.one * scale;
        p._look = look;
        if (fresh) look(p.transform);

        p._target = target;
        p._line = from;
        p._height = AimHeight;
        p._aim = p.Aim(target);
        p._next = next;
        p._speed = speed;
        p._damage = damage;
        p._source = source;
        p._tumble = tumble;
        p._scale = scale;
        p._grow = grow;
        p._age = p._travelled = 0f;
        p._velocity = Vector3.zero;
        p._missed = -1f;
        p._grounded = false;
        p._arc = tumble ? ArcPerDistance * Vector3.Distance(from, p._aim) : 0f;

        Vector3 flat = p._aim - from;
        flat.y = 0f;
        if (flat.sqrMagnitude > 1e-6f) p.transform.rotation = Quaternion.LookRotation(flat);

        if (trail.HasValue)
        {
            if (p._trail == null) p._trail = p.gameObject.AddComponent<TrailRenderer>();
            Trail(p._trail, trail.Value, scale * grow, TrailTime);
        }
        if (p._trail != null) p._trail.enabled = trail.HasValue;
    }

    // A fresh trail behind something of that size, so many seconds long.
    internal static void Trail(TrailRenderer t, Color color, float size, float time)
    {
        t.sharedMaterial = BattleVisual.LineMaterial;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.time = time;
        t.startWidth = size * 0.08f;
        t.endWidth = 0f;
        t.startColor = color;
        t.endColor = new Color(color.r, color.g, color.b, 0f);
        t.Clear();   // nothing of its last flight
    }

    void Rest()
    {
        _target = null;
        _source = null;
        _next = null;
        Pool.Rest(this, _look);
    }

    Vector3 Aim(IDamageable target) => target.Position + Vector3.up * (_height + Troop.Lift(target));

    void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
        float size = _scale * (_grow != 1f ? Mathf.Lerp(1f, _grow, _age / GrowTime) : 1f);

        bool alive = _target != null && _target.IsAlive;
        if (_missed >= 0f)
        {
            Miss(dt, size);
            return;
        }
        if (alive) _aim = Aim(_target);
        transform.localScale = Vector3.one * size;

        float step = _speed * Time.deltaTime;
        _travelled += step;
        _line = Vector3.MoveTowards(_line, _aim, step);
        float left = (_aim - _line).magnitude;
        float k = _travelled / (_travelled + left);
        Vector3 was = transform.position;
        transform.position = _line + Vector3.up * (Mathf.Sin(k * Mathf.PI) * _arc);
        if (dt > 0f) _velocity = (transform.position - was) / dt;
        Turn(dt);
        if (left > 1e-3f) return;

        if (alive)
        {
            var hit = _target;
            Blow damage = _damage;
            object source = _source;
            var hop = _next?.Invoke(hit);
            // Gone or on its way first, then the hit: whatever the hit sets off, this one never lands twice.
            if (hop.HasValue) Leap(hop.Value);
            else Rest();
            Harm.Deal(hit, damage, source);
            return;
        }
        _missed = 0f;
        _velocity *= MissCarry;
        if (_grounded) _velocity.y = GroundHop;
    }

    bool _grounded;   // its last leap was to the ground
    void Leap(Hop hop)
    {
        _line = transform.position;
        _target = hop.Target;
        _damage = hop.Damage;
        _height = hop.Height;
        _grounded = hop.Target == null;
        _aim = _grounded ? hop.Spot : Aim(hop.Target);
        _travelled = 0f;
        float far = Vector3.Distance(_line, _aim);
        _speed = Mathf.Min(HopSpeed, Mathf.Max(0.5f, far) / HopTime);
        _arc = Mathf.Max(HopArc, far * ArcPerDistance);
        if (_grounded) _next = null;
    }

    void Miss(float dt, float size)
    {
        _missed += dt;
        if (_missed >= MissTime) { Rest(); return; }
        _velocity.y -= MissGravity * dt;
        transform.position += _velocity * dt;
        transform.localScale = Vector3.one * (size * (1f - _missed / MissTime));
        Turn(dt);
    }

    // End over end, or point first along the way it is going.
    void Turn(float dt)
    {
        if (_tumble) transform.Rotate(Spin * dt, 0f, 0f, Space.Self);
        else if (_velocity.sqrMagnitude > 1e-8f) transform.rotation = Quaternion.LookRotation(_velocity);
    }
}
