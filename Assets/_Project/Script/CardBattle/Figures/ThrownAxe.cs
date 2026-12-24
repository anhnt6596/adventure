using System;
using System.Collections.Generic;
using UnityEngine;

// Something thrown that turns over and over through whoever is in its way, does its damage once to each, and sticks in the
// ground at the end of its flight until its owner takes it up again, or is gone. It then rests for the next one of its look.
public class ThrownAxe : MonoBehaviour
{
    const float Width = 0.17f, From = 0.3f;
    const float High = 0.7f, Sunk = 0.08f, Arc = 0.12f;   // where it leaves the hand and where it sticks, in its owner's heights; its arc
    const float Out = -150f, Stuck = -35f;                // how it is turned as it goes, and in the ground, leaning back the way it came
    const float TurnsPerUnit = 0.6f, Fades = 0.25f;
    static readonly Color Dirt = new Color(0.3f, 0.16f, 0.07f);

    static readonly Dictionary<Action<Transform>, Stack<ThrownAxe>> Resting = new Dictionary<Action<Transform>, Stack<ThrownAxe>>();

    readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
    Action<Transform> _look;
    Component _owner;
    IDamageable _building;
    Vector3 _from, _way;
    float _length, _speed, _damage, _scale, _gone, _lift, _aimAt, _turns, _fading;
    int _team;

    public bool Lies => _gone >= _length;
    public Vector3 Spot => _from + _way * _length;

    // length: how far it goes over the ground from there. A building stops it short, so one it was aimed at takes the blow as
    // it comes down. look is a kept delegate, the same one each time, its middle the end that sticks.
    public static ThrownAxe Launch(Vector3 from, Vector3 way, float length, IDamageable at, bool building, float speed, float damage,
                                   int team, Component owner, Action<Transform> look, float scale)
    {
        if (!Resting.TryGetValue(look, out var resting)) Resting[look] = resting = new Stack<ThrownAxe>();
        ThrownAxe a = null;
        while (a == null && resting.Count > 0) a = resting.Pop();   // one resting in a scene since unloaded is gone
        if (a == null)
        {
            a = new GameObject("ThrownAxe") { layer = BattleVisual.Layer }.AddComponent<ThrownAxe>();
            a._look = look;
            look(a.transform);
        }
        (a._from, a._way, a._length, a._speed, a._damage, a._team, a._owner, a._scale) = (from, way, length, speed, damage, team, owner, scale);
        a._building = building ? at : null;
        a._lift = Troop.Lift(at);
        Vector3 off = at.Position - from;
        a._aimAt = Mathf.Clamp(new Vector2(off.x, off.z).magnitude, 0.01f, Mathf.Max(0.02f, length - 0.01f));
        a._turns = 360f * Mathf.Max(1, Mathf.RoundToInt(length * TurnsPerUnit));
        a._gone = Mathf.Min(From, length);
        a._fading = 0f;
        a._struck.Clear();
        a.transform.localScale = Vector3.one * scale;
        a.Place();
        a.gameObject.SetActive(true);
        if (a.Lies) a.Land();
        return a;
    }

    // Its owner has it back.
    public void Take()
    {
        Dust(8);
        Rest();
    }

    void Rest()
    {
        _owner = null;
        _building = null;
        _struck.Clear();
        gameObject.SetActive(false);
        Resting[_look].Push(this);
    }

    void Place()
    {
        float k = _length > From ? Mathf.InverseLerp(From, _length, _gone) : 1f;
        // Up to one in the air on the way, and down again from there.
        float up = _lift * (_gone < _aimAt ? _gone / _aimAt : Mathf.InverseLerp(_length, _aimAt, _gone));
        Vector3 at = _from + _way * _gone;
        at.y = _from.y + Mathf.Lerp(High, Sunk, k * k) * _scale + Arc * Mathf.Sin(k * Mathf.PI) + up;
        transform.SetPositionAndRotation(at, Quaternion.LookRotation(_way) * Quaternion.Euler(Mathf.Lerp(Out - _turns, Stuck, k), 0f, 0f));
    }

    void Update()
    {
        if (!Lies)
        {
            float step = Mathf.Min(_speed * Time.deltaTime, _length - _gone);
            Vector3 mid = _from + _way * (_gone + step * 0.5f);
            mid.y = transform.position.y;
            _gone = Mathf.Min(_length, _gone + step + 1e-5f);
            Place();
            Harm.Through(mid, Width + step * 0.5f, _team, _struck, _damage, _owner, _lift > 0f, true);
            if (Lies) Land();
            return;
        }
        if (_owner != null) return;
        _fading += Time.deltaTime;
        transform.localScale = Vector3.one * (_scale * Mathf.Max(0f, 1f - _fading / Fades));
        if (_fading >= Fades) Rest();
    }

    void Land()
    {
        Dust(12);
        if (_building != null && _building.IsAlive && _struck.Add(_building)) Harm.Deal(_building, _damage, _owner);
    }

    void Dust(int bits) => Spray.Burst(transform.position, bits, 0.075f, Dirt, 1.3f, 0.35f);
}
