using System;
using System.Collections.Generic;
using UnityEngine;

// Something thrown so hard that it goes through whoever it meets: it flies to where it was aimed and level on from there,
// point first along its +z, doing its damage once to every foe on its way, and at the end of its flight shrinks away. It then
// rests for the next one of its look.
public class PiercingSpear : MonoBehaviour
{
    const float Speed = 9f, Width = 0.15f, Fades = 0.12f;

    static readonly Dictionary<Action<Transform>, Stack<PiercingSpear>> Resting = new Dictionary<Action<Transform>, Stack<PiercingSpear>>();

    readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
    Action<Transform> _look;
    Vector3 _from, _way;
    float _aimAt, _aimHeight, _length, _gone, _damage, _scale;
    bool _high;
    int _team;
    object _source;

    // length: how far it flies over the ground. look is a kept delegate, the same one each time: its spears are used again.
    public static void Launch(Vector3 from, IDamageable at, float length, float damage, int team, object source, Action<Transform> look, float scale)
    {
        if (!Resting.TryGetValue(look, out var resting)) Resting[look] = resting = new Stack<PiercingSpear>();
        PiercingSpear s = null;
        while (s == null && resting.Count > 0) s = resting.Pop();   // one resting in a scene since unloaded is gone
        if (s == null)
        {
            s = new GameObject("PiercingSpear") { layer = BattleVisual.Layer }.AddComponent<PiercingSpear>();
            s._look = look;
            look(s.transform);
        }
        Vector3 way = at.Position - from;
        way.y = 0f;
        s._from = from;
        s._way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        s._aimAt = Mathf.Max(0.01f, way.magnitude);
        s._aimHeight = at.Position.y + ThrownProp.AimHeight + Troop.Lift(at);
        s._high = Troop.IsFlying(at);
        (s._length, s._damage, s._team, s._source, s._scale, s._gone) = (length, damage, team, source, scale, 0f);
        s._struck.Clear();
        s.transform.localScale = Vector3.one * scale;
        s.Place();
        s.gameObject.SetActive(true);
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
        float step = Mathf.Min(Speed * Time.deltaTime, _length - _gone);
        // Those in the air only when it was thrown at one in the air, and the other way round.
        Vector3 mid = _from + _way * (_gone + step * 0.5f);
        mid.y = transform.position.y;
        if (step > 0f) Harm.Through(mid, Width + step * 0.5f, _team, _struck, _damage, _source, _high, !_high);
        _gone += Speed * Time.deltaTime;
        Place();
        float over = (_gone - _length) / (Speed * Fades);
        if (over > 0f) transform.localScale = Vector3.one * (_scale * Mathf.Max(0f, 1f - over));
        if (over < 1f) return;
        _source = null;
        _struck.Clear();
        gameObject.SetActive(false);
        Resting[_look].Push(this);
    }
}
