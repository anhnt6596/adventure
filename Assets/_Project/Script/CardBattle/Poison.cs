using UnityEngine;

// Poison on a troop: so many seconds of it, eating a share of its full health every second, dealt in even small
// bites a few times a second. Poisoned again, it only starts its seconds over. Structures do not take it.
// Seen on any troop as PoisonLook draws it.
public class Poison : MonoBehaviour
{
    const int BitesPerSecond = 4;

    Damageable _body;
    Troop _troop;
    float _left, _share, _bite;

    // share: the part of its full health a second of poison takes.
    public static void Apply(IDamageable target, float seconds, float share)
    {
        if (seconds <= 0f || share <= 0f || !(target is Component c) || c == null) return;
        if (c.GetComponent<Troop>() == null) return;   // only troops: buildings are not poisoned
        var body = c.GetComponent<Damageable>();
        if (body == null || !body.IsAlive) return;
        var poison = c.GetComponent<Poison>() ?? c.gameObject.AddComponent<Poison>();
        poison._body = body;
        poison._troop = c.GetComponent<Troop>();
        poison._left = seconds;
        poison._share = Mathf.Max(poison._share, share);
        poison.Show(true);
    }

    void Show(bool on)
    {
        if (_troop == null) return;
        if (_troop.Figure != null) _troop.Figure.Stain(PoisonLook.Venom, on ? PoisonLook.Cast : 0f);
        if (_troop.Bar != null) _troop.Bar.Poisoned = on;
    }

    void Bubbles()
    {
        if (_troop != null) PoisonLook.Bubbles(_troop.transform.position, _troop.Height);
    }

    void OnDisable() => Show(false);

    public bool Active => _left > 0f;

    public static bool On(IDamageable target) => target is Component c && c != null && c.TryGetComponent(out Poison p) && p.Active;

    void Update()
    {
        if (_left <= 0f || _body == null || !_body.IsAlive)
        {
            if (_left > 0f) Show(false);
            _left = 0f;
            return;
        }
        float dt = Mathf.Min(Time.deltaTime, _left);
        _left -= dt;
        _bite += dt;
        float every = 1f / BitesPerSecond;
        while (_bite >= every && _body != null && _body.IsAlive)
        {
            _bite -= every;
            Harm.Deal(_body, _body.MaxHp * _share / BitesPerSecond, DamageKind.Magic, null);
            Bubbles();
        }
        if (_left <= 0f) { _share = 0f; _bite = 0f; Show(false); }
    }
}
