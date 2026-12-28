using UnityEngine;

// How poison shows on whoever has it, the same on every troop (Poison) and on the troop page's dummy: its colours cast
// over to the venom's, and green bubbles rising off it at each bite.
public static class PoisonLook
{
    public static readonly Color Venom = new Color(0.3f, 1f, 0.08f), VenomDark = new Color(0.08f, 0.5f, 0.03f);
    public const float Cast = 0.45f;   // how far its colours go over to the venom's

    // A bite's bubbles round a body standing at feet, height tall, in the world.
    public static void Bubbles(Vector3 feet, float height)
    {
        var bits = Spray.Create(0.7f, -1.2f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 off = Random.insideUnitSphere * (height * 0.3f);
            off.y = height * Random.Range(0.3f, 0.9f);
            bits.Add(feet + off, Vector3.up * Random.Range(0.3f, 0.7f), Random.Range(0.06f, 0.1f), i == 1 ? VenomDark : Venom, tumble: false);
        }
    }
}
