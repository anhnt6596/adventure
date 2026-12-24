using System.Collections.Generic;
using UnityEngine;

// A gatling tower's round: shot straight at where its target was, fast, it hurts the first hostile it touches on
// the way. One that touches nothing flies on a little past where it was aimed and is gone.
// It then rests for the next one of its look.
public class GatlingShot : MonoBehaviour
{
    const float Touch = 0.12f;                            // how close a body must come for the round to hit it
    static readonly float Overshoot = 1.5f * BattleWorld.Tile;   // flown on past the aim before a miss is gone
    const float Size = 0.12f;
    static readonly Color Orange = new Color(1f, 0.55f, 0.1f);
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    static readonly LoosePool<GatlingShot> Pool = new LoosePool<GatlingShot>("GatlingShot");

    System.Type _look;
    Vector3 _dir;
    float _speed, _damage, _left;
    int _team;
    object _source;

    // look dresses the round (an orange); without one it is a plain orange ball.
    public static void Launch(Vector3 from, Vector3 aim, float speed, float damage, int team, object source,
                              IGatlingView look = null)
    {
        var s = Pool.Take(out bool fresh, look?.GetType());
        s._look = look?.GetType();
        Vector3 way = aim - from;
        s._dir = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        s._left = way.magnitude + Overshoot;
        s._speed = speed;
        s._damage = damage;
        s._team = team;
        s._source = source;
        s.transform.SetPositionAndRotation(from, Quaternion.LookRotation(s._dir));
        if (!fresh) return;
        if (look != null)
        {
            var body = new GameObject("Body") { layer = s.gameObject.layer }.transform;
            body.SetParent(s.transform, false);
            look.Dress(body);
        }
        else BattleVisual.Model(s.transform, PrimitiveType.Sphere, Vector3.one * Size, Orange);
    }

    void Rest()
    {
        _source = null;
        Pool.Rest(this, _look);
    }

    void Update()
    {
        float step = Mathf.Min(_speed * Time.deltaTime, _left);
        // Checked along the step, not just at its end: fast as it is, it would jump clean over a small body.
        int checks = Mathf.Max(1, Mathf.CeilToInt(step / Touch));
        for (int i = 1; i <= checks; i++)
        {
            Vector3 at = transform.position + _dir * (step * i / checks);
            var hit = FirstAt(at);
            if (hit != null)
            {
                object source = _source;
                Rest();   // before the hit: whatever that sets off, this one never lands twice
                Harm.Deal(hit, _damage, source);
                return;
            }
        }
        transform.position += _dir * step;
        _left -= step;
        if (_left <= 0f) Rest();
    }

    IDamageable FirstAt(Vector3 at)
    {
        CombatWorld.Instance.Overlap(new Vector3(at.x, 0f, at.z), Touch, _team, Buffer);
        foreach (var d in Buffer)
            if (d != null && d.IsAlive && d.Team != Teams.Universal && !IsLoot(d)) return d;
        return null;
    }

    static bool IsLoot(IDamageable d) =>
        d is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Loot;
}
