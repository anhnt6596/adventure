using System;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Draft dogs: the mortar, the swordsman nobody has beaten, and the assassins.

// Old, thin and tall, one eye scarred shut, a torn red scarf blowing: he stands half turned away with his wooden sword
// behind him. His skill is one step through whoever is in the way; the cuts show only once he has lowered the sword.
sealed class SwordDog : Actor
{
    static readonly Color Fur = new Color(0.33f, 0.34f, 0.37f), Robe = new Color(0.8f, 0.77f, 0.68f), Dark = new Color(0.07f, 0.07f, 0.085f);
    static readonly Color Scarf = new Color(0.62f, 0.02f, 0.02f), Beard = new Color(0.92f, 0.92f, 0.9f), Wood = new Color(0.4f, 0.17f, 0.05f);
    static readonly Color Slash = new Color(0.95f, 0.98f, 1f);
    const float Through = 2.7f;   // how far his one step takes him, in the world

    readonly Transform[] _scarf = new Transform[4];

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
        B(f, head, -0.115f, 0.2f, 0.212f, 0.026f, 0.2f, 0.018f, new Color(0.75f, 0.28f, 0.24f), rz: -14f);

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

        Rest = Rest with { R = V(24f, 0f, 10f), L = V(38f, 22f), HR = V(38f, 6f), Yaw = 38f, Head = V(0f, -30f) };
        Stride = Still with { R = V(48f, 0f, 14f), L = V(55f, 0f, -14f), HR = V(82f, 4f), Torso = V(16f), Head = V(-12f) };
        Swing = 6f;
        var ready = Still with { R = V(-66f, 62f), HR = V(-95f, 105f), L = V(20f, 0f, -18f), Torso = V(4f, 22f), Head = V(0f, -20f), LegL = -22f, LegR = 22f };
        Define("Cuts", new[]
        {
            Rest, ready with { T = 0.14f },
            ready with { T = 0.21f, R = V(-60f, -36f), HR = V(-80f, -66f), Torso = V(10f, -26f), Head = V(0f, 24f), At = V(0f, 0f, 0.12f), LegL = -34f, LegR = 32f, Snap = true },
            ready with { T = 0.32f, R = V(-150f, -20f), HR = V(-196f, -14f), Torso = V(-8f, -8f), Head = V(0f, 8f), At = V(0f, 0f, 0.12f) },
            ready with { T = 0.39f, R = V(-58f, 24f), HR = V(-52f, 30f), Torso = V(18f, 16f), Head = V(-6f, -14f), At = V(0f, 0f, 0.16f), LegL = -36f, LegR = 34f, Snap = true },
            ready with { T = 0.5f, R = V(-52f, 26f), HR = V(-46f, 34f), Torso = V(16f, 18f), Head = V(-6f, -14f), At = V(0f, 0f, 0.16f), LegL = -36f, LegR = 34f },
            Rest with { T = 0.78f },
        }, (0.19f, () => { Cut(World(0f, 0.62f, 0.1f), F.transform.rotation, 0.62f * Tall, 130f, Slash); Strike(); }),
           (0.37f, () => { Cut(World(0.08f, 0.62f, 0.1f), F.transform.rotation * Quaternion.Euler(0f, 0f, 82f), 0.66f * Tall, 130f, Slash); Strike(); }));

        var coil = Still with { R = V(-38f, -58f), HR = V(62f, 8f, 0f), L = V(-30f, 10f), Torso = V(24f, -34f), Head = V(-18f, 32f), Low = 0.1f, LegL = -38f, LegR = 36f };
        var past = Still with { R = V(-88f, 74f), HR = V(-92f, 84f), L = V(30f, 0f, -30f), Torso = V(14f, 14f), Head = V(4f, -12f), Low = 0.1f, LegL = -42f, LegR = 40f };
        Define("Step", new[]
        {
            Rest, coil with { T = 0.35f }, coil with { T = 0.8f },
            past with { T = 0.9f, At = V(0f, 0f, Through / 0.66f), Snap = true }, past with { T = 1.45f, At = V(0f, 0f, Through / 0.66f) },
            Rest with { T = 2.05f, At = V(0f, 0f, Through / 0.66f) },
        }, (0.88f, () => BossFx.Beam(V(0f, 0.36f, 0.15f), V(0f, 0.36f, Through), 0.018f, Slash, 0.25f)),
           (2.05f, () =>
           {
               for (int i = 0; i < 3; i++)
               {
                   Vector3 way = Quaternion.Euler(0f, 0f, 25f + i * 58f) * Vector3.right * 0.62f, at = Target + Vector3.up * 0.32f;
                   BossFx.Beam(at - way, at + way, 0.03f, Slash, 0.4f);
               }
               Strike();
           }));
    }

    protected override void Also(K now)
    {
        float t = Time.time, wind = Walking > 0f ? 0f : Age > 0.8f && Age < 0.95f ? 0f : 1f;
        for (int i = 0; i < _scarf.Length; i++)
            _scarf[i].localRotation = Quaternion.Euler((i == 0 ? -14f * wind + now.Torso.x : -3f * wind) + Mathf.Sin(t * 5f - i * 1.1f) * (6f + i * 3f),
                (i == 0 ? 16f * wind : 0f) + Mathf.Sin(t * 3.1f - i * 0.9f) * 7f, 0f);
    }
}

// What the assassins share.
abstract class AssassinDog : Actor
{
    protected static readonly Color Steel = new Color(0.68f, 0.74f, 0.8f), Night = new Color(0.035f, 0.035f, 0.05f);
    protected static readonly Color Slash = new Color(0.95f, 0.98f, 1f);

    protected static void Dagger(BlockFigure f, Transform on, float length)
    {
        B(f, on, 0f, 0.005f, 0f, 0.045f, 0.13f, 0.045f, Night);
        B(f, on, 0f, -0.065f, 0f, 0.13f, 0.03f, 0.062f, Brass);
        B(f, on, 0f, -0.08f - length * 0.5f, 0f, 0.06f, length, 0.024f, Steel);
        B(f, on, 0f, -0.09f - length, 0f, 0.035f, 0.04f, 0.02f, Steel);
    }
}

// The slim one in the long cloak: throwing stars from afar, and out of a puff of smoke behind his mark's back.
class SmokeDog : AssassinDog
{
    protected readonly Transform[] _cloak = new Transform[2];
    bool _gone;

    protected virtual void Dress(BlockFigure f)
    {
        Color plum = new Color(0.17f, 0.045f, 0.36f), dark = new Color(0.075f, 0.02f, 0.17f), fur = new Color(0.72f, 0.7f, 0.76f);
        f.Frame(legs: Night, feet: Night, torso: dark, sleeves: dark, paws: fur, girth: 0.8f, stature: 1.15f, paw: 1.3f);
        Hooded(f, fur, plum, dark, new Color(0.45f, 1f, 0.75f), 0.25f);
        B(f, f.Torso, 0f, f.Neck - 0.04f, -0.01f, 0.43f, 0.1f, 0.3f, plum);
        Transform on = f.Torso;
        for (int i = 0; i < 2; i++)
        {
            on = _cloak[i] = f.Pivot("Cloak" + i, on, i == 0 ? V(0f, f.Neck - 0.03f, -0.14f) : V(0f, -0.26f));
            B(f, on, 0f, i == 0 ? -0.13f : -0.12f, -0.02f, 0.44f + i * 0.08f, 0.28f - i * 0.03f, 0.045f + i * 0.012f, plum);
            foreach (int s in Sides) B(f, on, s * (0.215f + i * 0.04f), i == 0 ? -0.13f : -0.12f, 0.05f, 0.045f, 0.272f - i * 0.03f, 0.13f, plum);
        }
        var star = f.Pivot("Star", f.Grip, V(0f, -0.07f));
        Star((c, s, col, e) => f.Box(star, c, s, col, e, shadow: false));
        LeftGrip();
        Dagger(f, GripL, 0.26f);
    }

    protected override void Lay(BlockFigure f)
    {
        Dress(f);
        Rest = Rest with { R = V(-60f, 8f), L = V(6f, 0f, -8f), HR = V(-60f), HL = V(18f), Yaw = 14f, Head = V(4f, -12f) };
        Stride = Rest with { R = V(30f, 0f, 12f), L = V(30f, 0f, -12f), HR = V(30f), HL = V(60f), Yaw = 0f, Torso = V(14f), Head = V(-8f) };
        Swing = 10f;
        Define("Throw", new[]
        {
            Rest,
            Rest with { T = 0.25f, R = V(-95f, -70f), HR = V(-90f, -90f), Torso = V(2f, -30f), Head = V(0f, 28f), Yaw = 0f },
            Rest with { T = 0.34f, R = V(-90f, 40f), HR = V(-90f, 40f), Torso = V(10f, 26f), Head = V(0f, -24f), Yaw = 0f, LegL = -24f, LegR = 24f, Snap = true },
            Rest with { T = 0.5f, R = V(-86f, 48f), HR = V(-86f, 48f), Torso = V(10f, 28f), Head = V(0f, -26f), Yaw = 0f, LegL = -24f, LegR = 24f },
            Rest with { T = 0.8f },
        }, (0.31f, () => ThrownProp.Launch(World(0.12f, 0.62f, 0.3f), Foe, 7f, 1f, F, t => Star((c, s, col, e) => BlockFigure.Cube(t, c, s, col, e, false)), Tall * 1.5f, tumble: true, trail: new Color(1f, 1f, 1f, 0.5f))));

        const float behind = 2.45f / 0.6f;
        var there = Rest with { At = V(0f, 0f, behind), Yaw = 180f };
        Define("Smoke", new[]
        {
            Rest,
            Rest with { T = 0.3f, R = V(-150f, 10f), HR = V(-150f), Torso = V(-6f), Yaw = 0f },
            Rest with { T = 0.4f, R = V(-20f, 0f), HR = V(-20f), Torso = V(26f), Low = 0.1f, Yaw = 0f, Snap = true },
            Rest with { T = 0.5f, R = V(-20f, 0f), HR = V(-20f), Torso = V(26f), Low = 0.1f, Yaw = 0f },
            there with { T = 0.51f, L = V(-150f, 0f), HL = V(-150f), Torso = V(-10f) },
            there with { T = 1.15f, L = V(-168f, 0f), HL = V(-140f), Torso = V(-12f) },
            there with { T = 1.23f, L = V(-72f, 14f), HL = V(-74f, 8f), Torso = V(26f), At = V(0f, 0f, behind - 0.12f), Snap = true },
            there with { T = 1.6f, L = V(-72f, 14f), HL = V(-74f, 8f), Torso = V(26f), At = V(0f, 0f, behind - 0.12f) },
            there with { T = 2f },
        }, (0.42f, () => { Smoke(); _gone = true; }), (0.95f, () => { Smoke(); _gone = false; }), (1.22f, () => Strike()));
    }

    protected virtual void Smoke() => BossFx.Puff(World(0f, 0.4f, 0f), 0.26f, 22);

    protected virtual void Star(Action<Vector3, Vector3, Color, Vector3> box)
    {
        box(Vector3.zero, V(0.2f, 0.05f, 0.026f), Steel, V(0f, 0f, 45f));
        box(Vector3.zero, V(0.2f, 0.05f, 0.03f), Steel, V(0f, 0f, -45f));
        box(Vector3.zero, V(0.06f, 0.06f, 0.04f), Night, Vector3.zero);
    }

    protected override void Also(K now)
    {
        F.Body.gameObject.SetActive(!_gone);
        for (int i = 0; i < 2; i++)
            _cloak[i].localRotation = Quaternion.Euler(6f + 24f * Walking + Mathf.Sin(Time.time * (2f + 5f * Walking) - i) * 5f, 0f, 0f);
    }
}

// The same one in another guise, a dog of the island with a trade. The conjuror: cards from his sleeve, and himself gone in a puff.
sealed class MagicDog : SmokeDog
{
    static readonly Color Coat = new Color(0.045f, 0.035f, 0.09f), Card = new Color(0.97f, 0.96f, 0.92f), Silk = new Color(0.75f, 0.02f, 0.1f);

    protected override void Dress(BlockFigure f)
    {
        Color fur = new Color(0.9f, 0.86f, 0.78f), spot = new Color(0.13f, 0.1f, 0.1f);
        f.Frame(legs: Coat, feet: Black, torso: Coat, sleeves: Coat, paws: White, girth: 0.85f, stature: 1.15f, paw: 1.3f);
        B(f, f.Torso, 0f, f.Neck * 0.55f, 0.1f, 0.17f, f.Neck * 0.85f, 0.04f, White);
        B(f, f.Torso, 0f, f.Neck - 0.055f, 0.13f, 0.06f, 0.06f, 0.05f, Silk);
        foreach (int s in Sides) B(f, f.Torso, s * 0.07f, f.Neck - 0.055f, 0.128f, 0.09f, 0.1f, 0.052f, Silk);
        Transform on = f.Torso;
        for (int i = 0; i < 2; i++)
        {
            on = _cloak[i] = f.Pivot("Cloak" + i, on, i == 0 ? V(0f, 0.1f, -0.115f) : V(0f, -0.15f));
            foreach (int s in Sides) B(f, on, s * 0.085f, i == 0 ? -0.075f : -0.065f, -0.015f, 0.145f - i * 0.025f, 0.17f - i * 0.02f, 0.045f - i * 0.018f, i == 0 ? Coat : Silk);
        }
        var head = Head(f, fur);
        foreach (int s in Sides) { Eye(f, head, s); Floppy(f, head, s, spot, 0.26f); B(f, head, s * 0.05f, 0.05f, 0.31f, 0.09f, 0.022f, 0.03f, spot, rz: s * 24f); }
        B(f, head, 0.125f, 0.2f, 0.1f, 0.19f, 0.19f, 0.215f, spot);
        B(f, head, 0f, 0.085f, 0.25f, 0.2f, 0.11f, 0.11f, White);
        B(f, head, 0f, 0.13f, 0.31f, 0.085f, 0.05f, 0.03f, Black);
        B(f, head, 0f, 0.375f, 0f, 0.6f, 0.035f, 0.54f, Coat);
        B(f, head, 0f, 0.42f, 0f, 0.4f, 0.08f, 0.36f, Silk);
        B(f, head, 0f, 0.6f, 0f, 0.38f, 0.3f, 0.34f, Coat);
        B(f, head, 0f, 0.76f, 0f, 0.41f, 0.035f, 0.37f, Coat);
        var hand = f.Pivot("Star", f.Grip, V(0f, -0.09f));
        for (int i = -1; i <= 1; i++) B(f, hand, i * 0.055f, -0.02f - Mathf.Abs(i) * -0.015f, i * 0.012f, 0.1f, 0.16f, 0.01f, i == 0 ? Silk : Card, rz: i * 20f);
        LeftGrip();
        B(f, GripL, 0f, -0.11f, 0f, 0.035f, 0.34f, 0.035f, Black);
        B(f, GripL, 0f, -0.3f, 0f, 0.045f, 0.06f, 0.045f, White);
    }

    protected override void Star(Action<Vector3, Vector3, Color, Vector3> box)
    {
        box(Vector3.zero, V(0.15f, 0.22f, 0.014f), Card, Vector3.zero);
        box(Vector3.zero, V(0.065f, 0.065f, 0.022f), Silk, V(0f, 0f, 45f));
    }

    protected override void Smoke()
    {
        base.Smoke();
        for (int i = 0; i < 9; i++)
            BossFx.Bit(World(0f, 0.6f, 0f), V(0.08f, 0.115f, 0.01f), i % 3 == 0 ? Silk : Card, Quaternion.Euler(0f, i * 40f, 0f) * V(0f, 1.5f, 0.9f), 0.8f, 3.5f, 300f + i * 40f);
    }
}

// A mermaid pug: a coral and pearl comb, a curling sea-green tail and a winged harp.
sealed class MermaidDog : Actor
{
    static readonly Color Fur = new Color(1f, 0.49f, 0.105f), Brown = new Color(0.115f, 0.041f, 0.028f);
    static readonly Color Shell = new Color(1f, 0.078f, 0.13f), Scales = new Color(0.006f, 0.31f, 0.34f);
    static readonly Color Surf = new Color(0.008f, 0.61f, 0.54f), Fin = new Color(0.16f, 0.96f, 0.74f);
    static readonly Color Gold = new Color(1f, 0.64f, 0.055f);
    static readonly Color Note = new Color(1f, 0.85f, 0.3f), Song = new Color(0.5f, 1f, 0.85f);
    const float Hop = 0.14f;            // how high she hops on her tail as she goes, in body heights
    const float Reach = 1.5f * 0.72f;   // her tune's, a square and a half (BattleField.Side), in the world

    readonly Transform[] _tail = new Transform[5];
    Transform _harp;

    protected override void Lay(BlockFigure f)
    {
        const float seat = 0.3f, neck = 0.34f, sleeve = 0.19f;   // seat: so the bend of her tail rests on the ground
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, V(-0.1f, seat)); f.LegR = f.Pivot("LegR", f.Body, V(0.1f, seat));
        f.Torso = f.Pivot("Torso", f.Body, V(0f, seat));
        f.Neck = neck;
        // Round and fawn, the shells on her chest.
        B(f, f.Torso, 0f, 0.185f, 0f, 0.46f, 0.29f, 0.36f, Fur);
        foreach (int s in Sides)
            B(f, f.Torso, s * 0.09f, 0.235f, 0.19f, 0.17f, 0.135f, 0.09f, Shell, rz: s * -14f);
        B(f, f.Torso, 0f, 0.2f, 0.24f, 0.065f, 0.065f, 0.06f, White, rz: 45f);

        // The second joint turns the tail out past the shoulder. The flukes face the audience.
        Transform on = f.Torso;
        float[] wide = { 0.49f, 0.31f, 0.22f, 0.15f }, high = { 0.17f, 0.235f, 0.24f, 0.18f };
        for (int i = 0; i < high.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.055f) : V(0f, -high[i - 1]));
            B(f, on, 0f, -high[i] * 0.5f, 0f, wide[i], high[i] + 0.045f, wide[i] * 0.78f, i < 2 ? Scales : Surf);
        }
        on = _tail[4] = f.Pivot("Fin", on, V(0f, -high[3]));
        foreach (int s in Sides)
        {
            B(f, on, s * 0.098f, -0.105f, 0f, 0.156f, 0.248f, s < 0 ? 0.093f : 0.075f, Fin, rz: s * 39f);
            B(f, on, s * 0.184f, -0.224f, 0f, 0.088f, 0.132f, 0.054f, Fin, rz: s * 16f);
        }

        f.ArmL = f.Pivot("ArmL", f.Torso, V(-0.26f, neck - 0.06f, 0.06f)); f.ArmR = f.Pivot("ArmR", f.Torso, V(0.26f, neck - 0.06f, 0.06f));   // a little forward, so short arms reach round her front
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -sleeve * 0.5f, 0f, 0.12f, sleeve, 0.13f, Fur);
            B(f, arm, 0f, -sleeve - 0.035f, 0.01f, 0.143f, 0.095f, 0.12f, Cream);
        }
        f.Grip = f.Pivot("Grip", f.ArmR, V(0f, -sleeve - 0.04f), V(-50f, 0f, 0f));
        LeftGrip();

        // A pug's head: big round eyes, the short dark muzzle flat on her face, brown ears folded over at the corners.
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, neck, 0.02f));
        B(f, head, 0f, 0.2f, 0f, 0.54f, 0.4f, 0.42f, Fur);
        B(f, head, 0f, 0.067f, 0.233f, 0.088f, 0.095f, 0.057f, Shell);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.058f, 0.118f, 0.242f, 0.126f, 0.104f, s < 0 ? 0.088f : 0.101f, Brown, rz: s * -8f);
            B(f, head, s * 0.142f, 0.237f, 0.217f, 0.128f, 0.138f, 0.036f, White);
            B(f, head, s * 0.14f, 0.24f, 0.236f, 0.105f, 0.114f, 0.048f, Black);
            B(f, head, s * 0.14f - 0.021f, 0.265f, 0.26f, 0.039f, 0.039f, 0.019f, Shine);
            B(f, head, s * 0.277f, 0.312f, 0.064f, 0.125f, 0.208f, 0.21f, Brown, rz: s * 19f);
        }
        B(f, head, 0f, 0.166f, 0.302f, 0.097f, 0.065f, 0.054f, Black);

        // A scallop fan with a pearl at the hinge, tucked above one ear.
        var comb = f.Pivot("Comb", head, V(0.21f, 0.422f, 0.161f), V(0f, 0f, -23f));
        B(f, comb, 0f, 0.055f, 0f, 0.079f, 0.179f, 0.08f, Shell);
        foreach (int s in Sides)
            B(f, comb, s * 0.062f, 0.042f, 0f, 0.073f, 0.146f, 0.06f, Shell, rz: s * -38f);
        B(f, comb, 0f, 0f, 0.055f, 0.085f, 0.085f, 0.075f, White, rz: 45f);

        // The angel harp, hugged to her front: a gold frame, white strings, a pair of little wings on its pillar.
        _harp = f.Pivot("Harp", GripL, V(-0.025f, -0.161f, 0.026f));
        B(f, _harp, 0f, 0.08f, 0f, 0.045f, 0.46f, 0.05f, Gold);
        B(f, _harp, 0.13f, 0.28f, 0f, 0.27f, 0.05f, 0.03f, Gold, rz: -12f);
        B(f, _harp, 0.13f, 0.035f, 0f, 0.065f, 0.43f, 0.065f, Gold, rz: -31f);
        float[] at = { 0.05f, 0.085f, 0.12f, 0.155f, 0.19f };
        foreach (float x in at)
        {
            float low = -0.15f + (x - 0.02f) * 1.68f, top = 0.27f - x * 0.2f;
            B(f, _harp, x, (low + top) * 0.5f, 0f, 0.014f, top - low, 0.014f, White);
        }
        foreach (int s in Sides)
        {
            B(f, _harp, s * 0.08f, 0.35f, -0.015f, 0.14f, 0.055f, 0.025f, White, rz: s * 25f);
            B(f, _harp, s * 0.065f, 0.306f, -0.015f, 0.1f, 0.045f, 0.036f, White, rz: s * 12f);
        }

        B(f, _harp, 0f, 0.315f, 0.032f, 0.075f, 0.075f, 0.06f, Surf, rz: 45f);

        Level = true;
        Swing = 6f;
        var held = Still with { L = V(-65f, 20f), HL = V(0f, -14f), R = V(-80f, -18f), HR = V(-40f), Head = V(-4f, -8f, 4f) };
        Rest = held;
        Stride = held with { Torso = V(8f) };

        var pluck = held with { R = V(-78f, -54f), HR = V(-40f), Snap = true };
        Define("Pluck", new[] { held, held with { T = 0.22f, R = V(-72f, -8f) }, pluck with { T = 0.3f }, held with { T = 0.7f } },
            (0.3f, () => Shoot()));

        var lifted = held with { L = V(-89f, 18f), HL = V(-10f, -14f), R = V(-100f, -15f), HR = V(-60f), Torso = V(-12f), Head = V(-20f, -6f), At = V(0f, 0.08f) };
        Define("Tune", new[]
        {
            held, lifted with { T = 0.45f },
            lifted with { T = 0.6f, R = V(-88f, -54f), Snap = true }, lifted with { T = 0.8f, R = V(-92f, -8f) },
            lifted with { T = 1f, R = V(-88f, -54f), Snap = true }, lifted with { T = 1.2f, R = V(-92f, -8f) },
            lifted with { T = 1.4f, R = V(-88f, -54f), Snap = true }, held with { T = 2.1f },
        }, (0.6f, () => Tune()), (1f, () => Notes(6)), (1.4f, () => Notes(6)));
    }

    // One note flown from the strings at whoever she fights: her own blow is a light one.
    void Shoot() => ThrownProp.Launch(_harp.TransformPoint(V(0.1f, 0.1f, 0.04f)), Foe, 6f, 1f, F, NoteLook, Tall * 0.6f, tumble: false,
        trail: new Color(1f, 0.95f, 0.6f, 0.5f));
    static readonly Action<Transform> NoteLook = t => NoteShape(t, Note);

    static void NoteShape(Transform t, Color c)
    {
        BlockFigure.Cube(t, V(0f, 0f, 0f), V(0.1f, 0.08f, 0.04f), c, V(0f, 0f, 20f), false);
        BlockFigure.Cube(t, V(0.04f, 0.1f, 0f), V(0.025f, 0.2f, 0.03f), c, Vector3.zero, false);
        BlockFigure.Cube(t, V(0.075f, 0.18f, 0f), V(0.07f, 0.025f, 0.03f), c, V(0f, 0f, -30f), false);
    }

    // The tune's reach, a ring on the ground widening to a square and a half, and her notes rising all over it.
    void Tune()
    {
        Vector3 at = F.transform.position;
        at.y = 0.02f;
        const int bits = 28;
        for (int i = 0; i < bits; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / bits, 0f) * Vector3.forward;
            BossFx.Bit(at + way * 0.2f, V(0.09f, 0.02f, 0.05f), Song, way * ((Reach - 0.2f) / 0.35f), 0.35f, 0f, 0f, 0f, Quaternion.LookRotation(way));
            BossFx.Bit(at + way * Reach, V(0.09f, 0.02f, 0.05f), Song, Vector3.zero, 1.6f, 0f, 0f, 0f, Quaternion.LookRotation(way));
        }
        Notes(8);
    }

    void Notes(int count)
    {
        Vector3 at = F.transform.position;
        for (int i = 0; i < count; i++)
        {
            Vector3 spot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * (Reach * Mathf.Sqrt(UnityEngine.Random.Range(0f, 1f)));
            BossFx.Shape(at + spot + V(0f, 0.15f), t => NoteShape(t, i % 2 == 0 ? Note : Song), V(0f, 0.9f), 1.1f, 0f, F.transform.rotation);
        }
    }

    protected override void Also(K now)
    {
        // At rest on her tail, the fin waving slowly behind; on the move she hops, the tail flicking as she springs.
        float t = Time.time, walk = Walking, wave = Mathf.Sin(t * 2.2f) * (1f - walk);
        float hop = Mathf.Abs(Mathf.Sin(t * 7f)), spring = Mathf.Cos(t * 7f) * (Mathf.Sin(t * 7f) >= 0f ? 1f : -1f);
        F.Body.localPosition += V(0f, hop * Hop * walk);
        _tail[0].localRotation = Quaternion.Euler(8f, 0f, 0f);
        _tail[1].localRotation = Quaternion.Euler(80f, 48f, 0f);
        _tail[2].localRotation = Quaternion.Euler(31f - 6f * spring * walk, 0f, 0f);
        _tail[3].localRotation = Quaternion.Euler(36f + wave * 8f, 0f, 0f);
        _tail[4].localRotation = Quaternion.Euler(25f - 20f * spring * walk, 48f, wave * 12f);
        if (Playing("Pluck") || Playing("Tune")) return;
        F.ArmR.localRotation *= Quaternion.Euler(Mathf.Sin(t * 7f) * 5f, 0f, 0f);   // idly running a paw over the strings
    }
}
