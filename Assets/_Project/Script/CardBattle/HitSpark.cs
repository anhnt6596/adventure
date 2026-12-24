using UnityEngine;

// The flash of a blow or a shot landing: a quick burst of sparks on the side of the body it hit, toward whoever
// hit it, on every hit that does damage, the killing one too.
public static class HitSpark
{
    const float Life = 0.22f;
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
        var sparks = Spray.Create(Life * 1.6f, 4f);
        for (int i = 0; i < 16; i++)
        {
            Vector3 dir = (Random.onUnitSphere + Vector3.up * 0.5f).normalized;
            sparks.Add(at, dir * Random.Range(1.8f, 3.4f), Random.Range(0.06f, 0.11f), i % 2 == 0 ? Spark : SparkHot);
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
        for (int i = 0; i < 7; i++)
        {
            Vector3 dir = (Random.insideUnitSphere + toward * 0.8f + Vector3.up * 0.4f).normalized;
            sparks.Add(at, dir * Random.Range(1.2f, 2.2f), Random.Range(0.04f, 0.07f), i % 2 == 0 ? Spark : SparkHot);
        }
    }
}
