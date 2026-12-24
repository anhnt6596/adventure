using UnityEngine;
using static DogParts;

// The reaper of the fields: dungarees, a kerchief, a straw to chew on, and one scythe taller than he is. He mows all
// before him in one sweep (TroopStats.sweep); for his skill he goes round and round with it (Troop.Whirl).
sealed class ReaperDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.85f, 0.62f, 0.32f), Denim = new Color(0.05f, 0.15f, 0.36f), Shirt = new Color(0.86f, 0.78f, 0.62f);
    static readonly Color Kerchief = new Color(0.07f, 0.36f, 0.1f), Shaft = new Color(0.4f, 0.2f, 0.07f), Collar = new Color(0.035f, 0.035f, 0.05f);
    static readonly Color Steel = new Color(0.68f, 0.74f, 0.8f), Slash = new Color(0.95f, 0.98f, 1f), Chaff = new Color(0.75f, 0.9f, 0.6f);
    const float Reach = 1.35f;          // how far out the cuts are drawn, in body heights
    const int Turns = 5, Cuts = 10;

    public static void Build(BlockFigure f) => new ReaperDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Denim, feet: Leather, torso: Shirt, sleeves: Shirt, paws: Fur, girth: 1.3f, stature: 0.95f, paw: 1.2f);
        B(f, f.Torso, 0f, 0.06f, 0f, 0.49f, 0.15f, 0.36f, Denim);
        B(f, f.Torso, 0f, 0.17f, 0.165f, 0.29f, 0.16f, 0.03f, Denim);
        foreach (int s in Sides)
        {
            B(f, f.Torso, s * 0.14f, 0.21f, 0f, 0.055f, 0.25f, 0.362f, Denim);
            B(f, f.Torso, s * 0.115f, 0.225f, 0.185f, 0.045f, 0.045f, 0.02f, Brass);
        }
        Tail(f, Fur, White);
        var head = Head(f, Fur);
        foreach (int s in Sides) { Eye(f, head, s, 0.17f); Floppy(f, head, s, Leather, 0.2f); }
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.12f, 0.12f, White);
        B(f, head, 0f, 0.12f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        B(f, head, 0.1f, 0.03f, 0.37f, 0.02f, 0.02f, 0.2f, Brass, ry: 24f);   // the straw
        // The kerchief, green with white checks, knotted behind.
        B(f, head, 0f, 0.31f, 0f, 0.5f, 0.12f, 0.42f, Kerchief);
        B(f, head, 0f, 0.385f, -0.01f, 0.42f, 0.05f, 0.35f, Kerchief);
        for (int i = -2; i <= 2; i++) B(f, head, i * 0.1f, i % 2 == 0 ? 0.335f : 0.285f, 0.21f, 0.05f, 0.05f, 0.012f, White);
        foreach (int s in Sides) B(f, head, s * 0.07f, 0.24f, -0.25f, 0.09f, 0.16f, 0.04f, Kerchief, rz: s * 26f);

        B(f, f.Grip, 0f, -0.2f, 0f, 0.05f, 0.94f, 0.05f, Shaft);
        B(f, f.Grip, 0f, -0.63f, 0f, 0.075f, 0.09f, 0.075f, Collar);
        (float x, float y, float l, float h, float turn)[] blade = { (-0.09f, -0.645f, 0.2f, 0.12f, 6f), (-0.255f, -0.615f, 0.19f, 0.1f, -12f), (-0.4f, -0.56f, 0.16f, 0.075f, -28f), (-0.51f, -0.49f, 0.12f, 0.042f, -40f) };
        float thick = 0.034f;
        foreach (var (x, y, l, h, turn) in blade) { B(f, f.Grip, x, y, 0f, l, h, thick, Steel, rz: turn); thick -= 0.004f; }

        // The scythe stands beside him, its blade ahead over his shoulder.
        Rest = new Key { R = V(-30f, 0f, 24f), Held = V(-180f, 90f), L = V(-12f, 0f, -16f), Torso = V(6f) };
        Stride = Rest with { Held = V(-196f, 90f), L = V(0f, 0f, -16f), Torso = V(10f) };
        ArmSwing = 16f;
        var open = Rest with { R = V(-84f, 78f), L = V(-84f, -78f), Held = V(-90f, 82f), Torso = V(-8f), LegL = -18f, LegR = 18f };
        var shut = Rest with { R = V(-84f, -6f), L = V(-72f, 6f), Held = V(-92f, -20f), Torso = V(16f), At = V(0f, 0f, 0.1f), LegL = -30f, LegR = 30f };
        Attack = new Move(0.95f, new[] { open with { T = 0.35f }, shut with { T = 0.45f, Snap = true }, shut with { T = 0.65f } },
            (0.43f, () => SlashArc.Show(World(0f, 0.55f, 0.1f), F.transform.rotation, Reach * Tall, 170f, Slash, 0.06f)));

        const float start = 0.45f, end = 1.85f, round = -360f * Turns;
        var spin = Rest with { R = V(-88f, 90f), L = V(-88f, -90f), Held = V(-90f, 90f), Torso = V(8f), Low = 0.06f, LegL = -8f, LegR = 8f };
        var beats = new (float, System.Action)[Cuts];
        for (int i = 0; i < Cuts; i++)
        {
            bool ring = i % 5 == 0;
            beats[i] = (start + 0.1f + i * 0.13f, () => Cut(ring));
        }
        // It ends as many whole turns round, which is how he stood.
        Skill = new Move(end + 0.6f, new[]
        {
            spin with { T = 0.35f, Yaw = 50f, Torso = V(4f, 20f) }, spin with { T = start, Yaw = 20f, Snap = true },
            spin with { T = end, Yaw = 20f + round }, spin with { T = end + 0.25f, Yaw = round }, Rest with { T = end + 0.6f, Yaw = round },
        }, beats);
    }

    void Cut(bool ring)
    {
        SlashArc.Show(World(0f, 0.5f, 0f), Quaternion.Euler(0f, F.Body.eulerAngles.y + 90f, 0f), Reach * Tall, 110f, Slash, 0.05f, 0.2f);
        if (ring) BossFx.Ring(F.transform.position + Vector3.up * 0.02f, Reach * Tall, Chaff);
    }
}
