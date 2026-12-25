using System.Collections.Generic;
using UnityEngine;

// A mortar shell: lobbed in an arc at a spot on the ground, it bursts where it lands and hurts every hostile within
// its radius. It does not follow its target; a troop that has moved on by then is missed.
// It then rests for the next one of its look.
public class BattleShell : MonoBehaviour
{
    const float Size = 0.22f;
    const float ArcPerDistance = 0.4f;   // apex height for each unit of flight
    const float BurstTime = 0.25f;

    static readonly LoosePool<BattleShell> Pool = new LoosePool<BattleShell>("Shell");

    Vector3 _from, _to;
    float _time, _flight, _damage, _radius, _arc, _burst = -1f;
    bool _hitsAir;   // the burst catches flyers too
    int _team;
    object _source;
    Transform _ball;
    LineRenderer _ring;
    ILobberView _look;
    System.Action<Vector3, float> _shown;

    // look: dresses the shell and shows its burst in place of the plain ball and ring. shown: shows the burst of a plain ball,
    // given its spot and radius, in place of the ring.
    public static void Launch(Vector3 from, Vector3 to, float flightTime, float damage, float radius, int team, Color color,
                              object source, ILobberView look = null, bool hitsAir = false,
                              System.Action<Vector3, float> shown = null)
    {
        to.y = 0f;
        var s = Pool.Take(out bool fresh, look?.GetType());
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
        s._shown = shown;
        s._time = 0f;
        s._burst = -1f;
        s.transform.position = from;
        s.transform.localScale = Vector3.one * (look != null ? look.ShellScale : 1f);
        if (fresh && look != null)
        {
            s._ball = new GameObject("Body") { layer = s.gameObject.layer }.transform;
            s._ball.SetParent(s.transform, false);
            look.Dress(s._ball);
        }
        else if (fresh)
        {
            s._ball = BattleVisual.Model(s.transform, PrimitiveType.Sphere, Vector3.one * Size, color).transform;
            s._ring = BattleVisual.Ring(s.transform, Mathf.Max(0.05f, radius), color);
        }
        else if (look == null)
        {
            BattleVisual.Recolor(s._ball.gameObject, color);
            BattleVisual.SetRing(s._ring, Mathf.Max(0.05f, radius), color);
        }
        if (s._ring != null) s._ring.enabled = false;
        s._ball.position = from;
        s._ball.gameObject.SetActive(true);
    }

    void Update()
    {
        if (_burst >= 0f)
        {
            _burst += Time.deltaTime / BurstTime;
            if (_burst < 1f) return;
            var look = _look?.GetType();
            _look = null;
            _shown = null;
            _source = null;
            Pool.Rest(this, look);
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
        else if (_shown != null) _shown(_to, _radius);
        else
        {
            _ring.transform.position = _to + Vector3.up * 0.05f;
            _ring.enabled = true;
        }

        Harm.Area(_to, _radius, _team, _damage, Harm.KindOf(_source), _source, _hitsAir);
    }
}
