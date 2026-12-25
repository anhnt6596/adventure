using UnityEngine;
using static DogParts;

// The swordsman nobody has beaten: old, thin and tall, one eye scarred shut, a torn red scarf blowing. He stands half
// turned away with his wooden sword behind him, and cuts twice in one go: across, then down.
sealed class SwordDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.33f, 0.34f, 0.37f), Robe = new Color(0.8f, 0.77f, 0.68f), Dark = new Color(0.07f, 0.07f, 0.085f);
    static readonly Color Scarf = new Color(0.62f, 0.02f, 0.02f), Beard = new Color(0.92f, 0.92f, 0.9f), Wood = new Color(0.4f, 0.17f, 0.05f);
    static readonly Color Scar = new Color(0.75f, 0.28f, 0.24f), Slash = new Color(0.95f, 0.98f, 1f);

    readonly Transform[] _scarf = new Transform[4];

    public static void Build(BlockFigure f) => new SwordDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Dark, feet: Dark, torso: Robe, sleeves: Robe, paws: Fur, girth: 0.8f, stature: 1.35f);
        B(f, f.Torso, 0f, -0.05f, 0f, 0.36f, 0.24f, 0.28f, Robe);
        B(f, f.Torso, 0f, 0.09f, 0f, 0.31f, 0.07f, 0.235f, Dark);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.17f, 0f, 0.165f, 0.14f, 0.18f, Robe);   // wide sleeves
        Tail(f, Fur, Beard);
        var head = Head(f, Fur);
        foreach (int s in Sides) Floppy(f, head, s, Dark, 0.26f);
        B(f, head, 0f, 0.42f, -0.06f, 0.15f, 0.14f, 0.15f, Beard);   // the topknot
        B(f, head, 0f, 0.37f, -0.06f, 0.18f, 0.04f, 0.18f, Scarf);
        B(f, head, 0f, 0.1f, 0.24f, 0.2f, 0.1f, 0.1f, Beard);
        B(f, head, 0f, 0.14f, 0.3f, 0.085f, 0.05f, 0.03f, Black);
        B(f, head, 0f, -0.05f, 0.245f, 0.13f, 0.22f, 0.07f, Beard);
        B(f, head, 0f, -0.19f, 0.245f, 0.07f, 0.1f, 0.05f, Beard);
        foreach (int s in Sides) B(f, head, s * 0.13f, 0.265f, 0.215f, 0.17f, 0.045f, 0.05f, Beard, rz: s * 10f);
        Eye(f, head, 1, 0.195f, 0.075f, 0.075f);
        B(f, head, -0.115f, 0.19f, 0.205f, 0.1f, 0.022f, 0.02f, Black);
        B(f, head, -0.115f, 0.2f, 0.212f, 0.026f, 0.2f, 0.018f, Scar, rz: -14f);

        B(f, f.Torso, 0f, f.Neck - 0.045f, 0f, 0.37f, 0.12f, 0.3f, Scarf);
        Transform on = f.Pivot("Scarf", f.Torso, V(-0.08f, f.Neck - 0.04f, -0.14f));
        for (int i = 0; i < _scarf.Length; i++)
        {
            on = _scarf[i] = f.Pivot("Scarf" + i, on, i == 0 ? Vector3.zero : V(0f, 0f, -0.15f));
            if (i < 3) B(f, on, 0f, 0f, -0.08f, 0.17f - i * 0.012f, 0.03f - i * 0.004f, 0.17f, Scarf);
            else foreach (int s in Sides) B(f, on, s * 0.045f, 0f, -0.06f - s * 0.015f, 0.05f, 0.017f, 0.14f + s * 0.03f, Scarf);
        }
        B(f, f.Grip, 0f, 0f, 0f, 0.055f, 0.2f, 0.055f, Dark);
        B(f, f.Grip, 0f, -0.36f, 0f, 0.036f, 0.54f, 0.062f, Wood);

        Rest = new Key { R = V(24f, 0f, 10f), L = V(38f, 22f), Held = V(38f, 6f), Yaw = 38f, Head = V(0f, -30f) };
        Stride = new Key { R = V(48f, 0f, 14f), L = V(55f, 0f, -14f), Held = V(82f, 4f), Torso = V(16f), Head = V(-12f) };
        ArmSwing = 6f;
        var ready = new Key { R = V(-66f, 62f), Held = V(-95f, 105f), L = V(20f, 0f, -18f), Torso = V(4f, 22f), Head = V(0f, -20f), LegL = -22f, LegR = 22f };
        // One cut across, and one down from over his head.
        Attack = new Move(0.62f, new[]
        {
            ready with { T = 0.14f },
            ready with { T = 0.21f, R = V(-60f, -36f), Held = V(-80f, -66f), Torso = V(10f, -26f), Head = V(0f, 24f), At = V(0f, 0f, 0.12f), LegL = -34f, LegR = 32f, Snap = true },
            ready with { T = 0.33f, R = V(-55f, -38f), Held = V(-74f, -70f), Torso = V(9f, -28f), Head = V(0f, 24f), At = V(0f, 0f, 0.12f), LegL = -34f, LegR = 32f },
        },
        (0.19f, () => SlashArc.Show(World(0f, 0.62f, 0.1f), F.transform.rotation, 0.62f * Tall, 130f, Slash)));
        OtherAttack = new Move(0.62f, new[]
        {
            ready with { T = 0.14f, R = V(-150f, -20f), Held = V(-196f, -14f), Torso = V(-8f, -8f), Head = V(0f, 8f), At = V(0f, 0f, 0.04f) },
            ready with { T = 0.21f, R = V(-58f, 24f), Held = V(-52f, 30f), Torso = V(18f, 16f), Head = V(-6f, -14f), At = V(0f, 0f, 0.16f), LegL = -36f, LegR = 34f, Snap = true },
            ready with { T = 0.33f, R = V(-52f, 26f), Held = V(-46f, 34f), Torso = V(16f, 18f), Head = V(-6f, -14f), At = V(0f, 0f, 0.16f), LegL = -36f, LegR = 34f },
        },
        (0.19f, () => SlashArc.Show(World(0.08f, 0.62f, 0.1f), F.transform.rotation * Quaternion.Euler(0f, 0f, 82f), 0.66f * Tall, 130f, Slash)));
    }

    // The scarf streams level behind him as he runs, and hangs back in the wind as he stands.
    protected override void Also(float lean)
    {
        float t = Time.time, wind = 1f - Walking;
        for (int i = 0; i < _scarf.Length; i++)
            _scarf[i].localRotation = Quaternion.Euler((i == 0 ? -14f * wind + lean : -3f * wind) + Mathf.Sin(t * 5f - i * 1.1f) * (6f + i * 3f),
                (i == 0 ? 16f * wind : 0f) + Mathf.Sin(t * 3.1f - i * 0.9f) * 7f, 0f);
    }
}
