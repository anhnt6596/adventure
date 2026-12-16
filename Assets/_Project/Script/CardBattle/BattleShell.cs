using System.Collections.Generic;
using UnityEngine;

// A mortar shell: lobbed in an arc at a spot on the ground, it bursts where it lands and hurts every hostile within
// its radius. It does not follow its target; a troop that has moved on by then is missed.
public class BattleShell : MonoBehaviour
{
    const float Size = 0.22f;
    const float ArcPerDistance = 0.4f;   // apex height for each unit of flight
    const float BurstTime = 0.25f;
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    Vector3 _from, _to;
    float _time, _flight, _damage, _radius, _arc, _burst = -1f;
    bool _hitsAir;   // the burst catches flyers too
    int _team;
    object _source;
    Transform _ball;
    LineRenderer _ring;
    ILobberView _look;

    // look: dresses the shell and shows its burst in place of the plain ball and ring.
    public static void Launch(Vector3 from, Vector3 to, float flightTime, float damage, float radius, int team, Color color,
                              object source, ILobberView look = null, bool hitsAir = false)
    {
        to.y = 0f;
        var go = new GameObject("Shell") { layer = BattleVisual.Layer };
        var s = go.AddComponent<BattleShell>();
        s._from = from;
        s._to = to;
        float distance = Vector3.Distance(new Vector3(from.x, 0f, from.z), to);
        s._flight = Mathf.Max(0.05f, flightTime);
        s._arc = 0.5f + distance * ArcPerDistance;
        s._damage = damage;
        s._hitsAir = hitsAir;
        s._radius = radius;
        s._team = team;
        s._source = source;
        s._look = look;
        if (look != null)
        {
            s._ball = new GameObject("Body") { layer = go.layer }.transform;
            s._ball.SetParent(go.transform, false);
            look.Dress(s._ball);
        }
        else
        {
            s._ball = BattleVisual.Model(go.transform, PrimitiveType.Sphere, Vector3.one * Size, color).transform;
            s._ring = BattleVisual.Ring(go.transform, Mathf.Max(0.05f, radius), color);
            s._ring.enabled = false;
        }
        go.transform.position = from;
    }

    void Update()
    {
        if (_burst >= 0f)
        {
            _burst += Time.deltaTime / BurstTime;
            if (_burst >= 1f) Destroy(gameObject);
            return;
        }

        _time += Time.deltaTime;
        float t = Mathf.Clamp01(_time / _flight);
        Vector3 p = Vector3.Lerp(_from, _to, t);
        p.y += 4f * _arc * t * (1f - t);
        _ball.position = p;
        if (t < 1f) return;

        Burst();
    }

    void Burst()
    {
        _burst = 0f;
        _ball.gameObject.SetActive(false);
        if (_look != null) _look.Burst(_to, _radius);
        else
        {
            _ring.transform.position = _to + Vector3.up * 0.05f;
            _ring.enabled = true;
        }

        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(_to, _radius, _team, Buffer);
        foreach (var d in Buffer)
            if (d != null && d.Team != Teams.Universal && (_hitsAir || !Troop.IsFlying(d))) Harm.Deal(d, _damage, _source);
    }
}
