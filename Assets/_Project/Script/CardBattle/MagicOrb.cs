using UnityEngine;

// A spell from a wand: a glowing ball that flickers as it flies straight at its target, following it if it moves,
// shedding sparkles, and bursts in a shower of sparks where it lands. The damage is the caster's, magic when the
// caster's is. If the target is gone by then it bursts where the target last was, harming nobody. It then rests for the next
// one cast.
public class MagicOrb : MonoBehaviour
{
    const float AimHeight = 0.4f;
    const float CoreSize = 0.14f;
    const float HaloSize = 0.26f;
    const float Flicker = 0.35f;        // how far the halo's size jumps about, as a share of it
    const float SparkleEvery = 0.04f;
    static readonly Color Core = new Color(1f, 0.95f, 1f);
    static readonly Color Halo = new Color(0.72f, 0.4f, 1f);
    static readonly Color HaloBright = new Color(0.95f, 0.6f, 1f);
    static readonly Color SparkBlue = new Color(0.55f, 0.75f, 1f);

    static readonly LoosePool<MagicOrb> Pool = new LoosePool<MagicOrb>("MagicOrb");

    IDamageable _target;
    Vector3 _lastSeen;
    float _speed, _sparkle;
    Blow _damage;
    object _source;
    Transform _halo;
    Renderer _haloPaint;
    TrailRenderer _trail;

    public static void Launch(Vector3 from, IDamageable target, float speed, Blow damage, object source)
    {
        var orb = Pool.Take(out bool fresh);
        orb.transform.position = from;
        if (fresh) orb.Build();
        orb._trail.Clear();   // nothing of its last flight
        orb._sparkle = 0f;
        orb._target = target;
        orb._lastSeen = Aim(target);
        orb._speed = speed;
        orb._damage = damage;
        orb._source = source;
    }

    void Build()
    {
        BlockFigure.Cube(transform, Vector3.zero, Vector3.one * CoreSize, Core, shadow: false);
        _haloPaint = BlockFigure.Cube(transform, Vector3.zero, Vector3.one * HaloSize, Halo, shadow: false);
        _halo = _haloPaint.transform;

        var trail = _trail = gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = BattleVisual.LineMaterial;
        trail.time = 0.2f;
        trail.startWidth = HaloSize * 0.8f;
        trail.endWidth = 0f;
        trail.startColor = new Color(Halo.r, Halo.g, Halo.b, 0.7f);
        trail.endColor = new Color(Halo.r, Halo.g, Halo.b, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Vector3 Aim(IDamageable target) => target.Position + Vector3.up * (AimHeight + Troop.Lift(target));

    void Update()
    {
        float dt = Time.deltaTime;
        bool alive = _target != null && _target.IsAlive;
        if (alive) _lastSeen = Aim(_target);

        // The glow flickers: the halo jumps in size, turns, and flashes brighter now and then.
        _halo.localScale = Vector3.one * (HaloSize * (1f + Random.Range(-Flicker, Flicker)));
        _halo.localRotation = Random.rotation;
        _haloPaint.sharedMaterial = BlockFigure.Material(Random.value < 0.3f ? HaloBright : Halo, false);

        _sparkle -= dt;
        if (_sparkle <= 0f)
        {
            _sparkle = SparkleEvery;
            Spray.Create(0.3f, 1f).Add(transform.position + Random.insideUnitSphere * HaloSize * 0.5f,
                Random.insideUnitSphere * 0.4f, Random.Range(0.03f, 0.05f), Random.value < 0.5f ? HaloBright : SparkBlue);
        }

        transform.position = Vector3.MoveTowards(transform.position, _lastSeen, _speed * dt);
        if ((transform.position - _lastSeen).sqrMagnitude > 1e-4f) return;

        var (target, damage, source) = (_target, _damage, _source);
        _target = null;
        _source = null;
        Burst(transform.position);
        Pool.Rest(this);   // before the hit: whatever that sets off, this one never lands twice
        if (alive) Harm.Deal(target, damage, source);
    }

    static void Burst(Vector3 at)
    {
        var sparks = Spray.Create(0.35f, 1.5f);
        for (int i = 0; i < 14; i++)
        {
            var color = i % 3 == 0 ? Core : i % 3 == 1 ? HaloBright : SparkBlue;
            sparks.Add(at, Random.onUnitSphere * Random.Range(1.5f, 3f), Random.Range(0.05f, 0.09f), color);
        }
    }
}
