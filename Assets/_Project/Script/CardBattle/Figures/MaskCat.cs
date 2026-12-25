using UnityEngine;
using static DogParts;

// The assassin in a dog's clothing: a painted dog's face tied over his own, his ears and tail giving him away. While his
// mana is full a straw double floats over him: the next blow finds only that, and he is by whoever struck, claws up.
sealed class MaskCat : KeyedMoves
{
    static readonly Color Fur = new Color(0.2f, 0.036f, 0.46f), Suit = new Color(0.025f, 0.01f, 0.058f), Mask = new Color(1f, 0.62f, 0.17f);
    static readonly Color Patch = new Color(0.33f, 0.068f, 0.013f), Ink = new Color(0.02f, 0.018f, 0.02f), TongueRed = new Color(0.95f, 0.22f, 0.28f), White = new Color(0.95f, 0.93f, 0.88f);
    static readonly Color Claw = new Color(0.78f, 0.84f, 0.9f), Rope = new Color(0.73f, 0.025f, 0.016f), Slash = new Color(0.95f, 0.98f, 1f);
    const float CharmSize = 0.42f, CharmAt = 1.62f;   // over his health bar

    readonly Transform[] _tail = new Transform[4];
    Transform _charm;

    public static void Build(BlockFigure f) => new MaskCat().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Suit, feet: Fur, torso: Suit, sleeves: Fur, paws: Fur, girth: 0.86f, paw: 1.2f);
        B(f, f.Torso, 0f, 0.06f, 0f, 0.33f, 0.05f, 0.245f, Rope);
        Transform on = f.Torso;
        for (int i = 0; i < _tail.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.05f, -0.1f) : V(0f, 0f, -0.13f));
            B(f, on, 0f, 0f, -0.07f, 0.065f - i * 0.005f, 0.065f - i * 0.005f, 0.15f, Fur);
        }
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, -0.01f, 0.46f, 0.36f, 0.36f, Fur);
        B(f, head, 0f, 0.2f, -0.012f, 0.474f, 0.035f, 0.386f, Rope);
        for (int s = -1; s <= 1; s += 2)
        {
            var ear = f.Pivot("Ear", head, V(s * 0.14f, 0.35f, -0.06f));
            B(f, ear, 0f, 0.05f, 0f, 0.13f, 0.11f, 0.08f, Fur);
            B(f, ear, 0f, 0.135f, 0f, 0.065f, 0.08f, 0.055f, Fur);
            B(f, ear, 0f, 0.05f, 0.04f, 0.06f, 0.06f, 0.014f, TongueRed);
        }
        // The mask, a size too big and a little askew.
        var mask = f.Pivot("Mask", head, V(0f, 0.16f, 0.21f), V(0f, 0f, -5f));
        B(f, mask, 0f, 0f, 0f, 0.5f, 0.38f, 0.045f, Mask);
        B(f, mask, 0.12f, 0.07f, 0.01f, 0.2f, 0.2f, 0.046f, Patch);
        for (int s = -1; s <= 1; s += 2)
        {
            B(f, mask, s * 0.12f, 0.06f, 0.02f, 0.1f, 0.1f, 0.03f, White);
            B(f, mask, s * 0.12f, 0.06f, 0.026f, 0.05f, 0.05f, 0.034f, Ink);
            B(f, mask, s * 0.28f, 0.04f, 0.008f, 0.1f, 0.27f, 0.04f, Patch, rz: s * 14f);
        }
        B(f, mask, 0f, -0.06f, 0.035f, 0.19f, 0.11f, 0.07f, White);
        B(f, mask, 0f, -0.025f, 0.07f, 0.09f, 0.055f, 0.03f, Ink);
        B(f, mask, 0f, -0.145f, 0.035f, 0.075f, 0.1f, 0.03f, TongueRed);

        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
            for (int i = -1; i <= 1; i++) B(f, paw, i * 0.042f, -0.12f, 0.01f, 0.022f, 0.19f, 0.03f, Claw);

        Rest = new Key { R = V(-42f, 14f), L = V(-42f, -14f), Held = V(-64f, 6f), HeldL = V(-64f, -6f), Torso = V(20f), Head = V(-18f), Low = 0.05f };
        Stride = Rest with { R = V(58f, 0f, 16f), L = V(58f, 0f, -16f), Held = V(70f, 8f), HeldL = V(70f, -8f), Torso = V(34f), Head = V(-30f), Low = 0.02f };
        ArmSwing = 10f;
        var right = Rest with { R = V(-140f, 40f), Held = V(-165f, 30f), Torso = V(4f, 24f), Head = V(-6f, -22f), LegL = -20f, LegR = 20f };
        var left = Rest with { L = V(-140f, -40f), HeldL = V(-165f, -30f), Torso = V(4f, -24f), Head = V(-6f, 22f), LegL = 20f, LegR = -20f };
        Attack = new Move(0.55f, new[]
        {
            right with { T = 0.14f },
            left with { T = 0.23f, L = V(-30f, -10f), HeldL = V(-60f), R = V(-55f, -26f), Held = V(-60f, -30f), Torso = V(22f, -24f), At = V(0f, 0f, 0.14f), Snap = true },
            left with { T = 0.33f, L = V(-30f, -10f), HeldL = V(-60f), R = V(-52f, -26f), Held = V(-56f, -30f), Torso = V(22f, -24f), At = V(0f, 0f, 0.14f) },
        }, (0.22f, () => Swipe(1)));
        OtherAttack = new Move(0.55f, new[]
        {
            left with { T = 0.14f },
            right with { T = 0.23f, L = V(-55f, 26f), HeldL = V(-60f, 30f), R = V(-30f, 10f), Held = V(-60f), Torso = V(22f, 24f), At = V(0f, 0f, 0.16f), Snap = true },
            right with { T = 0.33f, L = V(-52f, 26f), HeldL = V(-56f, 30f), R = V(-30f, 10f), Held = V(-60f), Torso = V(22f, 24f), At = V(0f, 0f, 0.16f) },
        }, (0.22f, () => Swipe(-1)));
        // Out of the smoke with a claw already up.
        Skill = new Move(0.22f, new[] { right with { T = 0.01f }, right with { T = 0.16f } });

        _charm = f.Pivot("Charm", f.Body, V(0f, CharmAt));
        StrawDoll.Boxes((at, size, color, turn) => f.Box(_charm, (at - V(0f, 0.5f)) * CharmSize, size * CharmSize, color, V(0f, 0f, turn), shadow: false));
        _charm.gameObject.SetActive(false);
    }

    void Swipe(int side)
    {
        for (int i = -1; i <= 1; i++)
            SlashArc.Show(World(0f, 0.58f + i * 0.07f, 0.16f), F.Body.rotation * Quaternion.Euler(0f, 0f, side * 38f), 0.6f * Tall, 95f, Slash, 0.025f);
    }

    protected override void Also(float lean)
    {
        float t = Time.time;
        _charm.gameObject.SetActive(F.Primed);
        _charm.localPosition = V(0f, CharmAt + 0.045f * Mathf.Sin(t * 3.2f));
        _charm.localRotation = Quaternion.Euler(0f, 35f * Mathf.Sin(t * 1.6f), 10f * Mathf.Sin(t * 3.2f + 1f));
        for (int i = 0; i < _tail.Length; i++)
            _tail[i].localRotation = Quaternion.Euler((i == 0 ? 20f - 15f * Walking : 27f - 20f * Walking) + Mathf.Sin(t * 4f - i) * 5f, Mathf.Sin(t * 2.6f - i * 0.8f) * 9f, 0f);
    }
}
