using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mockup;

// Draft cats: the two behind shields, and the assassin.

// One cat's build with two shields, each to be told from afar by its outline: a cupboard door with its knob still on,
// and a tower of bright steel with a knight behind it.
sealed class ShieldCat : Actor
{
    public enum Make { Wood, Steel }
    readonly Make _make;
    public ShieldCat(Make make) => _make = make;

    static readonly Color White = new Color(0.93f, 0.91f, 0.86f), Pink = new Color(1f, 0.45f, 0.5f), Ink = new Color(0.02f, 0.018f, 0.02f);
    static readonly Color Wood = new Color(0.5f, 0.23f, 0.075f), WoodDark = new Color(0.27f, 0.11f, 0.035f), Brass = new Color(0.95f, 0.58f, 0.1f);
    static readonly Color Steel = new Color(0.62f, 0.69f, 0.78f), SteelDark = new Color(0.27f, 0.32f, 0.4f), Blue = new Color(0.03f, 0.12f, 0.5f);
    static readonly Color Spark = new Color(1f, 0.8f, 0.3f);

    static void B(BlockFigure f, Transform on, float x, float y, float z, float w, float h, float d, Color c, float rz = 0f) =>
        f.Box(on, V(x, y, z), V(w, h, d), c, V(0f, 0f, rz), shadow: Mathf.Min(w, Mathf.Min(h, d)) > 0.025f);

    protected override void Lay(BlockFigure f)
    {
        Color fur = _make == Make.Wood ? new Color(0.88f, 0.4f, 0.09f) : White;
        Color cloth = _make == Make.Wood ? new Color(0.55f, 0.42f, 0.24f) : Steel;
        f.Frame(legs: _make == Make.Steel ? SteelDark : fur, feet: White, torso: cloth, sleeves: _make == Make.Steel ? SteelDark : fur, paws: White,
            girth: _make == Make.Wood ? 1f : 1.12f, paw: 1.32f);
        f.Tail = f.Pivot("Tail", f.Torso, V(0f, 0.06f, -0.14f));
        B(f, f.Tail, 0f, 0f, -0.09f, 0.07f, 0.07f, 0.19f, fur);
        B(f, f.Tail, 0f, 0.13f, -0.15f, 0.065f, 0.23f, 0.065f, fur);
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, 0.01f, 0.48f, 0.36f, 0.4f, fur);
        for (int s = -1; s <= 1; s += 2)
        {
            B(f, head, s * 0.115f, 0.215f, 0.215f, 0.1f, 0.1f, 0.02f, _make == Make.Steel ? new Color(0.2f, 0.65f, 1f) : new Color(0.75f, 0.95f, 0.2f));
            B(f, head, s * 0.112f, 0.215f, 0.224f, 0.036f, 0.085f, 0.018f, Ink);
            var ear = f.Pivot("Ear", head, V(s * 0.155f, 0.35f, -0.02f));
            B(f, ear, 0f, 0.045f, 0f, 0.13f, 0.1f, 0.09f, fur);
            B(f, ear, 0f, 0.12f, 0f, 0.065f, 0.07f, 0.065f, fur);
        }
        B(f, head, 0f, 0.1f, 0.23f, 0.2f, 0.1f, 0.06f, White);
        B(f, head, 0f, 0.14f, 0.26f, 0.065f, 0.04f, 0.025f, Pink);

        LeftGrip();
        f.ArmL.localScale = V(1f, 1.25f, 1f);
        var shield = f.Pivot("Shield", GripL, V(0.13f, -0.1f, 0.13f));
        switch (_make)
        {
            case Make.Wood:
                B(f, shield, 0f, 0f, 0f, 0.46f, 0.58f, 0.05f, Wood);
                foreach (float y in new[] { -0.135f, 0.135f })
                {
                    B(f, shield, 0f, y, 0.022f, 0.34f, 0.2f, 0.018f, WoodDark);
                    B(f, shield, 0f, y, 0.028f, 0.27f, 0.13f, 0.024f, Wood);
                }
                B(f, shield, 0.185f, 0f, 0.055f, 0.07f, 0.07f, 0.07f, Brass);
                foreach (float y in new[] { -0.19f, 0.19f }) B(f, shield, -0.235f, y, 0f, 0.035f, 0.09f, 0.07f, Brass);   // its hinges
                B(f, f.Grip, 0f, 0.01f, 0f, 0.05f, 0.14f, 0.05f, WoodDark);   // a rolling pin
                B(f, f.Grip, 0f, -0.21f, 0f, 0.12f, 0.3f, 0.12f, new Color(0.75f, 0.45f, 0.2f));
                B(f, f.Grip, 0f, -0.395f, 0f, 0.05f, 0.08f, 0.05f, WoodDark);
                break;
            default:
                B(f, shield, 0f, 0f, 0f, 0.5f, 0.68f, 0.05f, Steel);
                B(f, shield, 0f, 0.365f, 0f, 0.32f, 0.07f, 0.048f, Steel);
                B(f, shield, 0f, 0.01f, 0.018f, 0.39f, 0.57f, 0.03f, Blue);
                B(f, shield, 0f, 0.01f, 0.026f, 0.07f, 0.59f, 0.04f, Steel);
                B(f, shield, 0f, 0.09f, 0.028f, 0.41f, 0.07f, 0.044f, Steel);
                B(f, shield, 0f, 0.09f, 0.05f, 0.13f, 0.13f, 0.04f, Brass);
                foreach (int s in new[] { -1, 1 }) B(f, shield, s * 0.16f, -0.345f, 0f, 0.05f, 0.06f, 0.04f, SteelDark);
                B(f, head, 0f, 0.33f, -0.005f, 0.52f, 0.13f, 0.45f, Steel);   // the helm, open at the face
                B(f, head, 0f, 0.13f, -0.09f, 0.515f, 0.32f, 0.27f, Steel);
                B(f, head, 0f, 0.44f, -0.06f, 0.08f, 0.13f, 0.4f, Blue);
                foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, 0.005f, 0f, 0.18f, 0.09f, 0.21f, Steel);
                B(f, f.Grip, 0f, 0.01f, 0f, 0.05f, 0.14f, 0.05f, Blue);
                B(f, f.Grip, 0f, -0.075f, 0f, 0.19f, 0.035f, 0.06f, Brass);
                B(f, f.Grip, 0f, -0.28f, 0f, 0.075f, 0.38f, 0.026f, Steel);
                break;
        }

        Rest = Rest with { R = V(-20f, 0f, 20f), HR = V(-128f, 22f), L = V(-78f, 26f), HL = V(0f, 6f), Head = V(4f) };
        Stride = Rest with { Torso = V(4f), Head = V(0f) };
        Swing = 5f;
        K aside = Rest with { R = V(-160f, 0f, 26f), HR = V(-205f, 0f, 24f), L = V(-70f, -28f), HL = V(0f, -34f), Torso = V(-10f, 14f), Head = V(4f, -12f), LegL = -16f, LegR = 16f };
        K blow = Rest with { R = V(-66f, -8f), HR = V(-72f, -8f), L = V(-86f, -44f), HL = V(-14f, -46f), Torso = V(18f, -14f), Head = V(-10f, 12f), At = V(0f, 0f, 0.1f), LegL = 28f, LegR = -34f, Snap = true };
        Define("Hit", new[] { Rest, aside with { T = 0.42f }, blow with { T = 0.5f }, blow with { T = 0.68f }, Rest with { T = 1f } }, (0.49f, () => Strike()));
        // A blow from the front: taken on the shield, he slides back a little and leans into it again.
        K brace = Rest with { L = V(-84f, 24f), Torso = V(12f), Head = V(8f), Low = 0.04f, LegL = -26f, LegR = 26f };
        Define("Block", new[]
        {
            Rest, brace with { T = 0.2f }, brace with { T = 0.35f },
            brace with { T = 0.41f, At = V(0f, 0f, -0.1f), Torso = V(-9f), HL = V(-13f, 6f), Head = V(-2f), Snap = true },
            brace with { T = 0.7f, At = V(0f, 0f, -0.03f) }, Rest with { T = 1f },
        }, (0.36f, () =>
        {
            Vector3 at = GripL.TransformPoint(V(0.13f, -0.02f, 0.2f));
            BossFx.Burst(at, 9, 0.045f, _make == Make.Wood ? new Color(0.75f, 0.45f, 0.2f) : Spark, 1.7f, 0.3f, 4f);
            BossFx.Ring(new Vector3(at.x, 0.02f, at.z), 0.22f, White);
        }));
        // Steel only: the shield driven into the ground, and he sits tight behind it.
        K dug = Rest with { L = V(-62f, 26f), HL = V(0f, 4f), Torso = V(8f), Head = V(-2f), Low = 0.075f, LegL = -34f, LegR = 34f };
        Define("Plant", new[]
        {
            Rest, Rest with { T = 0.4f, L = V(-118f, 22f), HL = V(-6f, 4f), Torso = V(-10f), At = V(0f, 0.05f) },
            dug with { T = 0.52f, Snap = true }, dug with { T = 1.9f }, Rest with { T = 2.3f },
        }, (0.5f, () =>
        {
            Vector3 at = GripL.TransformPoint(V(0.13f, -0.3f, 0.13f)); at.y = 0.03f;
            BossFx.Ring(at, 0.55f, Steel);
            BossFx.Burst(at, 10, 0.07f, new Color(0.4f, 0.28f, 0.14f), 1.5f, 0.35f, 5f);
        }));
    }
}

// The assassin in a dog's clothing: a painted dog's face tied over his own, his ears and tail giving him away. While
// his mana is full a straw double floats over him: the next blow lands on it, and he leaps at whoever struck.
sealed class MaskCat : Actor
{
    static readonly Color Fur = new Color(0.34f, 0.2f, 0.42f), Suit = new Color(0.075f, 0.05f, 0.1f), Mask = new Color(0.95f, 0.75f, 0.45f);
    static readonly Color Patch = new Color(0.4f, 0.17f, 0.05f), Ink = new Color(0.02f, 0.018f, 0.02f), Tongue = new Color(0.95f, 0.22f, 0.28f);
    static readonly Color Claw = new Color(0.78f, 0.84f, 0.9f), String = new Color(0.7f, 0.05f, 0.04f), Slash = new Color(0.95f, 0.98f, 1f);
    static readonly Vector3 Thrower = new Vector3(1.35f, 0f, 1.9f);   // where the one that hits it stands in the show, off to one side

    readonly Transform[] _tail = new Transform[4];
    Transform _charm;                          // the straw double it keeps ready
    bool _gone;
    StrawDoll _doll;                           // the one it left behind: whoever was after the cat is after this now
    public bool Ready;                         // its mana is full: the next blow lands on the double

    static void B(BlockFigure f, Transform on, float x, float y, float z, float w, float h, float d, Color c, float rz = 0f) =>
        f.Box(on, V(x, y, z), V(w, h, d), c, V(0f, 0f, rz), shadow: Mathf.Min(w, Mathf.Min(h, d)) > 0.025f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Suit, feet: Fur, torso: Suit, sleeves: Fur, paws: Fur, girth: 0.86f, paw: 1.2f);
        B(f, f.Torso, 0f, 0.06f, 0f, 0.33f, 0.05f, 0.245f, String);
        Transform on = f.Torso;
        for (int i = 0; i < _tail.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.05f, -0.1f) : V(0f, 0f, -0.13f));
            B(f, on, 0f, 0f, -0.07f, 0.065f - i * 0.005f, 0.065f - i * 0.005f, 0.15f, Fur);
        }
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, -0.01f, 0.46f, 0.36f, 0.36f, Fur);
        B(f, head, 0f, 0.2f, -0.012f, 0.474f, 0.035f, 0.386f, String);
        for (int s = -1; s <= 1; s += 2)
        {
            var ear = f.Pivot("Ear", head, V(s * 0.14f, 0.35f, -0.06f));
            B(f, ear, 0f, 0.05f, 0f, 0.13f, 0.11f, 0.08f, Fur);
            B(f, ear, 0f, 0.135f, 0f, 0.065f, 0.08f, 0.055f, Fur);
            B(f, ear, 0f, 0.05f, 0.04f, 0.06f, 0.06f, 0.014f, Tongue);
        }
        // The mask, a size too big and a little askew.
        var mask = f.Pivot("Mask", head, V(0f, 0.16f, 0.21f), V(0f, 0f, -5f));
        B(f, mask, 0f, 0f, 0f, 0.5f, 0.38f, 0.045f, Mask);
        B(f, mask, 0.12f, 0.07f, 0.01f, 0.2f, 0.2f, 0.046f, Patch);
        for (int s = -1; s <= 1; s += 2)
        {
            B(f, mask, s * 0.12f, 0.06f, 0.02f, 0.1f, 0.1f, 0.03f, White);
            B(f, mask, s * 0.12f, 0.06f, 0.026f, 0.05f, 0.05f, 0.034f, Ink);
            B(f, mask, s * 0.28f, 0.04f, 0.008f, 0.1f, 0.27f, 0.04f, Patch, s * 14f);
        }
        B(f, mask, 0f, -0.06f, 0.035f, 0.19f, 0.11f, 0.07f, White);
        B(f, mask, 0f, -0.025f, 0.07f, 0.09f, 0.055f, 0.03f, Ink);
        B(f, mask, 0f, -0.145f, 0.035f, 0.075f, 0.1f, 0.03f, Tongue);

        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
            for (int i = -1; i <= 1; i++) B(f, paw, i * 0.042f, -0.12f, 0.01f, 0.022f, 0.19f, 0.03f, Claw);

        Rest = Rest with { R = V(-42f, 14f), L = V(-42f, -14f), HR = V(-64f, 6f), HL = V(-64f, -6f), Torso = V(20f), Head = V(-18f), Low = 0.05f };
        Stride = Rest with { R = V(58f, 0f, 16f), L = V(58f, 0f, -16f), HR = V(70f, 8f), HL = V(70f, -8f), Torso = V(34f), Head = V(-30f), Low = 0.02f };
        Swing = 10f;
        K right = Rest with { R = V(-140f, 40f), HR = V(-165f, 30f), Torso = V(4f, 24f), Head = V(-6f, -22f), LegL = -20f, LegR = 20f };
        K left = Rest with { L = V(-140f, -40f), HL = V(-165f, -30f), Torso = V(4f, -24f), Head = V(-6f, 22f), LegL = 20f, LegR = -20f };
        Define("Claw", new[]
        {
            Rest, right with { T = 0.14f },
            left with { T = 0.23f, R = V(-55f, -26f), HR = V(-60f, -30f), Torso = V(22f, -24f), At = V(0f, 0f, 0.14f), Snap = true },
            left with { T = 0.33f, R = V(-52f, -26f), HR = V(-56f, -30f), At = V(0f, 0f, 0.14f) },
            right with { T = 0.42f, L = V(-55f, 26f), HL = V(-60f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f), At = V(0f, 0f, 0.16f), Snap = true },
            right with { T = 0.5f, L = V(-52f, 26f), HL = V(-56f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f), At = V(0f, 0f, 0.16f) },
            Rest with { T = 0.7f },
        }, (0.22f, () => Swipe(1)), (0.41f, () => Swipe(-1)));
        _charm = f.Pivot("Charm", f.Body, V(0f, 1.42f));
        StrawDoll.Build((at, size, color, turn) => f.Box(_charm, (at - V(0f, 0.5f)) * 0.42f, size * 0.42f, color, V(0f, 0f, turn), shadow: false));

        // A puff where it was, a puff beside whoever struck, and it is standing there with its claws up.
        float yaw = Mathf.Atan2(Thrower.x, Thrower.z) * Mathf.Rad2Deg;
        Vector3 there = Thrower * (1f / 0.54f), near = there * (1f - 0.55f / Thrower.magnitude);
        K hit = Rest with { At = V(0f, 0f, -0.08f), Torso = V(-6f) };
        K On(K k, float ahead = 0f) => k with { Yaw = yaw, At = near + there * (ahead * 0.08f) };
        Define("Swap", new[]
        {
            Rest, hit with { T = 0.05f, Snap = true }, hit with { T = 0.1f },
            On(right with { T = 0.11f }), On(right with { T = 0.27f }),
            On(left with { T = 0.36f, R = V(-55f, -26f), HR = V(-60f, -30f), Torso = V(24f, -24f), Snap = true }), On(left with { T = 0.48f, R = V(-52f, -26f), HR = V(-56f, -30f) }),
            On(right with { T = 0.58f, L = V(-55f, 26f), HL = V(-60f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f), Snap = true }, 1f),
            On(right with { T = 0.7f, L = V(-52f, 26f), HL = V(-56f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f) }, 1f),
            On(Rest with { T = 0.95f }), On(right with { T = 1.25f }), On(right with { T = 1.35f }),
            On(left with { T = 1.44f, R = V(-55f, -26f), HR = V(-60f, -30f), Torso = V(24f, -24f), Snap = true }), On(left with { T = 1.56f, R = V(-52f, -26f), HR = V(-56f, -30f) }),
            On(right with { T = 1.66f, L = V(-55f, 26f), HL = V(-60f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f), Snap = true }, 1f),
            On(right with { T = 1.78f, L = V(-52f, 26f), HL = V(-56f, 30f), R = V(-30f, 10f), HR = V(-60f), Torso = V(22f, 24f) }, 1f),
            On(Rest with { T = 2.05f }),
        }, (0.1f, () => { BossFx.Puff(World(0f, 0.4f, 0f), 0.24f, 18); _doll = StrawDoll.Drop(World(0f, 0f, 0f), Tall); _gone = true; Ready = false; }),
           (0.15f, () => { BossFx.Puff(World(0f, 0.3f, -0.3f), 0.17f, 14); _gone = false; }), (0.35f, () => Swipe(1)), (0.57f, () => Swipe(-1)),
           (1.43f, () => Swipe(1)), (1.65f, () => Swipe(-1)));
    }

    // The show: somebody off to one side throws at it while its mana is full, another before it is about to strike. The
    // cat goes for the thrower; both of them go on at the straw one until it is done for.
    public Action<float> Ambush()
    {
        const float Aims = 0.7f, Winds = 0.35f;
        var spot = new GameObject("Thrower").transform;
        spot.position = Thrower;
        Vector3 way = -Thrower.normalized;
        spot.rotation = Quaternion.LookRotation(way);
        var thrower = BlockFigure.Create(TroopFigure.ThrowingDog, spot, 0.6f);
        Ready = true;
        Self.Damaged += _ => { if (Ready) Play("Swap"); };
        Strike = () => { thrower.Flash(); BossFx.Burst(spot.position + V(0f, 0.35f), 6, 0.05f, White, 1.6f, 0.25f, 4f); };
        var fighter = Foil(V(0f, 0f, 0.72f), TroopFigure.BoneDog, 0.55f);
        var beats = new List<(float at, Action what)>
        {
            (Aims, () => thrower.WindUp(way, Winds)),
            (Aims + Winds, () => { thrower.Strike(way); thrower.Throw(Self, 7f, 1f, thrower); }),
            (2.15f, () => thrower.WindUp(way, Winds)),
            (2.15f + Winds, () => { thrower.Strike(way); thrower.Throw(_doll.Body, 7f, 1f, thrower); }),
        };
        foreach (float at in new[] { 1.75f, 2.75f, 3.6f })
        {
            beats.Add((at, () => fighter.WindUp(Vector3.back, Winds)));
            beats.Add((at + Winds, () => fighter.Strike(Vector3.back)));
            beats.Add((at + Winds + 0.07f, () => _doll.Body.TakeDamage(1f, fighter)));
        }
        return t =>
        {
            for (int i = beats.Count - 1; i >= 0; i--)
                if (t >= beats[i].at) { var what = beats[i].what; beats.RemoveAt(i); what(); }
        };
    }

    static readonly Color White = new Color(0.95f, 0.93f, 0.88f);

    void Swipe(int side)
    {
        for (int i = -1; i <= 1; i++)
            Cut(World(0f, 0.58f + i * 0.07f, 0.16f), F.Body.rotation * Quaternion.Euler(0f, 0f, side * 38f), 0.6f * Tall, 95f, Slash, 0.025f);
        Strike();
    }

    protected override void Also(K now)
    {
        F.Body.gameObject.SetActive(!_gone);
        _charm.gameObject.SetActive(Ready);
        _charm.localPosition = V(0f, 1.42f + 0.045f * Mathf.Sin(Time.time * 3.2f));
        _charm.localRotation = Quaternion.Euler(0f, 35f * Mathf.Sin(Time.time * 1.6f), 10f * Mathf.Sin(Time.time * 3.2f + 1f));
        for (int i = 0; i < _tail.Length; i++)
            _tail[i].localRotation = Quaternion.Euler((i == 0 ? 20f - 15f * Walking : 27f - 20f * Walking) + Mathf.Sin(Time.time * 4f - i) * 5f, Mathf.Sin(Time.time * 2.6f - i * 0.8f) * 9f, 0f);
    }

    // What the blow really hit. It has a life of its own and stands there until that is gone.
    sealed class StrawDoll : MonoBehaviour
    {
        static readonly Color Straw = new Color(0.85f, 0.58f, 0.16f), StrawDark = new Color(0.5f, 0.29f, 0.06f);
        const float Blows = 4f;   // it takes in the show
        float _age, _life = 1f, _dead = -1f;
        Transform _bar, _left;
        public Damageable Body { get; private set; }

        public static StrawDoll Drop(Vector3 at, float tall)
        {
            var doll = new GameObject("Straw").AddComponent<StrawDoll>();
            var t = doll.transform;
            t.position = at;
            t.localScale = Vector3.one * tall;
            Build((at_, size, color, turn) => BlockFigure.Cube(t, at_, size, color, V(0f, 0f, turn)));
            doll._bar = new GameObject("Bar").transform;
            doll._bar.SetParent(t, false);
            doll._bar.localPosition = V(0f, 1.16f);
            BlockFigure.Cube(doll._bar, Vector3.zero, V(0.78f, 0.12f, 0.05f), Ink, default, false);
            doll._left = new GameObject("Life").transform;
            doll._left.SetParent(doll._bar, false);
            doll._left.localPosition = V(-0.36f, 0f);
            BlockFigure.Cube(doll._left, V(0.36f, 0f), V(0.72f, 0.07f, 0.08f), new Color(0.85f, 0.05f, 0.04f), default, false);
            doll.Body = doll.gameObject.AddComponent<Damageable>();
            doll.Body.Damaged += _ => doll.Hit();
            return doll;
        }

        // Its boxes, at one body height: where, how big, what colour, turned by.
        public static void Build(Action<Vector3, Vector3, Color, float> box)
        {
            void Box(float x, float y, float z, float w, float h, float d, Color c, float rz = 0f) => box(V(x, y, z), V(w, h, d), c, rz);
            Box(0f, 0.3f, 0f, 0.28f, 0.5f, 0.2f, Straw);
            Box(0f, 0.3f, 0f, 0.3f, 0.05f, 0.22f, String);
            Box(0f, 0.45f, 0f, 0.66f, 0.11f, 0.11f, Straw);
            Box(0f, 0.72f, 0f, 0.36f, 0.32f, 0.3f, Straw);
            Box(0f, 0.57f, 0f, 0.26f, 0.04f, 0.23f, StrawDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s * 0.36f, 0.45f, 0f, 0.1f, 0.16f, 0.16f, StrawDark);
                Box(s * 0.085f, 0.75f, 0.152f, 0.09f, 0.025f, 0.014f, Ink, 45f);
                Box(s * 0.085f, 0.75f, 0.154f, 0.09f, 0.025f, 0.014f, Ink, -45f);
                Box(s * 0.1f, 0.91f, 0f, 0.07f, 0.1f, 0.05f, StrawDark, -s * 16f);
            }
        }

        void Hit()
        {
            if (_dead >= 0f) return;
            _age = 0f;
            _life -= 1f / Blows;
            BossFx.Burst(transform.position + V(0f, 0.3f), 9, 0.05f, Straw, 1.6f, 0.35f, 5f);
            _left.localScale = V(Mathf.Max(0.001f, _life), 1f, 1f);
            if (_life > 0.01f) return;
            _dead = 0f;
            _bar.gameObject.SetActive(false);
            BossFx.Burst(transform.position + V(0f, 0.25f), 16, 0.07f, Straw, 2f, 0.45f, 5f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_dead >= 0f) _dead += Time.deltaTime;
            float shake = _age < 0.5f ? Mathf.Sin(_age * 45f) * 8f * (1f - _age * 2f) : 0f, k = Mathf.Clamp01(_dead / 0.35f);
            transform.rotation = Quaternion.Euler(-88f * k * k, 0f, shake);
            transform.position = new Vector3(transform.position.x, 0.1f * transform.localScale.y * k, transform.position.z);
        }
    }
}
