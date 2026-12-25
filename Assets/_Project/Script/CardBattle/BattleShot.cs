using UnityEngine;

// A placeholder shot: a ray that grows from the shooter toward the target, following it if it moves, and does its
// damage only when it arrives. If the target is gone by then the shot carries on to where it last was and misses.
// It then rests for the next one.
public class BattleShot : MonoBehaviour
{
    const float Width = 0.14f;
    const float FadeTime = 0.12f;
    const float AimHeight = 0.6f;

    static readonly LoosePool<BattleShot> Pool = new LoosePool<BattleShot>("Shot");

    IDamageable _target;
    Vector3 _from, _head, _lastSeen;
    float _speed, _fade = -1f;
    Blow _damage;
    object _source;
    LineRenderer _line;
    Color _color;

    public static void Launch(Vector3 from, IDamageable target, float speed, Blow damage, Color color, object source)
    {
        var p = Pool.Take(out bool fresh);
        p._target = target;
        p._from = p._head = from;
        p._lastSeen = target.Position + Vector3.up * (AimHeight + Troop.Lift(target));
        p._speed = speed;
        p._damage = damage;
        p._source = source;
        p._color = color;
        p._fade = -1f;

        if (fresh)
        {
            p._line = p.gameObject.AddComponent<LineRenderer>();
            p._line.sharedMaterial = BattleVisual.LineMaterial;
            p._line.positionCount = 2;
            p._line.startWidth = Width * 0.4f;
            p._line.endWidth = Width;
            p._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        p.Draw(1f);
    }

    void Update()
    {
        if (_fade >= 0f)
        {
            _fade += Time.deltaTime / FadeTime;
            if (_fade < 1f) { Draw(1f - _fade); return; }
            _target = null;
            _source = null;
            Pool.Rest(this);
            return;
        }

        bool alive = _target != null && _target.IsAlive;
        if (alive) _lastSeen = _target.Position + Vector3.up * (AimHeight + Troop.Lift(_target));

        _head = Vector3.MoveTowards(_head, _lastSeen, _speed * Time.deltaTime);
        Draw(1f);
        if ((_head - _lastSeen).sqrMagnitude > 1e-4f) return;

        _fade = 0f;
        // Fading from here on, before the hit: whatever the hit sets off, this one never lands twice.
        if (alive) Harm.Deal(_target, _damage, _source);
    }

    void Draw(float alpha)
    {
        _line.SetPosition(0, _from);
        _line.SetPosition(1, _head);
        var c = _color;
        c.a = alpha;
        _line.startColor = new Color(c.r, c.g, c.b, alpha * 0.25f);
        _line.endColor = c;
    }
}
