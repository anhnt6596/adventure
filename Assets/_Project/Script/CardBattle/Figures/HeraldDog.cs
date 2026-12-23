using UnityEngine;
using static DogParts;

// The king's herald: a young spaniel of the royal breed in the king's blue tabard and a white ruff, a plume in his
// cap, a bugle at his hip, carrying the king's sealed order upright before him. Ears and plume stream as he runs.
public static class HeraldDog
{
    public static void Build(BlockFigure f)
    {
        Color chestnut = new Color(0.42f, 0.11f, 0.03f), royal = new Color(0.02f, 0.09f, 0.45f), gold = new Color(1f, 0.6f, 0.08f);
        Color blush = new Color(0.95f, 0.42f, 0.4f);
        f.Frame(legs: White, feet: Leather, torso: royal, sleeves: royal, paws: White);
        foreach (var leg in new[] { f.LegL, f.LegR }) B(f, leg, 0f, -0.215f, 0.112f, 0.06f, 0.035f, 0.012f, gold);
        B(f, f.Torso, 0f, 0.12f, 0f, 0.345f, 0.38f, 0.29f, gold);
        B(f, f.Torso, 0f, 0.135f, 0f, 0.28f, 0.37f, 0.304f, royal);
        B(f, f.Torso, 0f, 0.06f, 0f, 0.372f, 0.035f, 0.316f, Leather);
        // The king's badge: a crown over a bone.
        B(f, f.Torso, 0f, 0.2f, 0.156f, 0.13f, 0.034f, 0.012f, gold);
        for (int i = -1; i <= 1; i++) B(f, f.Torso, i * 0.056f, 0.228f, 0.1565f, 0.034f, 0.034f, 0.011f, gold, rz: 45f);
        B(f, f.Torso, 0f, 0.252f, 0.156f, 0.03f, 0.03f, 0.024f, Red, rz: 45f);
        B(f, f.Torso, 0f, 0.225f, 0.155f, 0.1f, 0.03f, 0.0115f, gold);
        B(f, f.Torso, 0f, 0.14f, 0.156f, 0.1f, 0.024f, 0.01f, White);
        foreach (int s in Sides) foreach (int k in Sides) B(f, f.Torso, s * 0.055f, 0.14f + k * 0.015f, 0.157f, 0.03f, 0.028f, 0.012f, White);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -0.02f, 0f, 0.15f, 0.12f, 0.17f, Red);
            B(f, arm, 0f, -0.085f, 0f, 0.162f, 0.02f, 0.182f, gold);
            B(f, arm, 0f, -0.17f, 0f, 0.125f, 0.03f, 0.145f, gold);
        }
        B(f, f.Torso, 0f, f.Neck - 0.02f, 0.01f, 0.5f, 0.05f, 0.42f, White);
        B(f, f.Torso, 0f, f.Neck - 0.026f, 0.01f, 0.38f, 0.042f, 0.38f, White, ry: 45f);

        var bugle = f.Pivot("Bugle", f.Torso, new Vector3(-0.21f, 0.03f, 0.02f), new Vector3(24f, 0f, 0f));
        B(f, bugle, 0f, 0f, 0f, 0.035f, 0.035f, 0.24f, gold);
        B(f, bugle, 0f, 0f, 0.13f, 0.07f, 0.07f, 0.04f, gold);
        B(f, bugle, 0f, 0f, 0.16f, 0.105f, 0.105f, 0.025f, gold);
        B(f, bugle, 0f, -0.045f, 0f, 0.03f, 0.03f, 0.13f, Brass);
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -0.15f), new Vector3(35f, 0f, 0f));
        B(f, f.Tail, 0f, 0f, -0.08f, 0.06f, 0.06f, 0.16f, White);
        B(f, f.Tail, 0f, -0.02f, -0.19f, 0.08f, 0.11f, 0.1f, chestnut);

        var head = Head(f, White);
        Calling(f, head, White);
        var ears = new Transform[2];
        foreach (int s in Sides)
        {
            B(f, head, s * 0.1575f, 0.24f, 0.01f, 0.155f, 0.252f, 0.392f, chestnut);
            Eye(f, head, s, 0.21f, 0.085f, 0.105f);
            B(f, head, s * 0.12f, 0.293f, 0.211f, 0.07f, 0.022f, 0.014f, Black, rz: s * -10f);
            B(f, head, s * 0.18f, 0.09f, 0.203f, 0.06f, 0.035f, 0.01f, blush);
            var ear = ears[(s + 1) / 2] = f.Pivot("Ear", head, new Vector3(s * 0.255f, 0.31f, -0.02f));
            B(f, ear, 0f, -0.12f, 0f, 0.07f, 0.26f, 0.16f, chestnut);
            B(f, ear, s * 0.006f, -0.27f, 0f, 0.1f, 0.13f, 0.198f, chestnut);
        }
        var cap = f.Pivot("Cap", head, new Vector3(0f, 0.365f, 0f), new Vector3(0f, 0f, -7f));
        B(f, cap, 0f, 0.02f, 0f, 0.4f, 0.045f, 0.382f, gold);
        B(f, cap, 0f, 0.075f, -0.005f, 0.47f, 0.075f, 0.42f, royal);
        B(f, cap, 0f, 0.125f, -0.01f, 0.32f, 0.04f, 0.28f, royal);
        B(f, cap, -0.16f, 0.06f, 0.21f, 0.06f, 0.06f, 0.02f, gold, rz: 45f);
        var plume = f.Pivot("Plume", cap, new Vector3(-0.2f, 0.09f, 0.12f));
        B(f, plume, 0f, 0.08f, -0.02f, 0.05f, 0.17f, 0.1f, Red, rx: -20f);
        B(f, plume, 0f, 0.17f, -0.12f, 0.052f, 0.1f, 0.2f, Red, rx: 14f);
        B(f, plume, 0f, 0.13f, -0.26f, 0.045f, 0.075f, 0.16f, Red, rx: -22f);
        B(f, plume, 0f, 0.07f, -0.36f, 0.035f, 0.05f, 0.1f, White, rx: -38f);

        // The king's order, rolled, its red seal hanging on a ribbon.
        B(f, f.Grip, 0f, 0.04f, 0f, 0.085f, 0.36f, 0.085f, Paper);
        foreach (int k in Sides) B(f, f.Grip, 0f, 0.04f + k * 0.185f, 0f, 0.1f, 0.03f, 0.1f, gold);
        B(f, f.Grip, 0f, 0.1f, 0f, 0.094f, 0.035f, 0.094f, Red);
        B(f, f.Grip, 0f, 0.07f, 0.05f, 0.03f, 0.08f, 0.014f, RedDark);
        B(f, f.Grip, 0f, 0.1f, 0.06f, 0.075f, 0.075f, 0.022f, Red, rz: 45f);
        B(f, f.Grip, 0f, 0.1f, 0.06f, 0.072f, 0.072f, 0.026f, Red);

        float run = 0f;
        f.Posing = fig =>
        {
            float t = Time.time;
            run = Mathf.MoveTowards(run, fig.Moving.sqrMagnitude > 0.01f ? 1f : 0f, Time.deltaTime * 5f);
            const float raised = -72f;
            fig.ArmR.localRotation = Quaternion.Euler(raised + Mathf.Sin(t * 12f) * 6f * run, -14f, 0f);
            fig.Grip.localRotation = Quaternion.Euler(-raised, 0f, 8f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                ears[i].localRotation = Quaternion.Euler(run * (48f + Mathf.Sin(t * 12f + i) * 12f), 0f, side * (8f + run * 10f));
            }
            plume.localRotation = Quaternion.Euler(run * -16f + Mathf.Sin(t * (2f + run * 8f)) * (3f + run * 5f), 0f, 0f);
        };
    }
}
