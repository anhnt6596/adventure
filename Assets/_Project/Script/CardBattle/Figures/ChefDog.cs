using System.Collections.Generic;
using UnityEngine;
using static DogParts;

// The chef: a stout dog with a moustache under a tall hat, a cleaver in each paw. He chops with one, then the other; for
// his skill he goes at it eight times over and brings both down at the end, food flying out as he chops (Troop.Serve).
sealed class ChefDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.62f, 0.27f, 0.07f), Cloth = new Color(0.95f, 0.94f, 0.9f), Shade = new Color(0.72f, 0.74f, 0.78f);
    static readonly Color Trousers = new Color(0.1f, 0.12f, 0.17f), Steel = new Color(0.68f, 0.74f, 0.8f), Slash = new Color(0.95f, 0.98f, 1f);
    const int Chops = 8;

    public static void Build(BlockFigure f) => new ChefDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Trousers, feet: Black, torso: Cloth, sleeves: Cloth, paws: Fur, girth: 1.1f, stature: 0.85f, paw: 1.3f);
        B(f, f.Torso, 0f, f.Neck - 0.03f, 0f, 0.43f, 0.08f, 0.33f, Red);
        B(f, f.Torso, 0f, 0.02f, 0f, 0.42f, 0.09f, 0.31f, Cloth);   // the apron, below the jacket
        foreach (int s in Sides) B(f, f.Torso, s * 0.07f, 0.2f, 0.146f, 0.035f, 0.035f, 0.02f, Black);
        Tail(f, Fur, Fur);
        var head = Head(f, Fur);
        foreach (int s in Sides)
        {
            Eye(f, head, s, 0.17f);
            Floppy(f, head, s, Leather, 0.22f);
            B(f, head, s * 0.115f, 0.25f, 0.21f, 0.12f, 0.04f, 0.03f, Leather, rz: s * 14f);
        }
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.12f, 0.12f, Cream);
        B(f, head, 0f, 0.12f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        foreach (int s in Sides) B(f, head, s * 0.09f, 0.075f, 0.32f, 0.14f, 0.045f, 0.04f, Black, rz: -s * 14f);   // a moustache
        B(f, head, 0f, 0.36f, 0f, 0.47f, 0.13f, 0.41f, Cloth);
        B(f, head, 0f, 0.49f, 0f, 0.39f, 0.16f, 0.34f, Shade);
        B(f, head, 0f, 0.63f, 0f, 0.54f, 0.17f, 0.48f, Cloth);
        B(f, head, 0.02f, 0.73f, -0.01f, 0.4f, 0.07f, 0.35f, Cloth);
        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, 0.005f, 0f, 0.05f, 0.16f, 0.05f, Leather);
            B(f, paw, 0f, -0.2f, 0.05f, 0.03f, 0.25f, 0.19f, Steel);
            B(f, paw, 0f, -0.2f, 0.15f, 0.016f, 0.245f, 0.03f, White);
        }

        Rest = new Key { R = V(-52f, 18f), L = V(-62f, -14f), Held = V(-118f, -18f), HeldL = V(-108f, 16f), Torso = V(12f), Head = V(-10f), Low = 0.05f };
        Stride = new Key { R = V(38f, 0f, 16f), L = V(38f, 0f, -16f), Held = V(70f, 12f), HeldL = V(70f, -12f), Torso = V(22f), Head = V(-16f) };
        ArmSwing = 14f;
        var right = Rest with { R = V(-88f, -10f), Held = V(-90f, -4f), L = V(20f, 0f, -24f), HeldL = V(-70f, -10f), Torso = V(14f, -28f), Head = V(-8f, 26f), At = V(0f, 0f, 0.13f), LegL = 20f, LegR = -30f, Snap = true };
        var left = Rest with { L = V(-88f, 10f), HeldL = V(-90f, 4f), R = V(20f, 0f, 24f), Held = V(-70f, 10f), Torso = V(14f, 28f), Head = V(-8f, -26f), At = V(0f, 0f, 0.13f), LegL = -30f, LegR = 20f, Snap = true };
        Attack = new Move(0.6f, new[]
        {
            left with { T = 0.1f, At = V(0f, 0f, -0.04f), Snap = false }, right with { T = 0.18f }, right with { T = 0.24f },
            left with { T = 0.38f }, left with { T = 0.44f },
        }, (0.17f, null), (0.37f, null));

        var keys = new List<Key> { Rest with { T = 0.35f, Low = 0.11f, At = V(0f, 0f, -0.1f), R = V(40f, 0f, 20f), L = V(40f, 0f, -20f), Held = V(-80f), HeldL = V(-80f) } };
        var beats = new List<(float, System.Action)>();
        for (int i = 0; i < Chops; i++)
        {
            float t = 0.45f + i * 0.09f;
            keys.Add((i % 2 == 0 ? right : left) with { T = t });
            beats.Add((t, Streak));
        }
        keys.Add(Rest with { T = 1.32f, Torso = V(-12f), R = V(-140f, 10f), L = V(-140f, -10f), Held = V(-190f), HeldL = V(-190f), At = V(0f, 0.08f, 0.05f) });
        var both = Rest with { T = 1.42f, Torso = V(28f), R = V(-74f, -8f), L = V(-74f, 8f), Held = V(-72f, -8f), HeldL = V(-72f, 8f), At = V(0f, 0f, 0.16f), Snap = true };
        keys.Add(both);
        keys.Add(both with { T = 1.62f, Snap = false });
        beats.Add((1.41f, Burst));
        Skill = new Move(1.95f, keys.ToArray(), beats.ToArray());
    }

    void Streak()
    {
        Vector3 at = World(0f, 0.55f, 0.5f) + Random.insideUnitSphere * 0.1f;
        BossFx.Beam(at, at + F.transform.forward * 0.3f, 0.02f, Slash, 0.12f);
    }

    void Burst()
    {
        Vector3 at = World(0f, 0.5f, 0.75f);
        var bits = Spray.Create(0.25f, 0f);
        for (int i = 0; i < 8; i++) bits.Add(at, Random.onUnitSphere * Random.Range(0.8f, 1.6f), Random.Range(0.03f, 0.06f), Slash);
    }
}
