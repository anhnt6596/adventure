using System;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Draft dogs: the mortar, the swordsman nobody has beaten, and the four assassins.

// A fat gunner under an upturned pot, his mortar a stew pot on a sled: on his back on the march, set down to fire. An
// enemy too near for it, he can only pull the pot down over himself.
sealed class MortarDog : Actor
{
    static readonly Color Fur = new Color(0.86f, 0.74f, 0.55f), Ear = new Color(0.2f, 0.09f, 0.04f);
    static readonly Color Overall = new Color(0.62f, 0.2f, 0.03f), Iron = new Color(0.055f, 0.06f, 0.075f), Rim = new Color(0.16f, 0.17f, 0.2f);
    static readonly Color Wood = new Color(0.42f, 0.2f, 0.07f), Flash = new Color(1f, 0.65f, 0.12f), Hole = new Color(0.008f, 0.008f, 0.01f);
    const float Fire = 1.25f;

    Transform _pot, _mortar, _barrel, _shell, _open, _shut;

    protected override void Lay(BlockFigure f)
    {
        const float girth = 1.5f;
        f.Frame(legs: Overall, feet: Ear, torso: Overall, sleeves: Fur, paws: Fur, girth: girth, stature: 0.75f, paw: 1.1f);
        B(f, f.Torso, 0f, f.Neck - 0.035f, 0f, 0.555f, 0.09f, 0.405f, Fur);
        Tail(f, Fur, Ear);
        f.Tail.localPosition = V(0f, 0.06f, -0.2f);
        var head = Head(f, Fur);
        foreach (int s in Sides) Floppy(f, head, s, Ear, 0.2f);
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.13f, 0.12f, White);
        B(f, head, 0f, 0.125f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        _open = f.Pivot("Open", head, Vector3.zero);
        _shut = f.Pivot("Shut", head, Vector3.zero);
        foreach (int s in Sides)
        {
            Eye(f, _open, s, 0.17f);
            B(f, _shut, s * 0.115f, 0.17f, 0.205f, 0.11f, 0.03f, 0.02f, Black, rz: s * 16f);
        }
        _pot = f.Pivot("Pot", head, V(0f, 0.25f));
        B(f, _pot, 0f, 0.015f, 0f, 0.575f, 0.045f, 0.515f, Rim);
        B(f, _pot, 0f, 0.17f, 0f, 0.54f, 0.28f, 0.48f, Iron);
        foreach (int s in Sides) B(f, _pot, s * 0.16f, 0.325f, 0f, 0.07f, 0.05f, 0.3f, Rim);   // the feet it stands on
        foreach (int s in Sides) B(f, _pot, s * 0.32f, 0.14f, 0f, 0.11f, 0.05f, 0.2f, Rim);

        _mortar = f.Pivot("Mortar", f.Body, Vector3.zero);
        B(f, _mortar, 0f, 0.045f, 0f, 0.44f, 0.09f, 0.4f, Wood);
        _barrel = f.Pivot("Barrel", _mortar, V(0f, 0.1f, 0f), V(22f));
        B(f, _barrel, 0f, 0.15f, 0f, 0.38f, 0.32f, 0.38f, Iron);
        B(f, _barrel, 0f, 0.325f, 0f, 0.45f, 0.06f, 0.45f, Rim);
        B(f, _barrel, 0f, 0.35f, 0f, 0.31f, 0.022f, 0.31f, Hole);
        foreach (int s in Sides) B(f, _barrel, s * 0.225f, 0.2f, 0f, 0.09f, 0.045f, 0.17f, Rim);
        _shell = f.Pivot("Shell", f.Body, Vector3.zero);
        B(f, _shell, 0f, 0f, 0f, 0.17f, 0.17f, 0.17f, Hole);
        B(f, _shell, 0f, 0.1f, 0f, 0.06f, 0.05f, 0.06f, Rim);

        Rest.R = V(-12f, 0f, 12f); Rest.L = V(-12f, 0f, -12f);
        Stride = Rest with { R = V(-95f, -25f), L = V(-95f, 25f), Torso = V(9f) };   // the paws up at the straps
        Swing = 8f;
        var ears = Rest with { R = V(-172f, 0f, 6f), L = V(-172f, 0f, -6f), Low = 0.09f, Torso = V(10f), B = 1f };
        Define("Fire", new[]
        {
            Rest,
            Rest with { T = 0.3f, R = V(-150f, 0f, 8f), Torso = V(-6f) },
            Rest with { T = 0.45f, R = V(-100f, -10f), Torso = V(14f), Snap = true },
            Rest with { T = 0.62f, R = V(-95f, -10f), Torso = V(12f) },
            ears with { T = 0.85f }, ears with { T = Fire },
            ears with { T = Fire + 0.07f, At = V(0f, 0f, -0.07f), Torso = V(-9f), A = 1f, Snap = true },
            ears with { T = Fire + 0.4f, At = V(0f, 0f, -0.03f) },
            Rest with { T = Fire + 0.8f },
        }, (Fire, Shoot));
        var hidden = Rest with { R = V(-165f, 0f, 20f), L = V(-165f, 0f, -20f), Low = 0.13f, Sunk = 0.17f, B = 1f };
        Define("Hide", new[]
        {
            Rest, Rest with { T = 0.2f, Torso = V(-12f), Low = -0.02f },
            hidden with { T = 0.42f, Snap = true }, hidden with { T = 1.3f },
            hidden with { T = 1.5f, Sunk = 0.05f, B = 0f }, hidden with { T = 2f, Sunk = 0.05f, B = 0f },
            hidden with { T = 2.1f, Snap = true }, hidden with { T = 3f }, Rest with { T = 3.4f },
        });
        // Flat on his back beside his gun, the pot rolling off his head.
        K flat = Still with { R = V(-100f, 0f, 50f), L = V(-100f, 0f, -50f), Torso = V(-90f), LegL = -82f, LegR = -70f, At = V(0f, 0f, -0.06f), B = 1f, A = 1f };
        Define("Die", new[]
        {
            Rest, Rest with { T = 0.3f }, Rest with { T = 0.4f, Torso = V(-12f), R = V(-60f, 0f, 60f), L = V(-60f, 0f, -60f) },
            flat with { T = 0.72f, Snap = true }, flat with { T = 0.8f, LegL = -95f, LegR = -88f }, flat with { T = 0.92f },
        });
    }

    void Shoot()
    {
        Vector3 mouth = _barrel.TransformPoint(V(0f, 0.4f));
        BossFx.Burst(mouth, 12, 0.13f, Flash, 1.6f, 0.25f);
        BossFx.Puff(mouth, 0.17f, 10);
        BattleShell.Launch(mouth, Target, 0.85f, 1f, 0.75f, Teams.Player, new Color(0.1f, 0.1f, 0.12f), F);
    }

    public void Landed()
    {
        BossFx.Burst(Target + Vector3.up * 0.1f, 18, 0.16f, Flash, 2.4f, 0.4f, 5f);
        BossFx.Puff(Target + Vector3.up * 0.15f, 0.3f, 14);
        Strike();
    }
    public const float LandsAt = Fire + 0.85f;

    protected override void Also(K now)
    {
        bool carried = Walking > 0f;
        _mortar.localPosition = carried ? V(0f, 0.27f, -0.43f) : V(0f, 0f, 0.56f);
        _mortar.localRotation = carried ? Quaternion.Euler(-24f, 0f, 0f) : Quaternion.identity;
        _mortar.localScale = V(1f, 1f, 1f) * (carried ? 0.9f : 1f);
        float kick = Playing("Fire") ? now.A : 0f;
        _barrel.localScale = V(1f + 0.12f * kick, 1f - 0.28f * kick, 1f + 0.12f * kick);
        bool dying = Playing("Die");
        float off = dying ? now.A : 0f;
        _pot.localPosition = V(0f, 0.25f - now.Sunk * 0.95f + off * 0.24f, off * 0.02f);
        _pot.localRotation = Quaternion.Euler(0f, off * 30f, 0f);
        if (dying && Age > 1.4f) F.Fade = Mathf.Clamp01(1f - (Age - 1.4f) / 0.4f);
        if (now.Sunk > 0.1f) F.Head.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 55f) * 1.5f);
        _open.gameObject.SetActive(now.B < 0.5f);
        _shut.gameObject.SetActive(now.B >= 0.5f);
        bool firing = Playing("Fire");
        float t = Age;
        _shell.gameObject.SetActive(firing && t < 0.72f);
        if (!firing) return;
        Vector3 paw = F.Body.InverseTransformPoint(F.Grip.TransformPoint(V(0f, -0.09f, 0.03f)));
        Vector3 mouth = F.Body.InverseTransformPoint(_barrel.TransformPoint(V(0f, 0.28f)));
        float k = Mathf.Clamp01((t - 0.44f) / 0.28f);
        _shell.localPosition = paw + (mouth - paw) * k + V(0f, 0.8f * k * (1f - k));
    }

    public void Begin() => Play("Fire");
}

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

    protected Transform Hooded(BlockFigure f, Color fur, Color hood, Color mask, Color eyes, float ears = 0.2f)
    {
        var head = Head(f, fur);
        B(f, head, 0f, 0.31f, -0.01f, 0.53f, 0.16f, 0.45f, hood);
        B(f, head, 0f, 0.16f, -0.14f, 0.52f, 0.3f, 0.2f, hood);
        B(f, head, 0f, 0.42f, -0.07f, 0.34f, 0.08f, 0.3f, hood);
        B(f, head, 0f, 0.37f, -0.27f, 0.17f, 0.15f, 0.12f, hood, rx: 20f);   // its point, fallen back
        B(f, head, 0f, 0.07f, 0.03f, 0.485f, 0.17f, 0.375f, mask);
        B(f, head, 0f, 0.075f, 0.255f, 0.22f, 0.13f, 0.12f, mask);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.115f, 0.195f, 0.206f, 0.115f, 0.05f, 0.02f, eyes, rz: s * 14f);
            B(f, head, s * 0.29f, 0.24f - ears * 0.5f, 0.05f, 0.055f, ears, 0.15f, fur, rz: s * 12f);
        }
        return head;
    }

    protected static void Dagger(BlockFigure f, Transform on, float length)
    {
        B(f, on, 0f, 0.005f, 0f, 0.045f, 0.13f, 0.045f, Night);
        B(f, on, 0f, -0.065f, 0f, 0.13f, 0.03f, 0.062f, Brass);
        B(f, on, 0f, -0.08f - length * 0.5f, 0f, 0.06f, length, 0.024f, Steel);
        B(f, on, 0f, -0.09f - length, 0f, 0.035f, 0.04f, 0.02f, Steel);
    }
}

// The small quick one: two daggers, never still.
class DaggerDog : AssassinDog
{
    protected virtual void Dress(BlockFigure f)
    {
        Color red = new Color(0.55f, 0.02f, 0.025f), fur = new Color(0.78f, 0.45f, 0.16f);
        f.Frame(legs: Night, feet: fur, torso: Night, sleeves: Night, paws: fur, girth: 0.95f, stature: 0.85f, paw: 1.32f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.37f, 0.06f, 0.27f, red);
        Tail(f, fur, White);
        Hooded(f, fur, red, Night, White);
        LeftGrip();
        Dagger(f, f.Grip, 0.24f);
        Dagger(f, GripL, 0.24f);
    }

    protected override void Lay(BlockFigure f)
    {
        Dress(f);
        Rest = Rest with { R = V(-52f, 18f), L = V(-62f, -14f), HR = V(-118f, -18f), HL = V(-108f, 16f), Torso = V(12f), Head = V(-10f), Low = 0.05f };
        Stride = Rest with { R = V(38f, 0f, 16f), L = V(38f, 0f, -16f), HR = V(70f, 12f), HL = V(70f, -12f), Torso = V(22f), Head = V(-16f), Low = 0f };
        Swing = 14f;
        K right = Rest with { R = V(-88f, -10f), HR = V(-90f, -4f), L = V(20f, 0f, -24f), HL = V(-70f, -10f), Torso = V(14f, -28f), Head = V(-8f, 26f), At = V(0f, 0f, 0.13f), LegL = 20f, LegR = -30f, Snap = true };
        K left = Rest with { L = V(-88f, 10f), HL = V(-90f, 4f), R = V(20f, 0f, 24f), HR = V(-70f, 10f), Torso = V(14f, 28f), Head = V(-8f, -26f), At = V(0f, 0f, 0.13f), LegL = -30f, LegR = 20f, Snap = true };
        Define("Stab", new[] { Rest, left with { T = 0.1f, At = V(0f, 0f, -0.04f), Snap = false }, right with { T = 0.18f }, right with { T = 0.24f }, left with { T = 0.38f }, left with { T = 0.44f }, Rest with { T = 0.6f } },
            (0.17f, Strike1), (0.37f, Strike1));
        // A flurry: eight thrusts, the last with both.
        var keys = new System.Collections.Generic.List<K> { Rest, Rest with { T = 0.35f, Low = 0.11f, At = V(0f, 0f, -0.1f), R = V(40f, 0f, 20f), L = V(40f, 0f, -20f), HR = V(-80f), HL = V(-80f) } };
        var hits = new System.Collections.Generic.List<(float, Action)>();
        for (int i = 0; i < 8; i++)
        {
            float t = 0.45f + i * 0.09f;
            keys.Add((i % 2 == 0 ? right : left) with { T = t });
            hits.Add((t, () => { Strike(); Vector3 at = World(0f, 0.55f, 0.5f) + UnityEngine.Random.insideUnitSphere * 0.1f; BossFx.Beam(at, at + Vector3.forward * 0.3f, 0.02f, Slash, 0.12f); }));
        }
        keys.Add(Rest with { T = 1.32f, Torso = V(-12f), R = V(-140f, 10f), L = V(-140f, -10f), HR = V(-190f), HL = V(-190f), At = V(0f, 0.08f, 0.05f) });
        keys.Add(Rest with { T = 1.42f, Torso = V(28f), R = V(-74f, -8f), L = V(-74f, 8f), HR = V(-72f, -8f), HL = V(-72f, 8f), At = V(0f, 0f, 0.16f), Snap = true });
        keys.Add(Rest with { T = 1.62f, Torso = V(28f), R = V(-74f, -8f), L = V(-74f, 8f), HR = V(-72f, -8f), HL = V(-72f, 8f), At = V(0f, 0f, 0.16f) });
        keys.Add(Rest with { T = 1.95f });
        hits.Add((1.41f, () => { Strike(); BossFx.Burst(Target + Vector3.up * 0.3f, 8, 0.05f, Slash, 1.6f, 0.25f); }));
        Define("Flurry", keys.ToArray(), hits.ToArray());
    }
    void Strike1() => Strike();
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

// The one with nothing to lose: bandages, a cleaver bigger than he is; the worse he is hurt the harder he breathes and
// the faster he swings, and he gets up once more.
class DesperateDog : AssassinDog
{
    static readonly Color Bandage = new Color(0.88f, 0.82f, 0.68f), Blood = new Color(0.5f, 0.02f, 0.015f), Hot = new Color(1f, 0.08f, 0.02f);
    float _hurt;
    float _puff;
    public void Hurt() => _hurt = 1f;

    protected virtual void Dress(BlockFigure f)
    {
        Color fur = new Color(0.16f, 0.14f, 0.15f);
        f.Frame(legs: Night, feet: fur, torso: Bandage, sleeves: fur, paws: Bandage, girth: 1.15f, stature: 1.05f, paw: 1.35f);
        B(f, f.Torso, 0f, 0.2f, 0f, 0.434f, 0.04f, 0.32f, PaperDark, rz: 14f);
        B(f, f.Torso, 0f, 0.1f, 0f, 0.428f, 0.035f, 0.314f, PaperDark, rz: -10f);
        B(f, f.Torso, 0.09f, 0.23f, 0.157f, 0.12f, 0.09f, 0.022f, Blood);
        B(f, f.ArmL, 0f, -0.1f, 0f, 0.145f, 0.09f, 0.172f, Bandage);
        Tail(f, fur, Bandage);
        var head = Hooded(f, fur, Night, Bandage, Hot);
        B(f, head, 0.13f, 0.4f, 0.17f, 0.12f, 0.1f, 0.12f, fur, rz: 20f);   // a tear in the hood

        B(f, f.Grip, 0f, 0.02f, 0f, 0.055f, 0.34f, 0.055f, Leather);
        B(f, f.Grip, 0f, -0.17f, 0f, 0.13f, 0.04f, 0.125f, Night);
        B(f, f.Grip, 0f, -0.5f, 0.07f, 0.045f, 0.64f, 0.24f, Steel);
        B(f, f.Grip, 0f, -0.5f, 0.2f, 0.022f, 0.63f, 0.05f, White);
        B(f, f.Grip, 0f, -0.7f, 0f, 0.062f, 0.09f, 0.062f, Night);
    }

    protected override void Lay(BlockFigure f)
    {
        Dress(f);
        // The cleaver up at his shoulder; dragged behind as he runs; swung, both paws on it.
        Rest = Rest with { R = V(-48f, 0f, 26f), L = V(-14f, 0f, -14f), HR = V(-198f, 0f, 22f), Torso = V(10f), Head = V(-4f) };
        Stride = Rest with { R = V(38f, 0f, 18f), HR = V(62f, 20f), Torso = V(18f), Head = V(-10f) };
        Swing = 10f;
        Blow("Chop", 1f);
        Blow("Frenzy", 0.5f);
        K down = Rest with { R = V(-46f, 14f), HR = V(-62f, 20f), L = V(-38f, -8f), Torso = V(52f), Head = V(18f), Low = 0.16f, LegL = -48f, LegR = 40f };
        Define("Rise", new[]
        {
            Rest, Rest with { T = 0.35f, Torso = V(-16f), Head = V(-14f), R = V(10f, 0f, 30f), At = V(0f, 0f, -0.1f) },
            down with { T = 0.6f, Snap = true }, down with { T = 1.3f, Torso = V(56f), Head = V(24f) },
            down with { T = 1.45f, Torso = V(48f) }, down with { T = 1.6f, Torso = V(54f) },
            Rest with { T = 2.1f, R = V(-20f, 0f, 60f), HR = V(-60f, 60f), L = V(-20f, 0f, -60f), Torso = V(-18f), Head = V(-18f), LegL = -14f, LegR = 14f },
            Rest with { T = 2.7f, R = V(-20f, 0f, 60f), HR = V(-60f, 60f), L = V(-20f, 0f, -60f), Torso = V(-18f), Head = V(-18f), LegL = -14f, LegR = 14f },
            Rest with { T = 3f },
        }, (0.32f, () => F.Flash()), (0.6f, () => BossFx.Puff(F.transform.position + V(0f, 0.05f, 0.2f), 0.12f, 8)),
           (2f, () => { _hurt = 1f; BossFx.Burst(World(0f, 0.6f, 0f), 14, 0.07f, Hot, 1.6f, 0.35f); }));
    }

    void Blow(string name, float pace)
    {
        K up = Rest with { R = V(-150f, 14f), HR = V(-215f, 14f), L = V(-150f, 26f), Torso = V(-18f), Head = V(8f), LegL = -20f, LegR = 18f };
        K land = Rest with { R = V(-62f, -10f), HR = V(-62f, -6f), L = V(-62f, 24f), Torso = V(30f), Head = V(-20f), At = V(0f, 0f, 0.14f), LegL = -38f, LegR = 34f, Snap = true };
        Define(name, new[] { Rest, up with { T = 0.55f * pace }, land with { T = 0.55f * pace + 0.09f }, land with { T = 0.95f * pace }, Rest with { T = 1.35f * pace } },
            (0.55f * pace + 0.08f, () =>
            {
                Cut(World(0f, 0.62f, 0.12f), F.transform.rotation * Quaternion.Euler(0f, 0f, 90f), 0.85f * Tall, 120f, Slash, 0.09f);
                Strike();
            }));
    }

    protected override void Also(K now)
    {
        float breath = Mathf.Sin(Time.time * Mathf.Lerp(3f, 17f, _hurt));
        F.Torso.localScale = V(1f + breath * Mathf.Lerp(0.008f, 0.03f, _hurt), 1f + breath * Mathf.Lerp(0.005f, 0.02f, _hurt), 1f + breath * Mathf.Lerp(0.01f, 0.045f, _hurt));
        if (_hurt <= 0f) return;
        _puff -= Time.deltaTime;
        if (_puff > 0f) return;
        _puff = 0.37f;   // steam at each breath out
        BossFx.Bit(F.Head.TransformPoint(V(0f, 0.1f, 0.36f)), Vector3.one * 0.05f, White, F.transform.forward * 0.4f + Vector3.up * 0.25f, 0.35f, 0f, 90f, 1.2f);
    }
}

// The same four in another guise: dogs of the island with a trade each, fighting as the ones above do.

// The cook: a hat as tall as his head, two cleavers.
sealed class ChefDog : DaggerDog
{
    protected override void Dress(BlockFigure f)
    {
        Color fur = new Color(0.62f, 0.27f, 0.07f), cloth = new Color(0.95f, 0.94f, 0.9f), shade = new Color(0.72f, 0.74f, 0.78f), trousers = new Color(0.1f, 0.12f, 0.17f);
        f.Frame(legs: trousers, feet: Black, torso: cloth, sleeves: cloth, paws: fur, girth: 1.1f, stature: 0.85f, paw: 1.3f);
        B(f, f.Torso, 0f, f.Neck - 0.03f, 0f, 0.43f, 0.08f, 0.33f, Red);
        B(f, f.Torso, 0f, 0.02f, 0f, 0.42f, 0.09f, 0.31f, cloth);   // the apron, below the jacket
        foreach (int s in Sides) B(f, f.Torso, s * 0.07f, 0.2f, 0.146f, 0.035f, 0.035f, 0.02f, Black);
        Tail(f, fur, fur);
        var head = Head(f, fur);
        foreach (int s in Sides) { Eye(f, head, s, 0.17f); Floppy(f, head, s, Leather, 0.22f); B(f, head, s * 0.115f, 0.25f, 0.21f, 0.12f, 0.04f, 0.03f, Leather, rz: s * 14f); }
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.12f, 0.12f, Cream);
        B(f, head, 0f, 0.12f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        foreach (int s in Sides) B(f, head, s * 0.09f, 0.075f, 0.32f, 0.14f, 0.045f, 0.04f, Black, rz: -s * 14f);   // a moustache
        B(f, head, 0f, 0.36f, 0f, 0.47f, 0.13f, 0.41f, cloth);
        B(f, head, 0f, 0.49f, 0f, 0.39f, 0.16f, 0.34f, shade);
        B(f, head, 0f, 0.63f, 0f, 0.54f, 0.17f, 0.48f, cloth);
        B(f, head, 0.02f, 0.73f, -0.01f, 0.4f, 0.07f, 0.35f, cloth);
        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, 0.005f, 0f, 0.05f, 0.16f, 0.05f, Leather);
            B(f, paw, 0f, -0.2f, 0.05f, 0.03f, 0.25f, 0.19f, Steel);
            B(f, paw, 0f, -0.2f, 0.15f, 0.016f, 0.245f, 0.03f, White);
        }
    }
}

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

// The old salt with a wooden leg: an anchor for a weapon, and not much left to lose.
sealed class PegDog : DesperateDog
{
    protected override void Dress(BlockFigure f)
    {
        Color fur = new Color(0.42f, 0.4f, 0.4f), beard = new Color(0.9f, 0.9f, 0.87f), stripe = new Color(0.03f, 0.11f, 0.4f), iron = new Color(0.1f, 0.11f, 0.13f), wood = new Color(0.42f, 0.2f, 0.07f);
        f.Frame(legs: Black, feet: Black, torso: White, sleeves: fur, paws: fur, girth: 1.2f, stature: 1f, paw: 1.3f);
        for (int i = 0; i < 3; i++) B(f, f.Torso, 0f, 0.07f + i * 0.095f, 0f, 0.445f, 0.045f, 0.325f, stripe);
        B(f, f.Torso, 0f, 0.0f, 0f, 0.455f, 0.07f, 0.335f, Black);
        B(f, f.Torso, 0f, 0.0f, 0.165f, 0.1f, 0.085f, 0.025f, Brass);
        foreach (Transform old in f.LegR) old.gameObject.SetActive(false);
        B(f, f.LegR, 0f, -0.045f, 0f, 0.17f, 0.09f, 0.19f, Black);
        B(f, f.LegR, 0f, -0.16f, 0f, 0.09f, 0.2f, 0.09f, new Color(0.72f, 0.42f, 0.16f));
        Tail(f, fur, beard);
        var head = Head(f, fur);
        foreach (int s in Sides) Floppy(f, head, s, iron, 0.22f);
        Eye(f, head, 1, 0.18f);
        B(f, head, -0.115f, 0.18f, 0.206f, 0.14f, 0.13f, 0.03f, Black);
        B(f, head, 0f, 0.225f, 0.005f, 0.475f, 0.03f, 0.402f, Black, rz: -12f);   // the patch's string
        B(f, head, 0.12f, 0.255f, 0.215f, 0.15f, 0.05f, 0.05f, beard, rz: 14f);
        B(f, head, 0f, 0.08f, 0.25f, 0.26f, 0.12f, 0.12f, beard);
        B(f, head, 0f, 0.125f, 0.32f, 0.1f, 0.06f, 0.04f, Black);
        B(f, head, 0f, -0.03f, 0.235f, 0.36f, 0.13f, 0.09f, beard);
        B(f, head, 0f, -0.12f, 0.24f, 0.2f, 0.09f, 0.07f, beard);
        B(f, head, 0f, 0.34f, 0f, 0.5f, 0.12f, 0.43f, Red);
        B(f, head, 0f, 0.42f, -0.01f, 0.4f, 0.05f, 0.34f, Red);
        B(f, head, -0.26f, 0.28f, -0.14f, 0.07f, 0.2f, 0.1f, Red, rz: -24f);

        B(f, f.Grip, 0f, -0.24f, 0f, 0.076f, 0.76f, 0.076f, iron);
        B(f, f.Grip, 0f, -0.02f, 0f, 0.1f, 0.16f, 0.1f, Leather);
        B(f, f.Grip, 0f, 0.15f, 0f, 0.17f, 0.05f, 0.05f, iron);
        B(f, f.Grip, 0f, -0.17f, 0f, 0.36f, 0.06f, 0.06f, wood);
        foreach (int s in Sides)   // the arms lie in the plane of the swing, so that a fluke lands first
        {
            B(f, f.Grip, 0f, -0.6f, s * 0.1f, 0.082f, 0.09f, 0.21f, iron, rx: s * 14f);
            B(f, f.Grip, 0f, -0.53f, s * 0.24f, 0.078f, 0.09f, 0.18f, iron, rx: s * 48f);
            B(f, f.Grip, 0f, -0.46f, s * 0.285f, 0.18f, 0.15f, 0.05f, iron, rx: -s * 24f);
        }
    }
}

static class Turning
{
    public static float eulerY(this Transform t) => t.rotation.eulerAngles.y;
}
