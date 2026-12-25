using UnityEngine;

// A light puff of smoke where something appears: a troop called out of the base or dropped on the deck, a defender
// put up on a hut, a card dropped into a slot. A handful of soft grey blocks thrown out low round the spot, drifting
// up and shrinking away; no texture, a few cubes for a moment, cheap enough to go off on every card played.
public static class SpawnSmoke
{
    const float Life = 0.55f;
    const float Rise = -1.6f;        // the spray's gravity: less than none, so the puffs drift up
    const int Puffs = 8;
    const float Spread = 0.9f;       // how fast the puffs go out sideways, world units a second
    const float Lift = 0.5f;         // and up
    const float MinSize = 0.12f, MaxSize = 0.2f;
    const float Above = 0.1f;        // over the spot, so the first frame is not half under the floor

    static readonly Color Light = new Color(0.86f, 0.86f, 0.83f);
    static readonly Color Shade = new Color(0.7f, 0.71f, 0.7f);

    static readonly Color Dusk = new Color(0.42f, 0.3f, 0.56f), Night = new Color(0.25f, 0.17f, 0.36f);

    // Thick smoke that swallows a body that tall and hangs there a while: for one who vanishes in it or comes out of it.
    public static void Cloud(Vector3 at, float tall)
    {
        const int rings = 3, round = 7;
        var smoke = Spray.Create(0.75f, -0.35f);
        for (int ring = 0; ring < rings; ring++)
            for (int i = 0; i < round; i++)
            {
                float a = (i + 0.5f * ring + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / round;
                Vector3 way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float wide = 1f - 0.25f * ring;
                smoke.Add(at + (way * (0.2f * wide) + Vector3.up * (0.14f + 0.3f * ring)) * tall,
                    (way * (Random.Range(0.2f, 0.36f) * wide) + Vector3.up * Random.Range(0.05f, 0.25f)) * tall,
                    Random.Range(0.24f, 0.35f) * tall, (i + ring) % 3 == 0 ? Light : (i + ring) % 3 == 1 ? Dusk : Night, tumble: false);
            }
    }

    // The same left hanging along a way just gone in a flash.
    public static void Trail(Vector3 from, Vector3 to, float tall)
    {
        var smoke = Spray.Create(0.5f, -0.3f);
        int puffs = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / (0.22f * tall)));
        for (int i = 0; i < puffs; i++)
            for (int high = 0; high < 2; high++)
                smoke.Add(Vector3.Lerp(from, to, (i + Random.value) / puffs) + (Random.insideUnitSphere * 0.12f + Vector3.up * (0.22f + 0.36f * high)) * tall,
                    Vector3.up * (Random.Range(0.05f, 0.2f) * tall), Random.Range(0.14f, 0.23f) * tall, (i + high) % 2 == 0 ? Dusk : Night, tumble: false);
    }

    // scale: bigger for something bigger than one troop; 1 for a troop.
    public static void At(Vector3 at, float scale = 1f)
    {
        var smoke = Spray.Create(Life, Rise);
        for (int i = 0; i < Puffs; i++)
        {
            // Out round the spot, evenly with a little jitter, so the puff reads as a ring and not a clump.
            float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / Puffs;
            Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 velocity = out_ * (Spread * Random.Range(0.6f, 1f)) + Vector3.up * (Lift * Random.Range(0.5f, 1f));
            smoke.Add(at + Vector3.up * Above * scale + out_ * 0.1f * scale, velocity * scale,
                Random.Range(MinSize, MaxSize) * scale, i % 2 == 0 ? Light : Shade, tumble: false);   // smoke drifts, it does not spin
        }
    }
}
