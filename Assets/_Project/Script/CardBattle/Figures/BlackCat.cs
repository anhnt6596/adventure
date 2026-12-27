using UnityEngine;
using static DogParts;

// The assassin: a grey cat wrapped in black to the eyes, a long red scarf flying behind, a short blade in either paw. While his
// mana is full a straw double floats over him: the next blow finds only that, and he is by whoever struck, a blade up.
sealed class BlackCat : KeyedMoves
{
    static readonly Color Fur = new Color(0.3f, 0.32f, 0.36f), Suit = new Color(0.028f, 0.03f, 0.036f), Wrap = new Color(0.1f, 0.105f, 0.12f);
    static readonly Color Scarf = new Color(0.73f, 0.025f, 0.016f), Eye = new Color(1f, 0.62f, 0.05f), Ink = new Color(0.02f, 0.018f, 0.02f);
    static readonly Color Steel = new Color(0.78f, 0.84f, 0.9f), Slash = new Color(0.95f, 0.98f, 1f);
    const float CharmSize = 0.42f, CharmAt = 1.62f;   // over his health bar

    readonly Transform[] _tail = new Transform[4];
    readonly Transform[,] _ends = new Transform[2, 4];   // the scarf's two, flying behind
    Transform _charm;

    public static void Build(BlockFigure f) => new BlackCat().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Suit, feet: Wrap, torso: Suit, sleeves: Suit, paws: Wrap, girth: 0.86f, paw: 1.36f);
        Transform on = f.Torso;
        for (int i = 0; i < _tail.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.05f, -0.1f) : V(0f, 0f, -0.13f));
            B(f, on, 0f, 0f, -0.07f, 0.086f - i * 0.018f, 0.086f - i * 0.018f, 0.128f, Fur);
        }
        // The hood is two pieces round the head, the fur and the eyes set back in the slit between them.
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.19f, 0.08f, 0.42f, 0.3f, 0.2f, Fur);
        B(f, head, 0f, 0.085f, 0f, 0.46f, 0.17f, 0.41f, Suit);
        B(f, head, 0f, 0.315f, 0f, 0.48f, 0.13f, 0.43f, Suit);
        B(f, head, 0f, 0.21f, -0.09f, 0.44f, 0.12f, 0.19f, Suit);
        foreach (int s in Sides)
        {
            var ear = f.Pivot("Ear", head, V(s * 0.15f, 0.38f, -0.04f), V(0f, 0f, -s * 8f));
            B(f, ear, 0f, 0.04f, 0f, 0.14f, 0.11f, 0.09f, Suit);
            B(f, ear, 0f, 0.125f, 0f, 0.07f, 0.09f, 0.06f, Suit);
            B(f, head, s * 0.105f, 0.21f, 0.18f, 0.12f, 0.062f, 0.04f, Eye, rz: s * 14f);
            B(f, head, s * 0.095f, 0.21f, 0.19f, 0.028f, 0.056f, 0.04f, Ink);
        }

        B(f, f.Torso, 0f, f.Neck - 0.035f, 0f, 0.41f, 0.11f, 0.33f, Scarf);
        for (int e = 0; e < 2; e++)
            for (int i = 0; i < 4; i++)
            {
                var from = i == 0 ? f.Torso : _ends[e, i - 1];
                var end = _ends[e, i] = f.Pivot("Scarf" + e + i, from, i == 0 ? V(e == 0 ? -0.07f : 0.07f, f.Neck - 0.03f, -0.15f) : V(0f, 0f, -0.13f));
                B(f, end, 0f, 0f, -0.07f, 0.1f + i * 0.014f, 0.052f - i * 0.011f, 0.128f, Scarf);
            }

        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, 0f, 0.01f, 0.034f, 0.17f, 0.034f, Scarf);
            B(f, paw, 0f, -0.085f, 0.01f, 0.13f, 0.045f, 0.1f, Wrap);
            B(f, paw, 0f, -0.165f, 0.01f, 0.06f, 0.14f, 0.03f, Steel);
            B(f, paw, 0f, -0.25f, 0.01f, 0.034f, 0.06f, 0.016f, Steel);
        }

        // Upright, one blade held out before him, the other low at his side.
        Rest = new Key { R = V(-62f, -22f), L = V(14f, 0f, -10f), Held = V(-60f, -20f), HeldL = V(-20f, -6f), Torso = V(2f), LegL = -7f, LegR = 7f };
        Stride = new Key { R = V(58f, 0f, 16f), L = V(58f, 0f, -16f), Held = V(70f, 8f), HeldL = V(70f, -8f), Torso = V(17f), Head = V(-14f) };
        ArmSwing = 10f;
        var right = Rest with { R = V(-140f, 40f), Held = V(-165f, 30f), Torso = V(4f, 24f), Head = V(-6f, -22f), LegL = -20f, LegR = 20f };
        var left = Rest with { L = V(-140f, -40f), HeldL = V(-165f, -30f), Torso = V(4f, -24f), Head = V(-6f, 22f), LegL = 20f, LegR = -20f };
        Attack = new Move(0.55f, new[]
        {
            right with { T = 0.14f },
            left with { T = 0.23f, L = V(-30f, -10f), HeldL = V(-60f), R = V(-55f, -26f), Held = V(-60f, -30f), Torso = V(10f, -24f), At = V(0f, 0f, 0.14f), Snap = true },
            left with { T = 0.33f, L = V(-30f, -10f), HeldL = V(-60f), R = V(-52f, -26f), Held = V(-56f, -30f), Torso = V(10f, -24f), At = V(0f, 0f, 0.14f) },
        }, (0.22f, () => Swipe(1)));
        OtherAttack = new Move(0.55f, new[]
        {
            left with { T = 0.14f },
            right with { T = 0.23f, L = V(-55f, 26f), HeldL = V(-60f, 30f), R = V(-30f, 10f), Held = V(-60f), Torso = V(10f, 24f), At = V(0f, 0f, 0.16f), Snap = true },
            right with { T = 0.33f, L = V(-52f, 26f), HeldL = V(-56f, 30f), R = V(-30f, 10f), Held = V(-60f), Torso = V(10f, 24f), At = V(0f, 0f, 0.16f) },
        }, (0.22f, () => Swipe(-1)));
        // Out of the smoke with a blade already up.
        Skill = new Move(0.22f, new[] { right with { T = 0.01f }, right with { T = 0.16f } });

        _charm = f.Pivot("Charm", f.Body, V(0f, CharmAt));
        StrawDoll.Boxes((at, size, color, turn) => f.Box(_charm, (at - V(0f, 0.5f)) * CharmSize, size * CharmSize, color, V(0f, 0f, turn), shadow: false), plain: true);
        _charm.gameObject.SetActive(false);
    }

    void Swipe(int side)
    {
        SlashArc.Show(World(0f, 0.58f, 0.16f), F.Body.rotation * Quaternion.Euler(0f, 0f, side * 38f), 0.7f * Tall, 105f, Slash, 0.05f);
    }

    protected override void Also(float lean)
    {
        float t = Time.time;
        _charm.gameObject.SetActive(F.Primed);
        _charm.localPosition = V(0f, CharmAt + 0.045f * Mathf.Sin(t * 3.2f));
        _charm.localRotation = Quaternion.Euler(0f, 35f * Mathf.Sin(t * 1.6f), 10f * Mathf.Sin(t * 3.2f + 1f));
        F.Body.localPosition -= V(0f, F.Body.localPosition.y * 0.7f * Walking);   // light on his feet: he hardly bobs
        // Hanging down his back at rest, streaming out behind as he runs.
        for (int e = 0; e < 2; e++)
            for (int i = 0; i < 4; i++)
                _ends[e, i].localRotation = Quaternion.Euler(
                    (i == 0 ? Mathf.Lerp(-48f, -34f, Walking) : Mathf.Lerp(-7f, 6f, Walking)) + Mathf.Sin(t * Mathf.PI * (1f + 2f * Walking) - i * 0.9f - e) * (5f + 5f * Walking),
                    i == 0 ? (e == 0 ? 14f : -14f) : 0f, 0f);
        for (int i = 0; i < _tail.Length; i++)
            _tail[i].localRotation = Quaternion.Euler((i == 0 ? 20f - 15f * Walking : 27f - 20f * Walking) + Mathf.Sin(t * Mathf.PI * 1.5f - i) * 5f, Mathf.Sin(t * Mathf.PI - i * 0.8f) * 9f, 0f);
    }
}
