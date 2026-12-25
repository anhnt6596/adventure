using UnityEngine;

// The flash of a blow or a shot landing: a quick burst of sparks on the side of the body it hit, toward whoever
// hit it, on every hit that does damage, the killing one too.
public static class HitSpark
{
    const float Life = 0.3f;
    static readonly Color Spark = new Color(1f, 0.95f, 0.7f);
    static readonly Color SparkHot = new Color(1f, 0.75f, 0.3f);

    // height: where on the body, above its feet, a hit lands.
    public static void Watch(Damageable body, float height)
    {
        body.Damaged += source => Show(body, source, height);
        body.Died += source => Show(body, source, height);
    }

    // A heavy blow's: a bigger burst thrown out all round.
    public static void Heavy(Vector3 at)
    {
        var sparks = Spray.Create(0.35f, 4f);
        for (int i = 0; i < 16; i++)
        {
            Vector3 dir = (Random.onUnitSphere + Vector3.up * 0.5f).normalized;
            sparks.Add(at, dir * Random.Range(1.8f, 3.4f), Random.Range(0.06f, 0.11f), i % 2 == 0 ? Spark : SparkHot);
        }
    }

    // A critical blow's: a flash of light and big gold sparks, whoever strikes it and with whatever.
    static readonly Color Flash = new Color(1f, 0.98f, 0.85f), Gold = new Color(1f, 0.72f, 0.08f), Ember = new Color(1f, 0.38f, 0.08f);
    const float Middle = 0.3f;   // of the body, over its feet
    public static void Critical(IDamageable target)
    {
        Vector3 at = target.Position + Vector3.up * (Middle + Troop.Lift(target));
        Spray.Create(0.16f, 0f).Add(at, Vector3.zero, 0.42f, Flash);
        var sparks = Spray.Create(0.45f, 5f);
        for (int i = 0; i < 18; i++)
        {
            Vector3 dir = (Random.onUnitSphere + Vector3.up * 0.6f).normalized;
            sparks.Add(at, dir * Random.Range(2.2f, 4f), Random.Range(0.09f, 0.16f), i % 3 == 0 ? Ember : Gold);
        }
    }

    // Health given back: green bits rising off the body.
    static readonly Color Mend = new Color(0.3f, 1f, 0.35f), MendPale = new Color(0.75f, 1f, 0.7f);
    public static void Healed(Vector3 feet, float height)
    {
        var bits = Spray.Create(0.6f, -1.5f);
        for (int i = 0; i < 7; i++)
        {
            Vector3 round = Quaternion.Euler(0f, 360f * i / 7f, 0f) * Vector3.forward;
            bits.Add(feet + round * (height * 0.4f) + Vector3.up * (height * Random.Range(0.2f, 0.7f)), Vector3.up * Random.Range(0.4f, 0.9f),
                Random.Range(0.05f, 0.09f), i % 2 == 0 ? Mend : MendPale, tumble: false);
        }
    }

    static void Show(Damageable body, object source, float height)
    {
        if (body == null) return;
        Vector3 centre = body.transform.position;
        Vector3 toward = source is Component c && c != null ? c.transform.position - centre : Vector3.zero;
        toward.y = 0f;
        toward = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.zero;
        Vector3 at = centre + toward * body.HitRadius + Vector3.up * height;

        var sparks = Spray.Create(Life, 3f);
        for (int i = 0; i < 9; i++)
        {
            Vector3 dir = (Random.insideUnitSphere + toward * 0.8f + Vector3.up * 0.4f).normalized;
            sparks.Add(at, dir * Random.Range(1.2f, 2.2f), Random.Range(0.06f, 0.11f), i % 2 == 0 ? Spark : SparkHot);
        }
    }
}
