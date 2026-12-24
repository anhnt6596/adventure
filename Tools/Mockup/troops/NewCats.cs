using System;
using System.Collections.Generic;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Draft cats to stand in for four of the game's older ones: the javelin thrower, the balloonist, the sumo wrestler and
// the crossbow hunter.
abstract class DraftCat : Actor
{
    protected static readonly Color CatRed = new Color(0.72f, 0.03f, 0.03f), Pink = new Color(1f, 0.45f, 0.5f), Bone = new Color(0.95f, 0.92f, 0.8f);
    protected readonly Transform[] Tails = new Transform[5];
    protected float Curl = 26f;

    // A block of a head with its ears, eyes and muzzle; face: how far ahead its front is.
    protected static Transform CatHead(BlockFigure f, Color fur, Color ear, Color eye, Color muzzle, float width = 0.48f, float apart = 0.155f, float earSize = 1f)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, 0.01f, width, 0.36f, 0.4f, fur);
        foreach (int s in Sides)
        {
            var e = f.Pivot("Ear", head, V(s * apart, 0.35f, -0.02f));
            e.localScale = Vector3.one * earSize;
            B(f, e, 0f, 0.045f, 0f, 0.14f, 0.1f, 0.09f, ear);
            B(f, e, 0f, 0.12f, 0f, 0.07f, 0.07f, 0.065f, ear);
        }
        B(f, head, 0f, 0.09f, 0.23f, 0.21f, 0.11f, 0.06f, muzzle);
        B(f, head, 0f, 0.135f, 0.26f, 0.07f, 0.04f, 0.025f, Pink);
        return head;
    }

    protected static void CatEye(BlockFigure f, Transform on, int s, Color eye, float apart = 0.12f)
    {
        B(f, on, s * apart, 0.215f, 0.215f, 0.11f, 0.11f, 0.02f, eye);
        B(f, on, s * apart * 0.95f, 0.215f, 0.224f, 0.038f, 0.095f, 0.018f, Black);
    }

    protected void LongTail(BlockFigure f, float back, float thick, Color fur, Color end)
    {
        Transform on = f.Torso;
        for (int i = 0; i < Tails.Length; i++)
        {
            on = Tails[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.05f, back) : V(0f, 0f, -0.125f));
            B(f, on, 0f, 0f, -0.065f, thick - i * 0.004f, thick - i * 0.004f, 0.145f, i < 3 ? fur : end);
        }
    }

    protected override void Also(K now)
    {
        for (int i = 0; i < Tails.Length && Tails[i] != null; i++)
            Tails[i].localRotation = Quaternion.Euler((i == 0 ? 18f : Curl) + Mathf.Sin(Time.time * 3f - i) * 5f, Mathf.Sin(Time.time * 2f - i * 0.8f) * 9f, 0f);
    }

    // The bones of a whole fish, a body's length, its head the way a grip points (down, before it is turned).
    protected static void FishSpear(Action<Vector3, Vector3, Color> box)
    {
        box(V(0f, -0.41f), V(0.2f, 0.19f, 0.09f), Bone);
        box(V(0f, -0.53f), V(0.12f, 0.08f, 0.07f), Bone);
        box(V(0.045f, -0.43f), V(0.055f, 0.055f, 0.105f), Black);
        box(V(-0.045f, -0.43f), V(0.055f, 0.055f, 0.105f), Black);
        box(V(0f, 0.02f), V(0.045f, 0.72f, 0.045f), Bone);
        for (int i = 0; i < 4; i++) box(V(0f, -0.23f + i * 0.125f), V(0.34f - i * 0.055f, 0.045f, 0.04f), Bone);
        for (int s = -1; s <= 1; s += 2) box(V(s * 0.07f, 0.4f), V(0.085f, 0.13f, 0.042f), Bone);
    }
}

// Tall, thin and proud, dark at every end, a fish's whole skeleton for a javelin.
sealed class SiameseCat : DraftCat
{
    static readonly Color Coat = new Color(1f, 0.8f, 0.55f), Warm = new Color(0.62f, 0.38f, 0.2f), Point = new Color(0.27f, 0.125f, 0.065f), Blue = new Color(0.12f, 0.75f, 1f);
    Transform _spear;
    // Its skill: one great throw through the whole file of them.
    const float Leaves = 1.36f, Flies = 7f, Great = 1.75f;
    readonly BlockFigure[] _file = new BlockFigure[3];
    static Vector3 Place(int i) => V(0f, 0f, 1.3f + i * 0.667f);
    static float Struck(int i) => Leaves + (Place(i).z - 0.3f) / Flies;

    public void Line()
    {
        for (int i = 0; i < _file.Length; i++) _file[i] = Foil(Place(i), TroopFigure.BoneDog, 0.5f);
    }

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Warm, feet: Point, torso: Coat, sleeves: Coat, paws: Point, girth: 0.78f, stature: 1.45f, paw: 1.45f);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.215f, 0f, 0.1f, 0.12f, 0.115f, Warm);   // the coat darkens towards the paws
        B(f, f.Torso, 0f, f.Neck - 0.035f, 0f, 0.31f, 0.085f, 0.235f, CatRed);
        B(f, f.Torso, 0f, f.Neck - 0.09f, 0.115f, 0.085f, 0.085f, 0.06f, new Color(0.95f, 0.58f, 0.05f));
        LongTail(f, -0.09f, 0.065f, Warm, Point);
        var head = CatHead(f, Coat, Point, Blue, Point, 0.42f, 0.15f, 1.3f);
        B(f, head, 0f, 0.1f, 0.205f, 0.29f, 0.15f, 0.024f, Warm);   // darker round the muzzle and up the nose
        B(f, head, 0f, 0.21f, 0.205f, 0.075f, 0.13f, 0.02f, Warm);
        foreach (int s in Sides) CatEye(f, head, s, Blue, 0.1f);

        _spear = f.Pivot("Spear", f.Grip, V(0f, 0f, 0f), V(0f, 50f));
        FishSpear((c, s, col) => f.Box(_spear, c, s, col));

        // Stood up beside him like a lance.
        Rest = Rest with { R = V(-52f, 0f, 26f), HR = V(-168f, -30f), L = V(-4f, 0f, -14f), Yaw = 8f, Head = V(0f, -6f) };
        Stride = Rest with { R = V(-54f, 0f, 24f), HR = V(-150f, -20f), Torso = V(5f), Yaw = 0f };
        Swing = 6f;
        K drawn = Rest with { R = V(-196f, 0f, 30f), HR = V(-97f, 4f), L = V(-88f, 12f), Torso = V(-12f, 30f), Head = V(8f, -28f), Yaw = 0f, LegL = -26f, LegR = 22f, At = V(0f, 0f, -0.06f) };
        K thrown = Rest with { R = V(-62f, -18f), HR = V(-70f, -10f), L = V(38f, 0f, -20f), Torso = V(26f, -28f), Head = V(-18f, 24f), Yaw = 0f, LegL = -34f, LegR = 40f, At = V(0f, 0f, 0.12f), Snap = true };
        Define("Throw", new[]
        {
            Rest, drawn with { T = 0.3f }, drawn with { T = 0.38f }, thrown with { T = 0.48f }, thrown with { T = 0.6f },
            Rest with { T = 0.8f, R = V(40f, 0f, 14f), HR = V(-20f, 0f) }, Rest with { T = 1.02f }, Rest with { T = 1.1f },
        }, (0.44f, () => ThrownProp.Launch(World(0.2f, 0.95f, 0.3f), Foe, 9f, 1f, F,
            t => FishSpear((c, s, col) => BlockFigure.Cube(t, V(c.x, c.z, -c.y), V(s.x, s.z, s.y), col)), Tall, tumble: false, trail: new Color(1f, 1f, 1f, 0.6f))));

        // Held up overhead while it grows, a skip ahead, and gone. A is how much it has grown.
        K up = Rest with { R = V(-172f, 0f, 10f), HR = V(-180f, 0f), L = V(-150f, 0f, -24f), Torso = V(-8f), Head = V(-22f), Yaw = 0f };
        K aim = drawn with { A = 1f, Torso = V(-20f, 34f), Low = 0.04f };
        K far = thrown with { A = 1f, Torso = V(34f, -30f), At = V(0f, 0f, 0.3f) };
        Define("Pierce", new[]
        {
            Rest, up with { T = 0.28f }, up with { T = 0.42f }, up with { T = 0.78f, A = 1f }, aim with { T = 1.02f }, aim with { T = 1.2f },
            aim with { T = 1.28f, At = V(0f, 0.14f, 0.14f) }, far with { T = Leaves + 0.03f }, far with { T = 1.7f },
            Rest with { T = 1.95f, R = V(40f, 0f, 14f), HR = V(-20f, 0f) }, Rest with { T = 2.2f }, Rest with { T = 3.2f },
        },
        (0.6f, () => BossFx.Burst(World(0.1f, 1.35f, 0f), 9, 0.05f, Blue, 1.1f, 0.4f)),
        (Leaves, () =>
        {
            BossFx.Shape(V(0f, 0.36f, 0.3f), t =>
            {
                t.localScale = Vector3.one * Tall * Great;
                FishSpear((c, s, col) => BlockFigure.Cube(t, V(c.x, c.z, -c.y), V(s.x, s.z, s.y), col));
                foreach (int s in Sides) BlockFigure.Cube(t, V(s * 0.1f, 0f, -0.75f), V(0.025f, 0.025f, 0.7f), Blue, default, false);
            }, V(0f, 0f, Flies), 0.5f);
        }),
        (Struck(0), () => Hit(0)), (Struck(1), () => Hit(1)), (Struck(2), () => Hit(2)));
    }

    protected override void Also(K now)
    {
        base.Also(now);
        bool piercing = Playing("Pierce");
        _spear.gameObject.SetActive(!Playing("Throw") && !piercing || Age < (piercing ? Leaves : 0.44f) || Age > (piercing ? 1.95f : 0.8f));   // another from behind his back
        _spear.localScale = Vector3.one * (piercing && Age < Leaves ? Mathf.Lerp(1f, Great, now.A) : 1f);
        if (piercing) for (int i = 0; i < _file.Length; i++) Tossed(_file[i], Place(i), Age - Struck(i), 0.12f, 0.3f);
    }

    void Hit(int i)
    {
        if (_file[i] == null) return;
        _file[i].Flash();
        HitSpark.Heavy(Place(i) + V(0f, 0.32f));
    }
}

// The game's own stick cat (Cat.BuildMelee) and the skill it has not got there: its stick is a scratching post, so it
// stands it up, sharpens its claws on it, and then knocks somebody out of the ranks with it.
sealed class StickCatSkill : Actor
{
    static readonly Color Sisal = new Color(0.72f, 0.5f, 0.24f);
    const float Hits = 1.78f;
    static readonly Vector3 FoeAt = V(0f, 0f, 0.72f);
    BlockFigure _foe;

    // f: standing as the game has it, which is where the move starts and ends.
    protected override void Lay(BlockFigure f)
    {
        _foe = Foil(FoeAt, TroopFigure.BoneDog, 0.5f);
        Rest = Rest with { R = f.ArmR.localEulerAngles, L = f.ArmL.localEulerAngles, HR = (f.ArmR.localRotation * f.Grip.localRotation).eulerAngles };
        Swing = 0f;
        K planted = Rest with { R = V(-104f, -14f), HR = V(0f), L = V(-112f, 22f), Torso = V(10f), Head = V(4f, 0f, 8f), LegL = -8f, LegR = 10f };
        K back = Rest with { R = V(-96f, 74f), HR = V(-112f, 118f), L = V(-70f, 40f), Torso = V(-4f, 38f), Head = V(4f, -34f), LegL = -26f, LegR = 24f, Low = 0.03f };
        K through = Rest with { R = V(-84f, -52f), HR = V(-88f, -78f), L = V(24f, 0f, -34f), Torso = V(12f, -44f), Head = V(2f, 34f), LegL = 24f, LegR = -26f, At = V(0f, 0f, 0.08f), Snap = true };
        var keys = new List<K> { Rest, planted with { T = 0.26f } };
        var events = new List<(float, Action)> { (0.26f, () => BossFx.Burst(World(0f, 0.03f, 0.36f), 6, 0.06f, new Color(0.62f, 0.52f, 0.34f), 0.9f, 0.3f, 5f)) };
        for (int i = 0; i < 5; i++)
        {
            float at = 0.34f + i * 0.17f;
            keys.Add(planted with { T = at, L = V(-122f, 22f), Head = V(-4f, 0f, 10f) });
            keys.Add(planted with { T = at + 0.09f, L = V(-62f, 22f), Head = V(8f, 0f, -4f), Low = 0.03f, Snap = true });
            events.Add((at + 0.05f, () => BossFx.Burst(World(0f, 0.4f, 0.34f), 5, 0.045f, Sisal, 1.3f, 0.35f, 5f)));
        }
        keys.AddRange(new[]
        {
            back with { T = 1.42f }, back with { T = 1.66f, Low = 0.05f }, through with { T = Hits + 0.04f }, through with { T = 2.1f },
            Rest with { T = 2.4f }, Rest with { T = 3.4f },
        });
        events.Add((Hits, () =>
        {
            _foe.Flash();
            HitSpark.Heavy(FoeAt + V(0f, 0.28f));
        }));
        events.Add((Hits + 0.5f, () => BossFx.Burst(FoeAt + V(0f, 0.04f, 1.33f), 10, 0.08f, new Color(0.62f, 0.52f, 0.34f), 1.3f, 0.35f, 5f)));
        Define("Homer", keys.ToArray(), events.ToArray());
    }

    protected override void Also(K now) { if (Playing("Homer")) Tossed(_foe, FoeAt, Age - Hits, 1.33f, 0.55f, 0.5f, 0.45f); }
}

// A round bomb with a cat's face, grinning at the thought of it. Killed, it holds its head and hops from foot to foot
// while the cord burns down.
sealed class FuseCat : DraftCat
{
    static readonly Color Iron = new Color(0.03f, 0.03f, 0.035f), Fur = new Color(0.07f, 0.07f, 0.085f), White = new Color(0.95f, 0.93f, 0.88f);
    static readonly Color Vest = new Color(0.8f, 0.07f, 0.04f), Yellow = new Color(1f, 0.78f, 0.05f), Cord = new Color(0.85f, 0.68f, 0.4f);
    const float Size = 1.12f, Swell = 0.3f;
    readonly Transform[] _cord = new Transform[4];
    Transform _face;
    float _lit = -1f, _spark;

    Vector3 _torsoAt;

    public void Light() { _lit = 0f; _torsoAt = V(0f, F.LegL.localPosition.y); Play("Panic"); }

    // The game poses nobody whose fuse is running: this one has to be, each frame of it, from the stand the game's walk
    // would have left.
    public void Burn()
    {
        if (F == null || _lit < 0f) return;
        F.Body.localPosition = Vector3.zero;
        F.Torso.localPosition = _torsoAt;
        F.Torso.localRotation = F.Head.localRotation = Quaternion.identity;
        F.Posing(F);
    }

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Vest, sleeves: Fur, paws: White, girth: 0.95f, stature: 0.85f, paw: 1.25f);
        LongTail(f, -0.12f, 0.06f, Fur, Fur);
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        var bomb = f.Pivot("Bomb", head, V(0f, 0.25f * Size));
        bomb.localScale = Vector3.one * Size;
        // A ball in steps: long and thin one way, broad and flat the other.
        const float l = 0.52f, m = 0.44f, s = 0.3f;
        foreach (var size in new[] { V(l, s, s), V(s, l, s), V(s, s, l), V(m, m, s * 1.02f), V(m, s * 1.02f, m), V(s * 1.02f, m, m), V(0.385f, 0.385f, 0.385f) })
            f.GlowBox(bomb, Vector3.zero, size, Iron);

        _face = f.Pivot("Face", bomb, Vector3.zero);
        foreach (int side in Sides)
        {
            var ear = f.Pivot("Ear", _face, V(side * 0.165f, 0.2f), V(0f, 0f, side * -14f));
            B(f, ear, 0f, 0.045f, 0f, 0.15f, 0.12f, 0.08f, Fur);
            B(f, ear, 0f, 0.13f, 0f, 0.08f, 0.07f, 0.06f, Fur);
            B(f, ear, 0f, 0.05f, 0.042f, 0.08f, 0.08f, 0.012f, Pink);
            // One eye wider than the other.
            float eye = side > 0 ? 0.145f : 0.115f;
            B(f, _face, side * 0.092f, 0.055f, 0.263f, eye, eye, 0.03f, Yellow);
            B(f, _face, side * 0.087f, 0.055f, 0.281f, 0.035f, 0.055f, 0.014f, Black);
        }
        B(f, _face, 0f, -0.075f, 0.268f, 0.25f, 0.1f, 0.05f, White);   // all teeth
        B(f, _face, 0f, -0.078f, 0.295f, 0.25f * 0.9f, 0.014f, 0.012f, Black);
        for (int i = -1; i <= 1; i++) B(f, _face, i * 0.06f, -0.078f, 0.294f, 0.012f, 0.075f, 0.012f, Black);
        B(f, _face, 0f, -0.012f, 0.29f, 0.06f, 0.035f, 0.03f, Pink);

        B(f, _face, 0f, 0.275f, 0f, 0.15f, 0.06f, 0.15f, new Color(0.42f, 0.44f, 0.5f));
        Transform on = f.Pivot("Fuse", _face, V(0f, 0.3f), V(0f, 0f, 8f));
        for (int i = 0; i < _cord.Length; i++)
        {
            on = _cord[i] = f.Pivot("Cord" + i, on, V(0f, i == 0 ? 0f : 0.065f), V(0f, 0f, i == 0 ? 0f : -24f));
            B(f, on, 0f, 0.034f, 0f, 0.042f, 0.075f, 0.042f, Cord);
        }
        f.Flame = f.Pivot("Flame", on, V(0f, 0.085f));
        f.Box(f.Flame, Vector3.zero, Vector3.one * 0.1f, new Color(1f, 0.42f, 0.05f), V(45f, 45f), shadow: false);
        f.Box(f.Flame, V(0f, 0.03f), V(0.05f, 0.15f, 0.05f), new Color(1f, 0.9f, 0.35f), shadow: false);

        Rest = Rest with { R = V(-14f, 0f, 26f), L = V(-14f, 0f, -26f), Torso = V(4f) };
        Stride = Rest with { R = V(-140f, 0f, 48f), L = V(-140f, 0f, -48f), Torso = V(8f) };   // arms up, all for it
        Swing = 10f;
        K high = Rest with { R = V(-165f, 10f), L = V(-165f, -10f), Torso = V(-12f), Head = V(-10f), At = V(0f, 0.05f) };
        K slap = Rest with { R = V(-62f, -14f), L = V(-62f, 14f), Torso = V(24f), Head = V(6f), At = V(0f, 0f, 0.09f), LegL = -20f, LegR = 24f, Snap = true };
        Define("Slap", new[] { Rest, high with { T = 0.26f }, high with { T = 0.34f }, slap with { T = 0.42f }, slap with { T = 0.54f }, Rest with { T = 0.8f }, Rest with { T = 1f } },
            (0.41f, () => Strike()));
        // Paws to its head, one foot and then the other, quicker and quicker.
        K held = Rest with { R = V(-150f, 0f, 48f), L = V(-150f, 0f, -48f), Torso = V(0f) };
        var keys = new List<K> { Rest };
        float at = 0.1f;
        for (int i = 0; at < 1.15f; i++, at += Mathf.Lerp(0.17f, 0.08f, at))
        {
            int side = i % 2 == 0 ? 1 : -1;
            keys.Add(held with { T = at, Torso = V(0f, 0f, side * 9f), Head = V(0f, side * 14f, side * 7f), LegL = side > 0 ? -44f : 4f, LegR = side > 0 ? 4f : -44f, At = V(0f, 0.045f) });
        }
        keys.Add(held with { T = 1.2f, Low = 0.05f });
        Define("Panic", keys.ToArray());
    }

    protected override void Also(K now)
    {
        base.Also(now);
        foreach (var part in _cord) part.localRotation = part == _cord[0] ? Quaternion.identity : Quaternion.Euler(0f, 0f, -24f + Mathf.Sin(Time.time * 5f) * 4f);
        if (_lit < 0f) return;
        _lit += Time.deltaTime;
        float k = Mathf.Clamp01(_lit / DeathBlast.FuseTime);
        _face.localScale = Vector3.one * (1f + Swell * k * k);   // out with the ball it is on
        // The cord goes from its end; the flame rides what is left of it.
        float left = (1f - k) * _cord.Length;
        for (int i = 0; i < _cord.Length; i++) _cord[i].GetChild(0).localScale = V(0.042f, Mathf.Max(0.001f, 0.075f * Mathf.Clamp01(left - i)), 0.042f);
        int top = Mathf.Min((int)left, _cord.Length - 1);
        F.Flame.position = _cord[top].TransformPoint(V(0f, 0.075f * Mathf.Clamp01(left - top)));
        if ((_spark += Time.deltaTime) < 0.06f) return;
        _spark = 0f;
        BossFx.Burst(F.Flame.position, 2, 0.035f, Yellow, 1f, 0.25f, 4f);
    }
}

// He hangs under a balloon made like a fish. Killed, it is the balloon that goes.
sealed class BalloonCat : DraftCat
{
    static readonly Color Fur = new Color(0.19f, 0.27f, 0.42f), Leather = new Color(0.32f, 0.13f, 0.04f), Lens = new Color(0.3f, 0.85f, 1f);
    static readonly Color Skin = new Color(0.92f, 0.2f, 0.03f), Fin = new Color(1f, 0.62f, 0.04f);
    public const float High = 0.8f, Tallness = 0.5f;
    const float Pops = 0.15f, Drops = 0.42f, Lands = 0.72f;
    Transform _balloon, _tail, _bone;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Fur, sleeves: Fur, paws: White, paw: 1.3f);
        B(f, f.Torso, 0f, 0.13f, 0.03f, 0.22f, 0.22f, 0.23f, White);
        B(f, f.Torso, 0f, 0.27f, 0f, 0.38f, 0.07f, 0.28f, Leather);   // what he hangs by
        LongTail(f, -0.11f, 0.075f, Fur, White);
        Curl = -4f;
        var head = CatHead(f, Fur, Fur, Fin, White);
        foreach (int s in Sides)
        {
            CatEye(f, head, s, Fin);
            B(f, head, s * 0.235f, 0.17f, -0.02f, 0.035f, 0.3f, 0.2f, Leather);
            B(f, head, s * 0.115f, 0.335f, 0.21f, 0.17f, 0.12f, 0.05f, Leather);
            B(f, head, s * 0.115f, 0.335f, 0.222f, 0.12f, 0.075f, 0.05f, Lens);
        }
        B(f, head, 0f, 0.345f, -0.01f, 0.5f, 0.07f, 0.42f, Leather);

        _balloon = f.Pivot("Balloon", f.Body, V(0f, 0.55f));
        foreach (int s in Sides) B(f, _balloon, s * 0.285f, 0.31f, 0f, 0.025f, 0.66f, 0.025f, Bone);
        var fish = f.Pivot("Fish", _balloon, V(0f, 0.92f));
        B(f, fish, 0f, 0f, 0f, 0.62f, 0.56f, 0.94f, Skin);
        B(f, fish, 0f, 0f, 0.02f, 0.78f, 0.44f, 0.7f, Skin);
        B(f, fish, 0f, 0f, 0f, 0.5f, 0.68f, 0.68f, Skin);
        B(f, fish, 0f, -0.06f, 0.48f, 0.24f, 0.13f, 0.06f, Fin);   // its lips
        B(f, fish, 0f, 0.38f, -0.08f, 0.06f, 0.14f, 0.36f, Fin);
        foreach (int s in Sides)
        {
            B(f, fish, s * 0.36f, 0.09f, 0.3f, 0.12f, 0.24f, 0.24f, White);
            B(f, fish, s * 0.37f, 0.09f, 0.345f, 0.125f, 0.13f, 0.17f, Black);
            B(f, fish, s * 0.45f, -0.1f, -0.08f, 0.2f, 0.05f, 0.22f, Fin, rz: s * -24f);
        }
        _tail = f.Pivot("FishTail", fish, V(0f, 0f, -0.45f));
        B(f, _tail, 0f, 0.1f, -0.15f, 0.07f, 0.17f, 0.34f, Fin, rx: 32f);
        B(f, _tail, 0f, -0.1f, -0.15f, 0.066f, 0.17f, 0.34f, Fin, rx: -32f);

        _bone = f.Pivot("Bone", f.Grip, V(0f, -0.03f));
        _bone.localScale = Vector3.one * 1.5f;
        FishBone.Build(_bone, Vector3.zero, (p, c, s, col) => f.Box(p, c, s, col));

        Rest = Rest with { R = V(-42f, 0f, 24f), HR = V(-60f), L = V(-24f, 0f, -34f), Head = V(8f), LegL = 14f, LegR = 6f };
        Stride = Rest with { Torso = V(16f), Head = V(-8f), R = V(-60f, 0f, 24f), HR = V(-70f), L = V(-60f, 0f, -24f) };
        Swing = 0f;
        Define("Throw", new[]
        {
            Rest, Rest with { T = 0.28f, R = V(-190f, 0f, 24f), HR = V(-200f), L = V(-80f, 0f, -20f), Torso = V(-14f, 20f), Head = V(18f, -18f), LegL = 34f, LegR = 24f },
            Rest with { T = 0.41f, R = V(-58f, -10f), HR = V(-50f), L = V(20f, 0f, -34f), Torso = V(24f, -20f), Head = V(0f, 16f), LegL = -20f, LegR = -30f, Snap = true },
            Rest with { T = 0.55f, R = V(-52f, -10f), HR = V(-46f), L = V(20f, 0f, -34f), Torso = V(20f, -20f), Head = V(4f, 16f), LegL = -10f, LegR = -20f }, Rest with { T = 0.95f }, Rest with { T = 1.2f },
        }, (0.38f, () => ThrownProp.Launch(_bone.position, Foe, 8f, 1f, F, t => FishBone.Build(t, Vector3.zero, (p, c, s, col) => BlockFigure.Cube(p, c, s, col)), Tall * 1.7f, trail: new Color(1f, 1f, 1f, 0.6f))));
        // A moment on nothing at all, then down on his face.
        K falls = Rest with { R = V(-165f, 0f, 38f), L = V(-165f, 0f, -38f), Head = V(-16f) };
        float down = -High / Tallness;
        Define("Die", new[]
        {
            Rest, Rest with { T = Pops }, falls with { T = Pops + 0.1f, At = V(0f, 0.05f) }, falls with { T = Drops }, falls with { T = Lands, At = V(0f, down), Snap = true },
            falls with { T = Lands + 0.09f, At = V(0f, down + 0.09f) }, falls with { T = Lands + 0.18f, At = V(0f, down), Snap = true },
        }, (Pops, Pop), (Lands, () =>
        {
            Vector3 at = World(0f, 0.4f, 0f); at.y = 0.04f;
            BossFx.Burst(at, 12, 0.08f, new Color(0.36f, 0.24f, 0.12f), 1.5f, 0.4f, 5f);
        }));
    }

    void Pop()
    {
        Vector3 at = World(0f, 1.47f, 0f);
        BossFx.Burst(at, 22, 0.13f, Skin, 3f, 0.55f, 5f);
        BossFx.Burst(at, 8, 0.1f, Fin, 2.4f, 0.55f, 5f);
    }

    protected override void Also(K now)
    {
        base.Also(now);
        float t = Time.time;
        bool dying = Playing("Die");
        _bone.gameObject.SetActive(!dying && (!Playing("Throw") || Age < 0.38f || Age > 0.75f));
        _balloon.gameObject.SetActive(!dying || Age < Pops);
        if (dying)
        {
            if (Age < Pops) { _balloon.localScale = Vector3.one * (1f + 0.12f * Age / Pops); return; }
            float over = Mathf.Clamp01((Age - Drops) / (Lands - Drops)), kick = Age < Lands ? Mathf.Sin(t * 34f) * 42f : 0f;
            F.LegL.localRotation = Quaternion.Euler(kick, 0f, 0f);
            F.LegR.localRotation = Quaternion.Euler(-kick, 0f, 0f);
            F.Body.localRotation *= Quaternion.Euler(88f * over, 0f, 0f);
            F.Body.localPosition += V(0f, 0.2f * over, -0.4f * over);
            if (Age > 1.35f) F.Fade = Mathf.Clamp01(1f - (Age - 1.35f) / 0.4f);
            return;
        }
        // The balloon rides the air and he swings below it, paddling when there is somewhere to go.
        float sway = Mathf.Sin(t * 1.7f);
        F.Body.localPosition += V(0f, 0.045f * Mathf.Sin(t * 2.3f));
        _balloon.localRotation = Quaternion.Euler(-9f * Walking + 2.5f * Mathf.Sin(t * 1.3f), 0f, 3.5f * sway);
        _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * (3f + 5f * Walking)) * 26f, 0f);
        float paddle = Mathf.Lerp(7f * Mathf.Sin(t * 2.1f), 30f * Mathf.Sin(t * 9f), Walking);
        F.LegL.localRotation = Quaternion.Euler(now.LegL + paddle, 0f, -4f);
        F.LegR.localRotation = Quaternion.Euler(now.LegR - paddle, 0f, 4f);
    }
}

// A wrestler: belly, belt and topknot. He lifts a leg to the side and brings it down, and the ground passes it on.
sealed class SumoCat : DraftCat
{
    static readonly Color Fur = new Color(0.86f, 0.34f, 0.04f), Stripe = new Color(0.42f, 0.12f, 0.015f), Cream = new Color(0.95f, 0.78f, 0.52f);
    const float Stomps = 0.6f;
    Transform _belly;
    int _side = 1;
    float _shook = 9f;

    protected override void Lay(BlockFigure f)
    {
        const float girth = 1.6f;
        f.Frame(legs: Fur, feet: Cream, torso: Fur, sleeves: Fur, paws: Cream, girth: girth, stature: 0.95f, paw: 1.35f);
        _belly = f.Pivot("Belly", f.Torso, V(0f, 0.17f, 0.1f));
        B(f, _belly, 0f, 0f, 0.08f, 0.52f, 0.27f, 0.32f, Cream);
        B(f, _belly, 0f, 0f, -0.06f, 0.67f, 0.25f, 0.36f, Fur);
        B(f, f.Torso, 0f, 0.015f, 0.01f, 0.62f, 0.12f, 0.47f, CatRed);
        B(f, f.Torso, 0f, -0.065f, 0.235f, 0.2f, 0.12f, 0.04f, CatRed);
        foreach (int s in Sides) B(f, f.Torso, s * 0.13f, 0.02f, -0.24f, 0.13f, 0.1f, 0.06f, CatRed, rz: s * 24f);   // its knot behind
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            B(f, arm, 0f, -0.08f, 0f, 0.19f, 0.04f, 0.222f, Stripe);
        LongTail(f, -0.2f, 0.1f, Fur, Stripe);
        var head = CatHead(f, Fur, Fur, Fin, Cream, 0.56f, 0.2f, 1.1f);
        foreach (int s in Sides)
        {
            CatEye(f, head, s, Fin, 0.135f);
            B(f, head, s * 0.135f, 0.265f, 0.222f, 0.17f, 0.05f, 0.036f, Stripe, rz: s * 17f);
            B(f, head, s * 0.2f, 0.075f, 0.2f, 0.17f, 0.13f, 0.07f, Cream);   // jowls
        }
        B(f, head, 0f, 0.37f, -0.03f, 0.23f, 0.05f, 0.34f, Black);
        B(f, head, 0f, 0.42f, -0.1f, 0.1f, 0.09f, 0.1f, Black);
        B(f, head, 0f, 0.47f, -0.03f, 0.13f, 0.06f, 0.21f, Black);

        Rest = Rest with { R = V(-22f, 0f, 30f), L = V(-22f, 0f, -30f), Low = 0.02f };
        Stride = Rest with { R = V(-14f, 0f, 40f), L = V(-14f, 0f, -40f) };
        Swing = 14f;
        // A: the leg lifted, to his side.
        K up = Rest with { A = 1f, R = V(-70f, 0f, 62f), L = V(-70f, 0f, -62f), Low = 0f, LegL = 0f, LegR = 0f };
        K down = Rest with { R = V(-62f, -16f, 14f), L = V(-62f, 16f, -14f), Torso = V(12f), Head = V(-9f), Low = 0.06f, LegL = 0f, LegR = 0f };
        Define("Stomp", new[]
        {
            Rest, up with { T = 0.36f }, up with { T = 0.48f, A = 1.06f }, down with { T = Stomps, Snap = true }, down with { T = 0.86f }, Rest with { T = 1.2f }, Rest with { T = 1.5f },
        }, (Stomps - 0.01f, Land), (1.45f, () => _side = -_side));
    }
    static readonly Color Fin = new Color(1f, 0.66f, 0.05f);

    void Land()
    {
        _shook = 0f;
        Strike();
        Vector3 ahead = F.transform.position + F.transform.forward * 0.42f, foot = World(_side * 0.18f, 0f, 0.1f);
        foot.y = 0.04f;
        BlastMark.Show(ahead, 0.35f * BattleWorld.Tile, new Color(0.75f, 0.55f, 0.35f));
        BossFx.Burst(foot, 14, 0.1f, new Color(0.36f, 0.24f, 0.12f), 2f, 0.4f, 5f);
    }

    protected override void Also(K now)
    {
        base.Also(now);
        _shook += Time.deltaTime;
        float step = Mathf.DeltaAngle(F.LegR.localEulerAngles.x, F.LegL.localEulerAngles.x) / 80f * Walking;
        Tip(step * 9f, step < 0f ? 0.16f : -0.16f);
        float quake = Mathf.Exp(-_shook * 5f) * Mathf.Sin(_shook * 30f) * 0.16f + step * 0.04f;
        _belly.localScale = V(1f + quake * 0.6f, 1f - quake, 1f + quake);
        foreach (int s in Sides) (s > 0 ? F.LegR : F.LegL).localPosition = V(s * (0.16f + (s == _side ? 0.13f * now.A : 0f)), Hip - now.Low);
        if (now.A <= 0.001f) return;
        var leg = _side > 0 ? F.LegR : F.LegL;
        leg.localRotation = Quaternion.Euler(-12f * now.A, 0f, _side * 74f * now.A);
        leg.localScale = V(1f, 1f + 0.4f * now.A, 1f);
        Tip(_side * 20f * now.A, _side * -0.16f);
    }

    // Leans him over the foot that stands at x.
    void Tip(float degrees, float x)
    {
        var turn = Quaternion.Euler(0f, 0f, degrees);
        F.Body.localPosition += V(x) - turn * V(x);
        F.Body.localRotation *= turn;
    }
}

// The hunter in the feathered hat. One eye shut to aim, then his foot on the bow and both paws on the string.
sealed class HunterCat : DraftCat
{
    static readonly Color Fur = new Color(0.4f, 0.19f, 0.07f), Cream = new Color(0.93f, 0.8f, 0.58f), Green = new Color(0.03f, 0.24f, 0.07f), GreenDark = new Color(0.015f, 0.12f, 0.035f);
    static readonly Color Stock = new Color(0.2f, 0.075f, 0.02f), Limb = new Color(0.98f, 0.6f, 0.06f), Cord = new Color(0.95f, 0.92f, 0.85f), Steel = new Color(0.55f, 0.65f, 0.78f), Yellow = new Color(0.8f, 0.95f, 0.15f);
    const float Fires = 0.45f, Reach = 0.4f;
    readonly Transform[] _limbs = new Transform[2], _strings = new Transform[2];
    Transform _bow, _bolt, _open, _shut;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: Stock, torso: Green, sleeves: Fur, paws: Cream, paw: 1.3f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.38f, 0.06f, 0.28f, Stock);
        B(f, f.Torso, 0f, f.Neck - 0.04f, 0f, 0.52f, 0.11f, 0.34f, GreenDark);   // a short cape
        LongTail(f, -0.11f, 0.08f, Fur, Cream);
        var head = CatHead(f, Fur, Fur, Yellow, Cream, 0.48f, 0.2f);
        CatEye(f, head, 1, Yellow);
        _open = f.Pivot("Open", head, Vector3.zero);
        _shut = f.Pivot("Shut", head, Vector3.zero);
        CatEye(f, _open, -1, Yellow);
        B(f, _shut, -0.12f, 0.21f, 0.212f, 0.12f, 0.03f, 0.02f, Black, rz: 14f);
        // The hat: turned up behind, a beak of a brim ahead.
        var hat = f.Pivot("Hat", head, V(0f, 0.335f), V(5f));
        B(f, hat, 0f, 0f, 0.06f, 0.54f, 0.05f, 0.56f, Green);
        B(f, hat, 0f, 0f, 0.38f, 0.28f, 0.048f, 0.12f, Green);
        B(f, hat, 0f, 0.055f, -0.2f, 0.52f, 0.1f, 0.06f, Green);
        B(f, hat, 0f, 0.1f, -0.03f, 0.25f, 0.18f, 0.32f, Green);
        B(f, hat, 0f, 0.05f, -0.03f, 0.262f, 0.055f, 0.335f, GreenDark);
        var plume = f.Pivot("Plume", hat, V(0.14f, 0.06f, -0.02f), V(-38f, 0f, -14f));
        B(f, plume, 0f, 0.17f, 0f, 0.035f, 0.34f, 0.12f, CatRed);
        B(f, plume, 0f, 0.36f, -0.02f, 0.033f, 0.1f, 0.075f, CatRed);

        LeftGrip();
        // Down it is ahead; its z is up.
        _bow = f.Pivot("Bow", f.Grip, V(0f, 0.02f, 0.02f));
        B(f, _bow, 0f, -0.12f, 0f, 0.09f, 0.68f, 0.11f, Stock);
        B(f, _bow, 0f, 0.2f, -0.05f, 0.085f, 0.14f, 0.14f, Stock);
        for (int i = 0; i < 2; i++)
        {
            int s = i * 2 - 1;
            _limbs[i] = f.Pivot("Limb" + i, _bow, V(s * 0.03f, -0.4f, 0.025f));
            B(f, _limbs[i], s * Reach * 0.5f, 0f, 0f, Reach, 0.08f, 0.085f, Limb);
            _strings[i] = f.Pivot("String" + i, _bow, Vector3.zero);
            B(f, _strings[i], 0f, 0.5f, 0f, 0.02f, 1f, 0.02f, Cord);
        }
        _bolt = f.Pivot("Bolt", _bow, V(0f, -0.3f, 0.08f));
        B(f, _bolt, 0f, 0f, 0f, 0.035f, 0.46f, 0.035f, Cord);
        B(f, _bolt, 0f, -0.25f, 0f, 0.085f, 0.1f, 0.065f, Steel);
        B(f, _bolt, 0f, 0.19f, 0.01f, 0.1f, 0.1f, 0.03f, CatRed);
        f.Muzzle = f.Pivot("Muzzle", _bow, V(0f, -0.5f, 0.08f));

        // A: the bow let off; B: the eye shut.
        Rest = Rest with { R = V(-48f, -20f), HR = V(-66f, -26f), L = V(-62f, 34f), HL = V(-70f), Torso = V(3f) };
        Stride = Rest with { R = V(-58f, -12f), HR = V(-128f, -20f), L = V(-50f, 30f), Torso = V(7f), Head = V(-4f) };
        Swing = 5f;
        K aim = Rest with { R = V(-88f, -10f), HR = V(-90f), L = V(-84f, 30f), Torso = V(4f, 0f), Head = V(2f, 0f, -9f), LegL = -20f, LegR = 18f, B = 1f };
        K kick = aim with { R = V(-104f, -10f), HR = V(-108f), L = V(-100f, 30f), Torso = V(-12f), At = V(0f, 0f, -0.08f), A = 1f, Snap = true };
        K foot = Rest with { R = V(-60f, -28f), HR = V(-14f, 0f), L = V(-40f, 34f), Torso = V(24f), Head = V(4f), LegR = -30f, LegL = 6f, A = 1f };
        K hauls = foot with { R = V(-66f, -28f), HR = V(-14f, 0f), L = V(-74f, 26f), Torso = V(-4f), Head = V(12f), A = 0f };
        Define("Shoot", new[]
        {
            Rest, aim with { T = 0.28f }, aim with { T = Fires }, kick with { T = 0.51f }, kick with { T = 0.6f, Snap = false }, aim with { T = 0.8f, A = 1f, B = 0f }, foot with { T = 1.15f }, foot with { T = 1.3f },
            hauls with { T = 1.62f }, hauls with { T = 1.78f }, Rest with { T = 2.15f }, Rest with { T = 2.7f },
        }, (Fires, () => ThrownProp.Launch(F.Muzzle.position, Foe, 12f, 1f, F, t =>
        {
            BlockFigure.Cube(t, Vector3.zero, V(0.025f, 0.025f, 0.32f), Cord);
            BlockFigure.Cube(t, V(0f, 0f, 0.17f), V(0.05f, 0.05f, 0.06f), Steel, default, false);
            BlockFigure.Cube(t, V(0f, 0f, -0.13f), V(0.08f, 0.02f, 0.08f), CatRed, default, false);
        }, Tall, tumble: false, grow: 2f, trail: new Color(1f, 1f, 1f, 0.6f))));
    }

    protected override void Also(K now)
    {
        base.Also(now);
        _open.gameObject.SetActive(now.B < 0.5f);
        _shut.gameObject.SetActive(now.B >= 0.5f);
        _bolt.gameObject.SetActive(!Playing("Shoot") || Age < Fires || Age > 1.85f);
        float drawn = 1f - now.A;
        for (int i = 0; i < 2; i++)
        {
            int s = i * 2 - 1;
            _limbs[i].localRotation = Quaternion.Euler(0f, 0f, s * Mathf.Lerp(8f, 26f, drawn));
            Vector3 tip = _limbs[i].localPosition + _limbs[i].localRotation * V(s * Reach * 0.96f, 0.02f, 0.04f);
            Vector3 nut = V(0f, Mathf.Lerp(tip.y, -0.08f, drawn), 0.068f);
            _strings[i].localPosition = tip;
            _strings[i].localRotation = Quaternion.FromToRotation(Vector3.up, nut - tip);
            _strings[i].localScale = V(1f, (nut - tip).magnitude, 1f);
        }
    }
}
