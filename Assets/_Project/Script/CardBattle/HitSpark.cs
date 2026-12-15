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
