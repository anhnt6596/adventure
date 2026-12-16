using System;
using UnityEngine;

// Something a figure throws or shoots: it flies along a low arc to the target, following it if it moves, and does
// its damage only when it arrives. If the target is gone before then the shot has missed: it keeps to its path to
// where the target last was, then carries on a little past it, dropping and shrinking away. A thrown thing tumbles
// end over end; a shot one (a bolt) flies point first in a straight line, its +z the way it goes.
public class ThrownProp : MonoBehaviour
{
    const float AimHeight = 0.25f;
    const float ArcPerDistance = 0.2f;   // height of the arc's top, as a share of the throw's length
    const float Spin = 900f;             // degrees a second
    const float GrowTime = 0.1f;         // swelling to full size after leaving the hand
    const float TrailTime = 0.15f;
    const float MissTime = 0.2f;         // carrying on past a miss, until it has shrunk away
    const float MissCarry = 0.4f;        // share of its speed it carries on with
    const float MissGravity = 9f;

    IDamageable _target;
    Vector3 _line, _aim;
    float _speed, _damage, _travelled, _arc;
    object _source;
    bool _tumble;
    float _scale, _grow, _age;
    Vector3 _velocity;
    float _missed = -1f;   // seconds since it passed a target that had gone; below 0 until then

    public static void Launch(Vector3 from, IDamageable target, float speed, float damage, object source,
                              Action<Transform> build, float scale, bool tumble = true, float grow = 1f,
                              Color? trail = null)
    {
        var go = new GameObject("Thrown") { layer = BattleVisual.Layer };
        go.transform.position = from;
        go.transform.localScale = Vector3.one * scale;

        var p = go.AddComponent<ThrownProp>();
        p._target = target;
        p._line = from;
        p._aim = Aim(target);
        p._speed = speed;
        p._damage = damage;
        p._source = source;
        p._tumble = tumble;
        p._scale = scale;
        p._grow = grow;
        p._arc = tumble ? ArcPerDistance * Vector3.Distance(from, p._aim) : 0f;

        Vector3 flat = p._aim - from;
        flat.y = 0f;
        if (flat.sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(flat);
        build(go.transform);

        if (trail.HasValue)
        {
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = BattleVisual.LineMaterial;
            t.time = TrailTime;
            t.startWidth = scale * grow * 0.08f;
            t.endWidth = 0f;
            t.startColor = trail.Value;
            t.endColor = new Color(trail.Value.r, trail.Value.g, trail.Value.b, 0f);
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static Vector3 Aim(IDamageable target) => target.Position + Vector3.up * (AimHeight + Troop.Lift(target));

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
            // Gone first, then the hit: whatever the hit sets off, this one never lands twice.
            Destroy(gameObject);
            enabled = false;
            Harm.Deal(_target, _damage, _source);
            return;
        }
        _missed = 0f;
        _velocity *= MissCarry;
    }

    void Miss(float dt, float size)
    {
        _missed += dt;
        if (_missed >= MissTime) { Destroy(gameObject); return; }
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
