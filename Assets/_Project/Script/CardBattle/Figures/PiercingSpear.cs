using System;
using System.Collections.Generic;
using UnityEngine;

// Something thrown so hard that it goes through whoever it meets: it flies to where it was aimed and level on from there,
// point first along its +z, doing its damage once to every foe on its way, and at the end of its flight shrinks away. It then
// rests for the next one of its look.
public class PiercingSpear : MonoBehaviour
{
    public const float Width = 0.15f;   // to each side
    const float Usual = 9f, Fades = 0.12f;

    static readonly LoosePool<PiercingSpear> Pool = new LoosePool<PiercingSpear>("PiercingSpear");

    readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
    Action<Transform> _look;
    Vector3 _from, _way;
    float _aimAt, _aimHeight, _length, _gone, _scale, _speed, _loss, _lossMost;
    Blow _damage;
    TrailRenderer _trail;
    bool _high;
    int _team;
    object _source;

    // length: how far it flies over the ground. look is a kept delegate, the same one each time: its spears are used again.
    // along: the way it flies, when not straight at the middle of the one it is thrown at. loss, lossMost: as in Harm.Through.
    public static void Launch(Vector3 from, IDamageable at, float length, Blow damage, int team, object source, Action<Transform> look, float scale,
                              Vector3? along = null, float speed = Usual, float loss = 0f, float lossMost = 1f, (Color color, float time)? trail = null)
    {
        var s = Pool.Take(out bool fresh, look);
        s._look = look;
        if (fresh) look(s.transform);
        Vector3 way = at.Position - from;
        way.y = 0f;
        s._from = from;
        s._way = along ?? (way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward);
        s._aimAt = Mathf.Max(0.01f, way.magnitude);
        s._aimHeight = at.Position.y + ThrownProp.AimHeight + Troop.Lift(at);
        s._high = Troop.IsFlying(at);
        (s._length, s._damage, s._team, s._source, s._scale, s._gone) = (length, damage, team, source, scale, 0f);
        (s._speed, s._loss, s._lossMost) = (speed, loss, lossMost);
        s._struck.Clear();
        s.transform.localScale = Vector3.one * scale;
        s.Place();
        if (trail is var (color, time))
        {
            if (s._trail == null) s._trail = s.gameObject.AddComponent<TrailRenderer>();
            ThrownProp.Trail(s._trail, color, scale, time);
        }
        if (s._trail != null) s._trail.enabled = trail.HasValue;
    }

    void Place()
    {
        float drop = (_aimHeight - _from.y) / _aimAt;
        bool past = _gone >= _aimAt;
        transform.SetPositionAndRotation(_from + _way * _gone + Vector3.up * (past ? _aimHeight - _from.y : drop * _gone),
            Quaternion.LookRotation(past ? _way : _way + Vector3.up * drop));
    }

    void Update()
    {
        float step = Mathf.Min(_speed * Time.deltaTime, _length - _gone);
        // Those in the air only when it was thrown at one in the air, and the other way round.
        Vector3 mid = _from + _way * (_gone + step * 0.5f);
        mid.y = transform.position.y;
        if (step > 0f) Harm.Through(mid, Width + step * 0.5f, _team, _struck, _damage, _source, _high, !_high, _loss, _lossMost);
        _gone += _speed * Time.deltaTime;
        Place();
        float over = (_gone - _length) / (_speed * Fades);
        if (over > 0f) transform.localScale = Vector3.one * (_scale * Mathf.Max(0f, 1f - over));
        if (over < 1f) return;
        _source = null;
        _struck.Clear();
        Pool.Rest(this, _look);
    }
}
