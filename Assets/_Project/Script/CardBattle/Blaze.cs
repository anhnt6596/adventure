using UnityEngine;

// Ground set burning where a fire bomb burst: cracked open (GroundScar), flames licking up out of it, and every troop of the
// other side standing on it hurt a few times a second until it dies down. Neither flyers nor buildings burn.
public sealed class Blaze : MonoBehaviour
{
    const float Ticks = 4f, Flames = 18f;   // bites a second; flames a second over the whole of it
    static readonly LoosePool<Blaze> Pool = new LoosePool<Blaze>("Blaze");
    static readonly Color Flame = new Color(1f, 0.38f, 0.04f), Core = new Color(1f, 0.8f, 0.2f), Ash = new Color(0.25f, 0.24f, 0.23f);

    Vector3 _at;
    float _radius, _left, _perSecond, _tick, _flame;
    int _team;
    object _source;

    // perSecond: what each troop on it loses a second; radius in the world.
    public static void Start(Vector3 at, float radius, float seconds, float perSecond, int team, object source)
    {
        if (seconds <= 0f) return;
        at.y = 0f;
        var b = Pool.Take(out _);
        (b._at, b._radius, b._left, b._perSecond, b._team, b._source, b._tick, b._flame) = (at, radius, seconds, perSecond, team, source, 0f, 0f);
        GroundScar.Shatter(at, radius);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        _left -= dt;
        for (_flame += dt * Flames; _flame >= 1f; _flame--)
        {
            Vector2 off = Random.insideUnitCircle * _radius * 0.9f;
            float size = Random.Range(0.06f, 0.12f);
            bool smoke = Random.value < 0.2f;
            BossFx.Bit(_at + new Vector3(off.x, size * 0.5f, off.y), Vector3.one * size, smoke ? Ash : Random.value < 0.35f ? Core : Flame,
                Vector3.up * Random.Range(0.5f, 0.9f), Random.Range(0.35f, 0.55f), 0f, Random.Range(-200f, 200f), smoke ? 1.2f : -0.3f);
        }
        for (_tick += dt * Ticks; _tick >= 1f && _left > -dt; _tick--)
            Harm.Area(_at, _radius, _team, _perSecond / Ticks, DamageKind.Magic, _source, hitsAir: false, troopsOnly: true);
        if (_left > 0f) return;
        _source = null;
        Pool.Rest(this);
    }
}
