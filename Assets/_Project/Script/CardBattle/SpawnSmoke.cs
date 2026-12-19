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
