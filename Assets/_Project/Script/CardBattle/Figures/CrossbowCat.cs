using System;
using UnityEngine;
using static CatParts;
using static DogParts;

// The huntsman: a tabby in a green feathered hat, a quiver at his back and a crossbow as wide as he is tall. One eye
// shut to aim, a shot, then a foot on the bow while he hauls the string back.
sealed class CrossbowCat : KeyedMoves
{
    static readonly Color Fur = new Color(0.62f, 0.27f, 0.075f), Stripe = new Color(0.3f, 0.11f, 0.03f), Cream = new Color(0.95f, 0.82f, 0.6f);
    static readonly Color Green = new Color(0.035f, 0.3f, 0.085f), GreenDark = new Color(0.015f, 0.14f, 0.04f), Eye = new Color(0.8f, 0.95f, 0.15f);
    static readonly Color Leather = new Color(0.2f, 0.075f, 0.02f), Limb = new Color(0.98f, 0.6f, 0.06f), Cord = new Color(0.95f, 0.92f, 0.85f), Steel = new Color(0.55f, 0.65f, 0.78f), Red = new Color(0.72f, 0.03f, 0.03f);
    const float Fires = 0.45f, Loaded = 1.32f;   // seconds into the attack: the bolt goes, another is laid on
    const float Reach = 0.4f;                    // of each limb of the bow
    static readonly Action<Transform> Flying = t =>
    {
        BlockFigure.Cube(t, Vector3.zero, V(0.025f, 0.025f, 0.32f), Cord);
        BlockFigure.Cube(t, V(0f, 0f, 0.17f), V(0.05f, 0.05f, 0.06f), Steel, shadow: false);
        BlockFigure.Cube(t, V(0f, 0f, -0.13f), V(0.08f, 0.02f, 0.08f), Red, shadow: false);
    };
    readonly Transform[] _limbs = new Transform[2], _strings = new Transform[2];
    Transform[] _links;
    Transform _bolt, _open, _shut;

    public static void Build(BlockFigure f) => new CrossbowCat().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: Leather, torso: Green, sleeves: Fur, paws: Cream, paw: 1.3f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.38f, 0.06f, 0.28f, Leather);
        B(f, f.Torso, 0f, 0.05f, 0.142f, 0.085f, 0.085f, 0.016f, Limb);
        B(f, f.Torso, 0f, f.Neck - 0.04f, 0f, 0.52f, 0.11f, 0.34f, GreenDark);   // a short cape
        _links = LongTail(f, -0.11f, 0.08f, Fur, Cream);

        var quiver = f.Pivot("Quiver", f.Torso, V(0.06f, 0.2f, -0.215f), V(0f, 0f, -24f));
        B(f, quiver, 0f, 0f, 0f, 0.15f, 0.34f, 0.11f, Leather);
        B(f, quiver, 0f, 0.16f, 0f, 0.165f, 0.05f, 0.125f, Limb);
        for (int i = -1; i <= 1; i++) B(f, quiver, i * 0.047f, 0.235f - Mathf.Abs(i) * 0.02f, i * 0.012f, 0.036f, 0.14f, 0.055f, i == 0 ? Cord : Red);

        var head = CatHead(f, Fur, Fur, Cream, 0.48f, 0.2f);
        foreach (int s in Sides)
            for (int i = 0; i < 2; i++) B(f, head, s * 0.242f, 0.14f + i * 0.085f, -0.02f, 0.016f, 0.035f, 0.2f - i * 0.05f, Stripe);
        CatEye(f, head, 1, Eye);
        _open = f.Pivot("Open", head, Vector3.zero);
        _shut = f.Pivot("Shut", head, Vector3.zero);
        CatEye(f, _open, -1, Eye);
        B(f, _shut, -0.12f, 0.21f, 0.212f, 0.12f, 0.03f, 0.02f, Black, rz: 14f);

        // Worn back off the brow, so the face shows from above: turned up behind, a beak of a brim ahead.
        var hat = f.Pivot("Hat", head, V(0f, 0.345f, -0.03f), V(-9f));
        B(f, hat, 0f, 0f, 0.03f, 0.54f, 0.05f, 0.48f, Green);
        B(f, hat, 0f, 0f, 0.31f, 0.28f, 0.048f, 0.1f, Green);
        B(f, hat, 0f, 0.055f, -0.19f, 0.52f, 0.1f, 0.06f, Green);
        B(f, hat, 0f, 0.1f, -0.01f, 0.27f, 0.18f, 0.3f, Green);
        B(f, hat, 0f, 0.05f, -0.01f, 0.282f, 0.055f, 0.315f, Limb);
        var plume = f.Pivot("Plume", hat, V(0.155f, 0.06f, 0f), V(-34f, 0f, -14f));
        B(f, plume, 0f, 0.18f, 0f, 0.035f, 0.36f, 0.13f, Red);
        B(f, plume, 0f, 0.385f, -0.02f, 0.033f, 0.1f, 0.08f, Red);

        LeftGrip();
        // Down it is ahead; its z is up.
        var bow = f.Pivot("Bow", f.Grip, V(0f, 0.02f, 0.02f));
        B(f, bow, 0f, -0.12f, 0f, 0.09f, 0.68f, 0.11f, Leather);
        B(f, bow, 0f, 0.2f, -0.05f, 0.085f, 0.14f, 0.14f, Leather);
        for (int i = 0; i < 2; i++)
        {
            int s = i * 2 - 1;
            _limbs[i] = f.Pivot("Limb" + i, bow, V(s * 0.03f, -0.4f, 0.025f));
            B(f, _limbs[i], s * Reach * 0.5f, 0f, 0f, Reach, 0.08f, 0.085f, Limb);
            _strings[i] = f.Pivot("String" + i, bow, Vector3.zero);
            B(f, _strings[i], 0f, 0.5f, 0f, 0.02f, 1f, 0.02f, Cord);
        }
        _bolt = f.Pivot("Bolt", bow, V(0f, -0.3f, 0.08f));
        B(f, _bolt, 0f, 0f, 0f, 0.035f, 0.46f, 0.035f, Cord);
        B(f, _bolt, 0f, -0.25f, 0f, 0.085f, 0.1f, 0.065f, Steel);
        B(f, _bolt, 0f, 0.19f, 0.01f, 0.1f, 0.1f, 0.03f, Red);
        f.Muzzle = f.Pivot("Muzzle", bow, V(0f, -0.5f, 0.08f));
        f.Holding = BlockFigure.Hold.Crossbow;
        f.Bolt = Flying;

        // A: the bow let off; B: the eye shut.
        Rest = new Key { R = V(-48f, -20f), Held = V(-66f, -26f), L = V(-62f, 34f), HeldL = V(-70f), Torso = V(3f) };
        Stride = Rest with { R = V(-58f, -12f), Held = V(-128f, -20f), L = V(-50f, 30f), Torso = V(7f), Head = V(-4f) };
        ArmSwing = 5f;
        var aim = Rest with { R = V(-88f, -10f), Held = V(-90f), L = V(-84f, 30f), Torso = V(4f), Head = V(2f, 0f, -9f), LegL = -20f, LegR = 18f, B = 1f };
        var kick = aim with { R = V(-104f, -10f), Held = V(-108f), L = V(-100f, 30f), Torso = V(-12f), At = V(0f, 0f, -0.08f), A = 1f, Snap = true };
        var foot = Rest with { R = V(-60f, -28f), Held = V(-14f), L = V(-40f, 34f), Torso = V(24f), Head = V(4f), LegR = -30f, LegL = 6f, A = 1f };
        var hauled = foot with { R = V(-66f, -28f), L = V(-74f, 26f), Torso = V(-4f), Head = V(12f), A = 0f };
        Attack = new Move(1.75f, new[]
        {
            aim with { T = 0.24f }, aim with { T = Fires }, kick with { T = 0.5f }, kick with { T = 0.6f, Snap = false },
            foot with { T = 0.9f }, foot with { T = 0.98f }, hauled with { T = 1.22f }, hauled with { T = 1.36f },
        }, (Fires, null));
    }

    protected override void Also(float lean)
    {
        Sway(_links, 26f);
        _open.gameObject.SetActive(B < 0.5f);
        _shut.gameObject.SetActive(B >= 0.5f);
        _bolt.gameObject.SetActive(!Playing(Attack) || Age < Fires || Age > Loaded);
        float drawn = 1f - A;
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
