using UnityEngine;
using static DogParts;

// A fat gunner under an upturned pot, his mortar a stew pot on a sled: on his back on the march, set down wherever he
// stands. With an enemy too near for it, he can only pull the pot down over himself. The shell and its burst are the game's.
sealed class MortarDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.86f, 0.74f, 0.55f), Ear = new Color(0.2f, 0.09f, 0.04f);
    static readonly Color Overall = new Color(0.62f, 0.2f, 0.03f), Iron = new Color(0.055f, 0.06f, 0.075f), Rim = new Color(0.16f, 0.17f, 0.2f);
    static readonly Color Wood = new Color(0.42f, 0.2f, 0.07f), Flash = new Color(1f, 0.65f, 0.12f), Hole = new Color(0.008f, 0.008f, 0.01f);
    const float Fires = 1.25f, Dropped = 0.44f, Inside = 0.72f;   // of his attack: the shell let go of, down the barrel, and out again
    const float LiesFor = 1.4f, Fades = 0.4f;
    const float PotAt = 0.25f, PotDrops = 0.95f;                  // on his head; how much of the hiding it comes down by

    Transform _pot, _mortar, _barrel, _shell, _open, _shut;
    Move _die;
    Vector3 _headAt;
    bool _carried;

    public static void Build(BlockFigure f) => new MortarDog().Bind(f);

    protected override bool Stands => F.Cowering && !Playing(_die);
    protected override bool StanceTakesAll => true;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Overall, feet: Ear, torso: Overall, sleeves: Fur, paws: Fur, girth: 1.5f, stature: 0.75f, paw: 1.1f);
        B(f, f.Torso, 0f, f.Neck - 0.035f, 0f, 0.555f, 0.09f, 0.405f, Fur);
        Tail(f, Fur, Ear);
        f.Tail.localPosition = V(0f, 0.06f, -0.2f);
        var head = Head(f, Fur);
        _headAt = head.localPosition;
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
        _pot = f.Pivot("Pot", head, V(0f, PotAt));
        B(f, _pot, 0f, 0.015f, 0f, 0.61f, 0.045f, 0.515f, Rim);
        B(f, _pot, 0f, 0.17f, 0f, 0.58f, 0.28f, 0.48f, Iron);
        foreach (int s in Sides) B(f, _pot, s * 0.16f, 0.325f, 0f, 0.07f, 0.05f, 0.3f, Rim);   // the feet it stands on
        foreach (int s in Sides) B(f, _pot, s * 0.335f, 0.14f, 0f, 0.11f, 0.05f, 0.2f, Rim);

        _mortar = f.Pivot("Mortar", f.Body, Vector3.zero);
        B(f, _mortar, 0f, 0.045f, 0f, 0.44f, 0.09f, 0.4f, Wood);
        _barrel = f.Pivot("Barrel", _mortar, V(0f, 0.1f, 0f), V(22f));
        B(f, _barrel, 0f, 0.15f, 0f, 0.38f, 0.32f, 0.38f, Iron);
        B(f, _barrel, 0f, 0.325f, 0f, 0.45f, 0.06f, 0.45f, Rim);
        B(f, _barrel, 0f, 0.354f, 0f, 0.31f, 0.022f, 0.31f, Hole);
        foreach (int s in Sides) B(f, _barrel, s * 0.225f, 0.2f, 0f, 0.09f, 0.045f, 0.17f, Rim);
        f.Muzzle = f.Pivot("Muzzle", _barrel, V(0f, 0.4f));
        _shell = f.Pivot("Shell", f.Body, Vector3.zero);
        B(f, _shell, 0f, 0f, 0f, 0.17f, 0.17f, 0.17f, Hole);
        B(f, _shell, 0f, 0.1f, 0f, 0.06f, 0.05f, 0.06f, Rim);

        // A: the gun's kick, or dying, how far the pot is off; B: eyes shut from the half on; C: his head drawn in, in body heights.
        Rest = new Key { R = V(-12f, 0f, 12f), L = V(-12f, 0f, -12f) };
        Stride = Rest with { R = V(-95f, -25f), L = V(-95f, 25f), Torso = V(9f) };   // the paws up at the straps
        ArmSwing = 8f;

        var ears = Rest with { R = V(-172f, 0f, 6f), L = V(-172f, 0f, -6f), Low = 0.09f, Torso = V(10f), B = 1f };
        Attack = new Move(Fires + 0.8f, new[]
        {
            Rest with { T = 0.3f, R = V(-150f, 0f, 8f), Torso = V(-6f) },
            Rest with { T = Dropped, R = V(-100f, -10f), Torso = V(14f), Snap = true },
            Rest with { T = 0.62f, R = V(-95f, -10f), Torso = V(12f) },
            ears with { T = 0.85f }, ears with { T = Fires },
            ears with { T = Fires + 0.07f, At = V(0f, 0f, -0.07f), Torso = V(-9f), A = 1f, Snap = true },
            ears with { T = Fires + 0.4f, At = V(0f, 0f, -0.03f) },
        }, (Fires, () =>
        {
            BossFx.Burst(F.Muzzle.position, 12, 0.13f, Flash, 1.6f, 0.25f);
            BossFx.Puff(F.Muzzle.position, 0.17f, 10);
        }));

        Stance = new Move(0.75f, new[]
        {
            Rest with { T = 0.15f, Torso = V(-12f), Low = -0.02f },
            Rest with { T = 0.37f, R = V(-165f, 0f, 20f), L = V(-165f, 0f, -20f), Low = 0.13f, B = 1f, C = 0.17f, Snap = true },
        });

        // Flat on his back beside his gun, the pot rolling off his head.
        var flat = new Key { R = V(-100f, 0f, 50f), L = V(-100f, 0f, -50f), Torso = V(-90f), LegL = -82f, LegR = -70f, At = V(0f, 0f, -0.06f), A = 1f, B = 1f };
        _die = new Move(60f, new[]
        {
            Rest with { T = 0.1f, Torso = V(-12f), R = V(-60f, 0f, 60f), L = V(-60f, 0f, -60f) },
            flat with { T = 0.42f, Snap = true }, flat with { T = 0.5f, LegL = -95f, LegR = -88f }, flat with { T = 0.62f }, flat with { T = 59f },
        });
        f.Ending = age => PlayOut(_die, age, LiesFor, Fades);
    }

    protected override void Also(float lean)
    {
        bool dying = Playing(_die), firing = Playing(Attack);
        // Pushed a step while he hides, he leaves the gun as it is.
        _carried = !dying && Walking > 0.5f && (_carried || !F.Cowering);
        float kick = firing ? A : 0f, off = dying ? A : 0f;
        // Set down it stands on the ground, wherever his body goes; only its own shot kicks it back.
        Quaternion still = Quaternion.Inverse(F.Body.localRotation);
        _mortar.localPosition = _carried ? V(0f, 0.27f, -0.43f) : still * (V(0f, 0f, 0.56f - 0.05f * kick) - F.Body.localPosition);
        _mortar.localRotation = _carried ? Quaternion.Euler(-24f, 0f, 0f) : still;
        _mortar.localScale = Vector3.one * (_carried ? 0.9f : 1f);
        _barrel.localScale = V(1f + 0.12f * kick, 1f - 0.28f * kick, 1f + 0.12f * kick);

        F.Head.localPosition = _headAt + V(0f, -C, C * 0.15f);   // ahead too, clear of the chest
        if (C > 0.1f) F.Head.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 55f) * 1.5f);
        _pot.localPosition = V(0f, PotAt - C * PotDrops + off * 0.24f, off * 0.02f);
        _pot.localRotation = Quaternion.Euler(0f, off * 30f, 0f);
        _open.gameObject.SetActive(B < 0.5f);
        _shut.gameObject.SetActive(B >= 0.5f);

        // Out of his paw and over into the barrel.
        bool held = firing && Age < Inside && C <= 0f;
        _shell.gameObject.SetActive(held);
        if (!held) return;
        Vector3 paw = F.Body.InverseTransformPoint(F.Grip.TransformPoint(V(0f, -0.09f, 0.03f)));
        Vector3 mouth = F.Body.InverseTransformPoint(_barrel.TransformPoint(V(0f, 0.28f)));
        float k = Mathf.InverseLerp(Dropped, Inside, Age);
        _shell.localPosition = paw + (mouth - paw) * k + V(0f, 0.8f * k * (1f - k));
    }
}
