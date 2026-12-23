using UnityEngine;
using static DogParts;

// A navigator to change to, the lady on her holidays: a white poodle, all pompoms, in dark glasses, pearls and a frilled
// red dress, under a parasol that hides the whole sky.
public static class LadyDog
{
    public static void Build(BlockFigure f)
    {
        Color wool = new Color(0.95f, 0.88f, 0.86f), skin = new Color(0.86f, 0.66f, 0.62f), rose = new Color(0.9f, 0.1f, 0.2f);
        Color blush = new Color(0.95f, 0.35f, 0.42f), pearl = new Color(1f, 0.93f, 0.84f);
        f.Frame(legs: skin, feet: rose, torso: rose, sleeves: skin, paws: wool, girth: 0.88f);
        foreach (var leg in new[] { f.LegL, f.LegR }) B(f, leg, 0f, -0.15f, 0f, 0.165f, 0.1f, 0.19f, wool);
        B(f, f.Torso, 0f, 0.075f, 0f, 0.38f, 0.1f, 0.3f, rose);
        B(f, f.Torso, 0f, 0.01f, 0f, 0.46f, 0.07f, 0.38f, rose);
        B(f, f.Torso, 0f, -0.028f, 0f, 0.475f, 0.03f, 0.395f, White);
        foreach (int s in Sides) foreach (int k in new[] { 0, 1 }) B(f, f.Torso, s * (0.06f + k * 0.08f), 0.006f + k * 0.01f, 0.19f, 0.032f, 0.032f, 0.012f, White);
        for (int i = -3; i <= 3; i++) B(f, f.Torso, i * 0.045f, f.Neck - 0.075f + Mathf.Abs(i) * 0.014f, 0.128f, 0.036f, 0.036f, 0.036f, pearl);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.15f, 0f, 0.15f, 0.09f, 0.16f, wool);
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.12f, -0.14f), new Vector3(35f, 0f, 0f));
        B(f, f.Tail, 0f, 0f, -0.09f, 0.04f, 0.04f, 0.18f, skin);
        B(f, f.Tail, 0f, 0f, -0.22f, 0.14f, 0.14f, 0.13f, wool);

        var head = Head(f, wool);
        B(f, head, 0f, 0.095f, 0.265f, 0.15f, 0.1f, 0.15f, skin);
        B(f, head, 0f, 0.135f, 0.345f, 0.065f, 0.045f, 0.03f, Black);
        B(f, head, 0f, 0.066f, 0.343f, 0.075f, 0.026f, 0.014f, rose);
        // Her wool, piled up high, a bow in it.
        B(f, head, 0f, 0.42f, -0.01f, 0.4f, 0.16f, 0.34f, wool);
        B(f, head, 0f, 0.53f, -0.02f, 0.28f, 0.1f, 0.25f, wool);
        B(f, head, 0f, 0.4f, 0.17f, 0.05f, 0.05f, 0.05f, blush);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.07f, 0.405f, 0.17f, 0.09f, 0.085f, 0.035f, rose, rz: s * 16f);
            B(f, head, s * 0.115f, 0.215f, 0.215f, 0.185f, 0.13f, 0.03f, rose);
            B(f, head, s * 0.115f, 0.21f, 0.23f, 0.145f, 0.09f, 0.014f, Black);
            B(f, head, s * 0.115f - 0.035f, 0.232f, 0.237f, 0.045f, 0.018f, 0.01f, Shine, rz: 35f);
            B(f, head, s * 0.215f, 0.285f, 0.215f, 0.07f, 0.04f, 0.026f, rose, rz: s * 35f);
            B(f, head, s * 0.165f, 0.105f, 0.203f, 0.065f, 0.035f, 0.01f, blush);
            var ear = f.Pivot("Ear", head, new Vector3(s * 0.25f, 0.29f, -0.01f), new Vector3(0f, 0f, s * 10f));
            B(f, ear, 0f, -0.06f, 0f, 0.1f, 0.16f, 0.17f, wool);
            B(f, ear, s * 0.015f, -0.19f, 0f, 0.15f, 0.17f, 0.22f, wool);
        }
        B(f, head, 0f, 0.225f, 0.216f, 0.06f, 0.025f, 0.02f, rose);

        // The parasol, its pole in her right paw: two tiers of eight panels, red and white by turns.
        var parasol = f.Pivot("Parasol", f.Torso, new Vector3(0.3f, 0.2f, 0.17f), new Vector3(0f, 0f, 9f));
        B(f, parasol, 0f, 0.38f, 0f, 0.03f, 1.12f, 0.03f, Leather);
        B(f, parasol, 0f, -0.2f, 0f, 0.05f, 0.06f, 0.05f, Brass);
        for (int i = 0; i < 8; i++)
        {
            var turn = f.Pivot("Panel", parasol, new Vector3(0f, 0.98f, 0f), new Vector3(0f, i * 45f, 0f));
            float up = i % 2 * 0.006f;
            Color c = i % 2 == 0 ? rose : White;
            B(f, turn, 0f, -0.045f + up, 0.27f, 0.3f, 0.026f, 0.32f, c, rx: 16f);
            B(f, turn, 0f, -0.115f + up, 0.42f, 0.35f, 0.07f, 0.022f, c, rx: 8f);
        }
        B(f, parasol, 0f, 0.985f, 0f, 0.3f, 0.05f, 0.3f, rose);
        B(f, parasol, 0f, 1.03f, 0f, 0.05f, 0.07f, 0.05f, Brass);
        f.Posing = fig =>
        {
            fig.ArmR.localRotation = Quaternion.Euler(-78f, 14f, 0f);
            fig.ArmL.localRotation = Quaternion.Euler(-20f, 0f, -34f);
            parasol.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.785f) * 40f, 9f);
        };
    }
}
