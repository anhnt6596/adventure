using System;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Draft dogs: the mortar, the swordsman nobody has beaten, and the four assassins.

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

// The four assassins share the hood and the cloth over the muzzle; each differs in build, colour and weapon.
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

// The broad one: a sickle in each paw, and round he goes.
class SickleDog : AssassinDog
{
    protected virtual void Dress(BlockFigure f)
    {
        Color moss = new Color(0.1f, 0.26f, 0.05f), dark = new Color(0.035f, 0.09f, 0.03f), fur = new Color(0.4f, 0.2f, 0.08f);
        f.Frame(legs: dark, feet: fur, torso: dark, sleeves: fur, paws: fur, girth: 1.3f, stature: 0.95f, paw: 1.1f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.49f, 0.08f, 0.36f, Leather);
        B(f, f.Torso, 0f, f.Neck - 0.04f, 0f, 0.55f, 0.11f, 0.4f, moss);
        Tail(f, fur, fur);
        Hooded(f, fur, moss, dark, new Color(1f, 0.75f, 0.1f));
        LeftGrip();
        Sickle(f, f.Grip, -1);
        Sickle(f, GripL, 1);
    }

    protected override void Lay(BlockFigure f)
    {
        Dress(f);
        Rest = Rest with { R = V(-22f, 0f, 22f), L = V(-22f, 0f, -22f), HR = V(-62f, 26f), HL = V(-62f, -26f), Torso = V(6f) };
        Stride = Rest with { R = V(20f, 0f, 24f), L = V(20f, 0f, -24f), HR = V(-20f, 30f), HL = V(-20f, -30f), Torso = V(14f) };
        Swing = 16f;
        Stand();
        K open = Rest with { R = V(-84f, 78f), L = V(-84f, -78f), HR = V(-90f, 82f), HL = V(-90f, -82f), Torso = V(-8f), LegL = -18f, LegR = 18f };
        K shut = Rest with { R = V(-84f, -6f), L = V(-72f, 6f), HR = V(-92f, -20f), HL = V(-80f, 20f), Torso = V(16f), At = V(0f, 0f, 0.1f), LegL = -30f, LegR = 30f, Snap = true };
        Define("Reap", new[] { Rest, open with { T = 0.35f }, shut with { T = 0.45f }, shut with { T = 0.65f }, Rest with { T = 0.95f } },
            (0.43f, () => { Cut(World(0f, 0.55f, 0.1f), F.transform.rotation, 0.75f * Tall, 170f, Slash, 0.06f); Strike(); }));
        // The left blade turned over, so that both lead with the edge.
        K spin = Rest with { R = V(-88f, 90f), L = V(-88f, -90f), HR = V(-90f, 90f), HL = V(90f, -90f, 180f), Torso = V(8f), Low = 0.06f, LegL = -8f, LegR = 8f };
        const float turns = 5f, start = 0.45f, end = 1.85f;
        var events = new System.Collections.Generic.List<(float, Action)>();
        for (int i = 0; i < 10; i++)
        {
            int n = i;
            events.Add((start + 0.1f + i * 0.13f, () =>
            {
                foreach (int s in Blades) Cut(World(0f, 0.5f, 0f), Quaternion.Euler(0f, F.Body.eulerY() + s * 90f, 0f), 0.85f * Tall, 110f, Slash, 0.05f, 0.2f);
                if (n % 3 == 1) Strike();
                if (n % 5 == 0) BossFx.Ring(F.transform.position + Vector3.up * 0.02f, 1.05f * Tall, new Color(0.75f, 0.9f, 0.6f));
            }));
        }
        Define("Whirl", new[]
        {
            Rest, spin with { T = 0.35f, Yaw = 50f, Torso = V(4f, 20f) }, spin with { T = start, Yaw = 20f, Snap = true },
            spin with { T = start + 0.0001f, Yaw = 20f }, spin with { T = end, Yaw = 20f - 360f * turns },
            spin with { T = end + 0.25f, Yaw = -360f * turns }, Rest with { T = end + 0.6f, Yaw = -360f * turns },
        }, events.ToArray());
    }

    protected virtual void Stand() { }
    protected virtual int[] Blades => Sides;

    static void Sickle(BlockFigure f, Transform on, int side)
    {
        B(f, on, 0f, -0.05f, 0f, 0.045f, 0.32f, 0.045f, Leather);
        var at = f.Pivot("Blade", on, V(0f, -0.2f));
        // Out, over and back to a point.
        (float x, float y, float w, float h, float turn)[] parts =
            { (0.02f, -0.06f, 0.075f, 0.16f, 28f), (0.1f, -0.155f, 0.07f, 0.16f, 66f), (0.225f, -0.17f, 0.055f, 0.14f, 104f), (0.32f, -0.125f, 0.034f, 0.11f, 134f) };
        float d = 0.03f;
        foreach (var (x, y, w, h, turn) in parts) { B(f, at, side * x, y, 0f, w, h, d, Steel, rz: side * turn); d -= 0.004f; }
    }
}

// The same four in another guise: dogs of the island with a trade each, fighting as the ones above do.

// The conjuror: cards from his sleeve, and himself gone in a puff.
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

// The reaper of the fields: dungarees, a kerchief, and one scythe taller than he is.
sealed class ReaperDog : SickleDog
{
    static readonly Color Kerchief = new Color(0.07f, 0.36f, 0.1f);
    protected override int[] Blades => new[] { 1 };

    protected override void Dress(BlockFigure f)
    {
        Color fur = new Color(0.85f, 0.62f, 0.32f), denim = new Color(0.05f, 0.15f, 0.36f), shirt = new Color(0.86f, 0.78f, 0.62f);
        f.Frame(legs: denim, feet: Leather, torso: shirt, sleeves: shirt, paws: fur, girth: 1.3f, stature: 0.95f, paw: 1.2f);
        B(f, f.Torso, 0f, 0.06f, 0f, 0.49f, 0.15f, 0.36f, denim);
        B(f, f.Torso, 0f, 0.17f, 0.165f, 0.29f, 0.16f, 0.03f, denim);
        foreach (int s in Sides)
        {
            B(f, f.Torso, s * 0.14f, 0.21f, 0f, 0.055f, 0.25f, 0.362f, denim);
            B(f, f.Torso, s * 0.115f, 0.225f, 0.185f, 0.045f, 0.045f, 0.02f, Brass);
        }
        Tail(f, fur, White);
        var head = Head(f, fur);
        foreach (int s in Sides) { Eye(f, head, s, 0.17f); Floppy(f, head, s, Leather, 0.2f); }
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.12f, 0.12f, White);
        B(f, head, 0f, 0.12f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        B(f, head, 0.1f, 0.03f, 0.37f, 0.02f, 0.02f, 0.2f, Brass, ry: 24f);   // a straw to chew on
        // The kerchief, green with white checks, knotted behind.
        B(f, head, 0f, 0.31f, 0f, 0.5f, 0.12f, 0.42f, Kerchief);
        B(f, head, 0f, 0.385f, -0.01f, 0.42f, 0.05f, 0.35f, Kerchief);
        for (int i = -2; i <= 2; i++) B(f, head, i * 0.1f, i % 2 == 0 ? 0.335f : 0.285f, 0.21f, 0.05f, 0.05f, 0.012f, White);
        foreach (int s in Sides) B(f, head, s * 0.07f, 0.24f, -0.25f, 0.09f, 0.16f, 0.04f, Kerchief, rz: s * 26f);

        LeftGrip();
        B(f, f.Grip, 0f, -0.2f, 0f, 0.05f, 0.94f, 0.05f, new Color(0.4f, 0.2f, 0.07f));
        B(f, f.Grip, 0f, -0.63f, 0f, 0.075f, 0.09f, 0.075f, Night);
        (float x, float y, float l, float h, float turn)[] parts = { (-0.09f, -0.645f, 0.2f, 0.12f, 6f), (-0.255f, -0.615f, 0.19f, 0.1f, -12f), (-0.4f, -0.56f, 0.16f, 0.075f, -28f), (-0.51f, -0.49f, 0.12f, 0.042f, -40f) };
        float d = 0.034f;
        foreach (var (x, y, l, h, turn) in parts) { B(f, f.Grip, x, y, 0f, l, h, d, Steel, rz: turn); d -= 0.004f; }
    }

    // The scythe stands beside him, its blade ahead over his shoulder.
    protected override void Stand()
    {
        Rest = Rest with { R = V(-30f, 0f, 24f), HR = V(-180f, 90f), L = V(-12f, 0f, -16f) };
        Stride = Rest with { HR = V(-196f, 90f), L = V(0f, 0f, -16f), Torso = V(10f) };
    }
}

static class Turning
{
    public static float eulerY(this Transform t) => t.rotation.eulerAngles.y;
}

// The one who lives in a ship's barrel. While the troops are drawn up his head is out of it, the lid for a hat; a coward,
// he stays down in it for the whole fight, blows his darts through the hole in its front, and only his feet come out below to
// walk. Below half his health the barrel breaks for good, and he goes on in his drawers, one paw held before them.
sealed class BarrelDog : Actor
{
    static readonly Color Fur = new Color(0.86f, 0.55f, 0.24f), Ear = new Color(0.33f, 0.13f, 0.045f), Blush = new Color(1f, 0.3f, 0.28f);
    static readonly Color Wood = new Color(0.58f, 0.24f, 0.07f), WoodDark = new Color(0.27f, 0.1f, 0.03f), LidWood = new Color(0.7f, 0.34f, 0.11f);
    static readonly Color Iron = new Color(0.5f, 0.56f, 0.64f), Dark = new Color(0.012f, 0.01f, 0.012f);
    static readonly Color Bamboo = new Color(0.72f, 0.74f, 0.2f), Knot = new Color(0.36f, 0.42f, 0.07f), Point = new Color(0.8f, 0.84f, 0.9f);
    static readonly Color Tuft = new Color(1f, 0.16f, 0.1f), Venom = new Color(0.3f, 1f, 0.08f), VenomDark = new Color(0.08f, 0.5f, 0.03f);
    const float High = 0.64f, Carry = 0.28f;   // the barrel; off the ground on the march
    const float Up = 0.17f, Down = -0.19f, Ducks = 9f;      // where he stands in it, against on the ground; how fast from one to the other
    const float Hole = 0.32f, Slide = 0.4f, Fires = 0.55f;   // its height; how far the pipe comes out of it; when the dart goes
    static readonly Action<Transform> Dart = on => Darts(on, false), Poisoned = on => Darts(on, true);
    const float Breaks = 0.5f, Lies = 1.7f;                  // into its move; how long what is left of it lies there
    const float Reach = 23.3f, Lift = 0.07f, Apart = 0.15f;   // of a leg on the march, in degrees; a foot off the ground; from the middle
    const int Staves = 10;

    public bool InFight;

    Transform _barrel, _lid, _blush, _pipe, _held, _blown, _cheeks;
    readonly Transform[] _staves = new Transform[Staves], _hoops = new Transform[2];
    float _carried, _settle = 1f, _since, _up = 1f, _pace;
    bool _bare;
    K _bareRest, _bareStride;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Fur, sleeves: Fur, paws: White, girth: 1.05f, stature: 0.8f, paw: 1.25f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.396f, 0.13f, 0.291f, White);   // his drawers, dotted
        foreach (var (x, y) in new[] { (-0.12f, 0.07f), (0f, 0.03f), (0.12f, 0.07f) })
            foreach (int s in Sides) B(f, f.Torso, x, y, s * 0.146f, 0.04f, 0.04f, 0.012f, Red);
        Tail(f, Fur, White);
        f.Tail.localPosition = V(0f, 0.13f, -0.13f);
        var head = Head(f, Fur);
        foreach (int s in Sides) { Eye(f, head, s, 0.19f, 0.09f, 0.11f); Floppy(f, head, s, Ear, 0.22f); }
        B(f, head, 0f, 0.08f, 0.25f, 0.25f, 0.13f, 0.12f, White);
        B(f, head, 0f, 0.13f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        _blush = f.Pivot("Blush", head, Vector3.zero);
        foreach (int s in Sides) B(f, _blush, s * 0.18f, 0.105f, 0.205f, 0.085f, 0.05f, 0.02f, Blush);
        _cheeks = f.Pivot("Cheeks", head, V(0f, 0.075f, 0.24f));
        foreach (int s in Sides) B(f, _cheeks, s * 0.13f, 0f, 0f, 0.13f, 0.13f, 0.13f, White);
        _held = f.Pivot("Held", f.Grip, V(0f, -0.05f), V(90f));      // in his paw, its mouth away from him
        _blown = f.Pivot("Blown", head, V(0f, 0.065f, 0.44f));       // and at his lips
        foreach (var pipe in new[] { _held, _blown }) Pipe(f, pipe);

        _barrel = f.Pivot("Barrel", f.Body, Vector3.zero);
        Round(f, _barrel, 0.335f, 0.09f, 0.18f, Wood);
        Round(f, _barrel, 0.385f, 0.32f, 0.3f, Wood);
        Round(f, _barrel, 0.335f, High - 0.09f, 0.18f, Wood);
        foreach (float y in new[] { 0.165f, 0.475f }) Round(f, _barrel, 0.402f, y, 0.055f, Iron);
        for (int i = 0; i < 4; i++)
        {
            var face = f.Pivot("Face", _barrel, Vector3.zero, V(0f, 90f * i));
            foreach (float x in new[] { -0.115f, 0.115f }) B(f, face, x, 0.32f, 0.382f, 0.016f, 0.25f, 0.016f, WoodDark);
        }
        foreach (int side in Sides)   // the ship's mark
        {
            var mark = f.Pivot("Mark", _barrel, V(0f, Hole), V(0f, side * 90f));
            B(f, mark, 0f, 0f, 0.388f, 0.14f, 0.05f, 0.026f, White);
            foreach (int s in Sides) foreach (int u in Sides) B(f, mark, s * 0.07f, u * 0.028f, 0.39f, 0.05f, 0.052f, 0.03f, White);
        }
        B(f, _barrel, 0f, Hole, 0.388f, 0.2f, 0.2f, 0.026f, Iron);
        B(f, _barrel, 0f, Hole, 0.394f, 0.145f, 0.145f, 0.026f, Dark);
        _pipe = f.Pivot("Pipe", _barrel, V(0f, Hole));
        Pipe(f, _pipe);

        _lid = f.Pivot("Lid", f.Body, V(0f, High));
        Round(f, _lid, 0.345f, 0.03f, 0.06f, LidWood);
        B(f, _lid, 0f, 0.07f, 0f, 0.5f, 0.045f, 0.1f, WoodDark);

        for (int i = 0; i < Staves; i++)
        {
            float turn = 360f * i / Staves;
            _staves[i] = f.Pivot("Stave", f.Body, Quaternion.Euler(0f, turn, 0f) * V(0f, 0.02f, 0.33f), V(0f, turn));
            B(f, _staves[i], 0f, High * 0.5f, 0f, 0.17f, High, 0.045f, i % 2 == 0 ? Wood : LidWood);
        }
        for (int i = 0; i < 2; i++)
        {
            _hoops[i] = f.Pivot("Hoop", f.Body, Vector3.zero);
            for (int k = 0; k < 8; k++)
            {
                var part = f.Pivot("Part", _hoops[i], Vector3.zero, V(0f, 45f * k));
                B(f, part, 0f, 0f, 0.385f, 0.33f, 0.05f, 0.03f - k % 2 * 0.004f, Iron);
            }
        }

        // A: how far up out of it he is, or, with no barrel, the pipe at his lips.
        Rest = Rest with { A = 1f };
        Stride = Rest with { A = 0f, Low = -0.1f };
        Swing = 0f;
        K duck = Rest with { A = 0f, LegL = 0f, LegR = 0f };
        foreach (bool poison in new[] { false, true })
            Define(poison ? "Poison" : "Blow", new[] { Rest, duck with { T = 0.01f }, duck with { T = 0.99f }, Rest with { T = 1f } }, (Fires, () => Blow(poison)));
        Define("Duck", new[] { Rest with { T = 0.2f }, duck with { T = 0.21f }, duck with { T = 0.9f }, Rest with { T = 0.91f } }, (0.3f, () => Clap()));

        // Bare: the pipe on his shoulder, the other paw where it is most needed.
        _bareRest = Still with { R = V(-46f, 0f, 24f), HR = V(-192f, 0f, 20f), L = V(-34f, 48f), Torso = V(6f), Head = V(8f, 14f), Low = 0.02f };
        _bareStride = _bareRest with { Torso = V(16f), Head = V(-6f), Low = 0f };
        K lips = _bareRest with { R = V(-108f, -38f), L = V(-104f, 38f), HR = V(-90f), Torso = V(-4f), Head = V(0f), A = 1f, LegL = -10f, LegR = 10f };
        K spit = lips with { Torso = V(12f), Head = V(-10f), At = V(0f, 0f, -0.03f), Snap = true };
        foreach (bool poison in new[] { false, true })
            Define(poison ? "BarePoison" : "BareBlow", new[]
            {
                _bareRest, lips with { T = 0.2f }, lips with { T = Fires - 0.04f, Torso = V(-14f), Head = V(6f) }, spit with { T = Fires + 0.02f },
                spit with { T = 0.7f, Snap = false }, lips with { T = 0.8f }, _bareRest with { T = 1.1f },
            }, (Fires, () => Blow(poison)));
        K cower = _bareRest with { R = V(-140f, -34f), L = V(-140f, 34f), HR = V(-215f, 0f, 30f), Torso = V(14f), Head = V(22f), Low = 0.08f, LegL = 0f, LegR = 0f };
        Define("BareDuck", new[] { _bareRest with { T = 0.2f }, cower with { T = 0.27f, At = V(0f, 0f, -0.1f), Snap = true }, cower with { T = 0.8f, At = V(0f, 0f, -0.1f) }, _bareRest with { T = 1.15f } });

        K shock = _bareRest with { R = V(-150f, 0f, 40f), L = V(-150f, 0f, -40f), HR = V(-170f, 0f, 60f), Torso = V(-8f), Head = V(-10f), LegL = 0f, LegR = 0f };
        Define("Burst", new[]
        {
            Rest, duck with { T = 0.2f }, duck with { T = Breaks }, shock with { T = Breaks + 0.05f }, shock with { T = 1.1f },
            _bareRest with { T = 1.4f, Head = V(16f, 26f) }, _bareRest with { T = 1.9f, Head = V(16f, 26f) },
            _bareRest with { T = 2.15f, Head = V(16f, -26f) }, _bareRest with { T = 2.7f, Head = V(16f, -26f) }, _bareRest with { T = 3f },
        }, (Breaks, () =>
        {
            Break(false);
            BossFx.Burst(World(0f, 0.4f, 0f), 16, 0.09f, Wood, 2.2f, 0.45f, 6f);
            BossFx.Puff(World(0f, 0.15f, 0f), 0.2f, 10);
        }));
    }

    static void Pipe(BlockFigure f, Transform on)
    {
        B(f, on, 0f, 0f, 0.1f, 0.09f, 0.09f, 0.52f, Bamboo);
        foreach (float z in new[] { -0.1f, 0.06f, 0.2f, 0.345f }) B(f, on, 0f, 0f, z, 0.108f, 0.108f, 0.035f, Knot);
        B(f, on, 0f, 0f, 0.36f, 0.056f, 0.056f, 0.012f, Dark);
    }

    // The barrel gone for good; long ago, and nothing of it lies about any more.
    public void Break(bool longAgo)
    {
        _bare = true;
        _since = longAgo ? 99f : 0f;
        Rest = _bareRest;
        Stride = _bareStride;
        Swing = 9f;
        LegSwing = 1f;
    }

    // A drum of three boxes across one another, middle at y.
    static void Round(BlockFigure f, Transform on, float radius, float y, float high, Color c)
    {
        B(f, on, 0f, y, 0f, radius * 2f, high, radius * 0.9f, c);
        B(f, on, 0f, y, 0f, radius * 1.56f, high - 0.008f, radius * 1.56f, c);
        B(f, on, 0f, y, 0f, radius * 0.9f, high - 0.016f, radius * 2f, c);
    }

    // A point, a shaft and a bright tuft, along +z; the poisoned one green, and dripping.
    static void Darts(Transform on, bool poison)
    {
        BlockFigure.Cube(on, V(0f, 0f, 0.02f), V(0.03f, 0.03f, 0.2f), poison ? VenomDark : WoodDark);
        BlockFigure.Cube(on, V(0f, 0f, 0.14f), V(0.05f, 0.05f, 0.07f), poison ? Venom : Point, shadow: false);
        BlockFigure.Cube(on, V(0f, 0f, -0.09f), V(0.1f, 0.1f, 0.07f), poison ? Venom : Tuft, shadow: false);
        BlockFigure.Cube(on, V(0f, 0f, -0.14f), V(0.14f, 0.14f, 0.045f), poison ? Venom : Tuft, shadow: false);
        if (!poison) return;
        BlockFigure.Cube(on, V(0f, -0.06f, 0.13f), V(0.03f, 0.07f, 0.03f), Venom, shadow: false);
        BlockFigure.Cube(on, V(0f, -0.09f, 0.02f), V(0.035f, 0.045f, 0.035f), Venom, shadow: false);
    }

    void Blow(bool poison)
    {
        Vector3 mouth = (_bare ? _blown : _pipe).TransformPoint(V(0f, 0f, 0.4f));
        BossFx.Puff(mouth, 0.09f, 8);
        if (poison) BossFx.Burst(mouth, 6, 0.045f, Venom, 0.8f, 0.35f, 5f);
        ThrownProp.Launch(mouth, Foe, 8f, 1f, F, poison ? Poisoned : Dart, Tall * 1.3f, tumble: false,
            trail: poison ? new Color(0.3f, 1f, 0.08f, 0.6f) : new Color(1f, 1f, 1f, 0.5f));
    }

    // Short quick steps under the barrel: the foot on the ground goes back just as fast as the ground does, the other comes
    // forward through the air.
    float March(float dt)
    {
        if (_carried <= 0f) return 0f;
        F.Body.localPosition = Vector3.zero;
        float leg = F.LegL.localPosition.y;
        _pace = Mathf.Repeat(_pace + F.Moving.magnitude * dt / (4f * leg * Mathf.Sin(Reach * Mathf.Deg2Rad) * Tall), 1f);
        for (int i = 0; i < 2; i++)
        {
            var one = i == 0 ? F.LegL : F.LegR;
            float p = Mathf.Repeat(_pace + i * 0.5f, 1f) * 2f, back = p < 1f ? p * 2f - 1f : 1f - 2f * Mathf.SmoothStep(0f, 1f, p - 1f);
            one.localPosition = V((i * 2 - 1) * Apart, leg + (p < 1f ? 0f : Lift * Mathf.Sin((p - 1f) * Mathf.PI)), 0f);
            one.localRotation = Quaternion.Euler(Reach * back * _carried, 0f, 0f);
        }
        return -Mathf.Sin(_pace * Mathf.PI * 2f);
    }

    // As in the middle of a fight, standing or on the march.
    public void Fight(bool marching = false)
    {
        InFight = true;
        _up = 0f;
        _carried = marching ? 1f : 0f;
    }

    static float Ramp(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - from) / (to - from)));

    void Clap()
    {
        _settle = 0f;
        BossFx.Puff(World(0f, High, 0.1f), 0.07f, 6);
    }

    protected override void Also(K now)
    {
        float dt = Time.deltaTime, t = Time.time;
        bool marching = Walking > 0f, blowing = Playing("Blow") || Playing("Poison") || Playing("BareBlow") || Playing("BarePoison");
        float was = _carried;
        _carried = marching ? Mathf.MoveTowards(_carried, 1f, dt * 8f) : Mathf.MoveTowards(_carried, 0f, dt * 12f);
        if (!_bare && was > 0f && _carried <= 0f)
        {
            _settle = 0f;
            BossFx.Puff(F.transform.position + V(0f, 0.04f), 0.13f, 9);
        }
        _settle += dt;
        float shake = Mathf.Sin(_settle * 42f) * Mathf.Max(0f, 1f - _settle / 0.35f);
        float side = _bare ? 0f : March(dt);   // -1 to 1: over which foot it is

        float slid = blowing ? Ramp(0.08f, 0.22f, Age) - Ramp(0.8f, 0.95f, Age) : 0f;
        float breath = blowing ? Ramp(0.2f, Fires - 0.04f, Age) - Ramp(Fires - 0.02f, Fires + 0.05f, Age) : 0f;
        float kick = blowing ? Ramp(Fires - 0.02f, Fires + 0.03f, Age) - Ramp(Fires + 0.05f, Fires + 0.22f, Age) : 0f;

        _barrel.localPosition = V(0f, (Carry + 0.03f * Mathf.Abs(side)) * _carried);
        _barrel.localRotation = Quaternion.Euler(5f * _carried - kick * 7f, 0f, side * -3.5f * _carried + shake * 4f);
        _barrel.localScale = V(1f + shake * 0.03f + breath * 0.13f, 1f - shake * 0.04f + breath * 0.04f, 1f + shake * 0.03f + breath * 0.13f);
        _pipe.gameObject.SetActive(!_bare && slid > 0f);
        _pipe.localPosition = V(0f, Hole, Slide * slid - 0.06f * kick);
        _barrel.gameObject.SetActive(!_bare);

        bool lying = _bare && _since < Lies + 0.3f;
        _lid.gameObject.SetActive(!_bare || lying);
        if (lying) Fly(_since += dt);
        else if (!_bare)
        {
            // The lid lies on the barrel till his head comes up under it.
            _up = Mathf.MoveTowards(_up, now.A > 0.5f && !InFight && _carried <= 0f ? 1f : 0f, dt * Ducks);
            F.Torso.localPosition = V(0f, Hip + Carry * _carried + Mathf.Lerp(Down, Up, Mathf.SmoothStep(0f, 1f, _up)), -0.08f * (1f - _up));
            F.Torso.localRotation = _barrel.localRotation;
            F.Head.localRotation *= Quaternion.Euler(0f, 38f * _up * Mathf.Clamp(Mathf.Sin(t * Mathf.PI / 4f) * 1.8f, -1f, 1f), 0f);
            Vector3 rim = _barrel.localPosition + _barrel.localRotation * V(0f, High * _barrel.localScale.y);
            Vector3 crown = F.Body.InverseTransformPoint(F.Head.TransformPoint(V(0f, 0.36f, 0.01f)));
            bool worn = _up > 0f && crown.y > rim.y;
            _lid.localPosition = worn ? crown : rim;
            _lid.localRotation = worn ? F.Torso.localRotation * F.Head.localRotation : _barrel.localRotation;
        }
        foreach (var stave in _staves) stave.gameObject.SetActive(lying);
        foreach (var hoop in _hoops) hoop.gameObject.SetActive(lying);
        bool lips = _bare && now.A > 0.9f;
        _held.gameObject.SetActive(!lips);
        _blown.gameObject.SetActive(lips);
        _blush.gameObject.SetActive(_bare);
        _cheeks.gameObject.SetActive(_bare && breath > 0.02f);
        _cheeks.localScale = V(1f, 1f, 1f) * (0.7f + 0.75f * breath);
        F.Head.gameObject.SetActive(_bare || _up > 0f);
        foreach (var part in new[] { F.ArmL, F.ArmR, F.Tail }) part.gameObject.SetActive(_bare);
    }

    // The staves fall open like a flower, the hoops drop round his feet and the lid comes down behind him.
    void Fly(float since)
    {
        float fall = Mathf.Clamp01(since / 0.4f), k = Mathf.Clamp01(since / 0.6f);
        Vector3 left = V(1f, 1f, 1f) * Mathf.Clamp(1f - (since - Lies) / 0.3f, 0.01f, 1f);
        foreach (var part in _staves) part.localScale = left;
        foreach (var part in _hoops) part.localScale = left;
        _lid.localScale = left;
        for (int i = 0; i < Staves; i++)
        {
            float turn = 360f * i / Staves;
            _staves[i].localPosition = Quaternion.Euler(0f, turn, 0f) * V(0f, 0.025f + i % 2 * 0.012f, 0.33f + 0.1f * fall);
            _staves[i].localRotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(90f * fall * fall, 0f, 0f);
        }
        for (int i = 0; i < 2; i++)
        {
            float drop = Mathf.Clamp01(since / (0.2f + i * 0.12f));
            _hoops[i].localPosition = V(0f, Mathf.Lerp(0.165f + i * 0.31f, 0.075f + i * 0.055f, drop * drop));
            _hoops[i].localRotation = Quaternion.Euler(0f, i * 20f, i * 5f * drop);
        }
        _lid.localPosition = V(0.15f * k, Mathf.Lerp(High, 0.05f, k * k) + 2.6f * k * (1f - k), -0.75f * k);
        _lid.localRotation = Quaternion.Euler(-360f * k, 0f, 0f);
    }
}
