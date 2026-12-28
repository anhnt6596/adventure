using System;
using UnityEngine;
using static DogParts;

// The one who lives in a ship's barrel. While the troops are drawn up his head is out of it, the lid for a hat; a coward,
// he stays down in it for the whole fight, blows his darts through the hole in its front, and only his feet come out below to
// walk. Once the barrel breaks (Break) he goes on in his drawers, one paw held before them.
sealed class BarrelDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.9f, 0.86f, 0.78f), Ear = new Color(0.035f, 0.03f, 0.03f), Blush = new Color(1f, 0.3f, 0.28f), Drawers = new Color(0.95f, 0.16f, 0.12f);
    static readonly Color Wood = new Color(0.58f, 0.24f, 0.07f), WoodDark = new Color(0.27f, 0.1f, 0.03f), LidWood = new Color(0.44f, 0.17f, 0.04f);
    static readonly Color Iron = new Color(0.5f, 0.56f, 0.64f), Dark = new Color(0.012f, 0.01f, 0.012f);
    static readonly Color Bamboo = new Color(0.44f, 0.5f, 0.06f), Knot = new Color(0.16f, 0.22f, 0.02f), Point = new Color(0.8f, 0.84f, 0.9f);
    static readonly Color Tuft = new Color(1f, 0.16f, 0.1f), Venom = new Color(0.3f, 1f, 0.08f), VenomDark = new Color(0.08f, 0.5f, 0.03f);
    const float High = 0.64f, Carry = 0.28f;   // the barrel; off the ground on the march
    const float Up = 0.17f, Down = -0.19f, Ducks = 9f;      // where he stands in it, against on the ground; how fast from one to the other
    const float Hole = 0.32f, Slide = 0.4f, Fires = 0.55f;   // its height; how far the pipe comes out of it; when the dart goes
    static readonly Action<Transform> Dart = on => Darts(on, false), Poisoned = on => Darts(on, true);
    const float Breaks = 0.05f, Lies = 1.7f;                 // into its move; how long what is left of it lies there
    const float Reach = 23.3f, Lift = 0.07f, Apart = 0.15f;   // of a leg on the march, in degrees; a foot off the ground; from the middle
    const int Staves = 10;

    // Down in the barrel as in the middle of a fight, though none is going on (the troop page); in a battle, while it is fought.
    public bool InFight;

    Transform _barrel, _lid, _blush, _pipe, _held, _blown, _cheeks, _bareMuzzle;
    readonly Transform[] _staves = new Transform[Staves], _hoops = new Transform[2];
    float _carried, _settle = 1f, _since, _up = 1f, _pace, _hip;
    bool _bare;
    Key _bareRest, _bareStride;
    Move _burst, _bareBlow;

    public static void Build(BlockFigure f) => new BarrelDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Fur, sleeves: Fur, paws: White, girth: 1.05f, stature: 0.8f, paw: 1.25f);
        _hip = f.LegL.localPosition.y;
        B(f, f.Torso, 0f, 0.05f, 0f, 0.42f, 0.13f, 0.315f, Drawers);   // his drawers
        Tail(f, Fur, White);
        f.Tail.localPosition = V(0f, 0.13f, -0.13f);
        var head = Head(f, Fur);
        foreach (int s in Sides) { Eye(f, head, s, 0.19f, 0.09f, 0.11f); Floppy(f, head, s, Ear, 0.22f); }
        B(f, head, 0f, 0.08f, 0.25f, 0.25f, 0.13f, 0.12f, White);
        B(f, head, 0f, 0.13f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        _blush = f.Pivot("Blush", head, Vector3.zero);
        foreach (int s in Sides) B(f, _blush, s * 0.18f, 0.105f, 0.213f, 0.085f, 0.05f, 0.036f, Blush);
        _cheeks = f.Pivot("Cheeks", head, V(0f, 0.075f, 0.24f));
        foreach (int s in Sides) B(f, _cheeks, s * 0.13f, 0f, 0f, 0.13f, 0.13f, 0.13f, White);
        _held = f.Pivot("Held", f.Grip, V(0f, -0.05f), V(90f));      // in his paw, its mouth away from him
        _blown = f.Pivot("Blown", head, V(0f, 0.065f, 0.44f));       // and at his lips
        foreach (var pipe in new[] { _held, _blown }) Pipe(f, pipe);

        _barrel = f.Pivot("Barrel", f.Body, Vector3.zero);
        f.Octagon(_barrel, V(0f, 0.1f), 0.67f, 0.18f, Wood);   // its foot just off the ground, clear of his soles
        f.Octagon(_barrel, V(0f, 0.32f), 0.77f, 0.3f, Wood);
        f.Octagon(_barrel, V(0f, High - 0.09f), 0.67f, 0.18f, Wood);
        foreach (float y in new[] { 0.172f, 0.475f }) f.Octagon(_barrel, V(0f, y), 0.804f, 0.055f, Iron);
        for (int i = 0; i < 4; i++)
        {
            var face = f.Pivot("Face", _barrel, Vector3.zero, V(0f, 90f * i));
            foreach (float x in new[] { -0.115f, 0.115f }) B(f, face, x, 0.32f, 0.386f, 0.016f, 0.25f, 0.016f, WoodDark);
        }
        foreach (int side in Sides)   // the ship's mark
        {
            var mark = f.Pivot("Mark", _barrel, V(0f, Hole), V(0f, side * 90f));
            B(f, mark, 0f, 0f, 0.388f, 0.14f, 0.05f, 0.026f, White);
            foreach (int s in Sides) foreach (int u in Sides) B(f, mark, s * 0.07f, u * 0.028f, 0.394f, 0.05f, 0.052f, 0.03f, White);
        }
        B(f, _barrel, 0f, Hole, 0.388f, 0.2f, 0.2f, 0.026f, Iron);
        B(f, _barrel, 0f, Hole, 0.41f, 0.145f, 0.145f, 0.05f, Dark);
        _pipe = f.Pivot("Pipe", _barrel, V(0f, Hole));
        Pipe(f, _pipe);

        _lid = f.Pivot("Lid", f.Body, V(0f, High));
        f.Octagon(_lid, V(0f, 0.038f), 0.69f, 0.06f, LidWood);   // a hair over the rim it lies on
        B(f, _lid, 0f, 0.078f, 0f, 0.5f, 0.045f, 0.1f, WoodDark);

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
                B(f, part, 0f, 0f, 0.385f + k % 2 * 0.008f, 0.33f, 0.05f, 0.03f, Iron);
            }
        }

        // His darts leave the pipe's mouth, whichever pipe he blows.
        f.Holding = BlockFigure.Hold.Crossbow;
        f.Bolt = Dart;
        f.Breaks = Burst;
        f.Muzzle = f.Pivot("Muzzle", _pipe, V(0f, 0f, 0.4f));
        _bareMuzzle = f.Pivot("BareMuzzle", _blown, V(0f, 0f, 0.4f));

        // A: how far up out of it he is, or, with no barrel, the pipe at his lips.
        Rest = new Key { A = 1f };
        Stride = Rest with { A = 0f, Low = -0.1f };
        ArmSwing = 0f;
        var duck = Rest with { A = 0f, LegL = 0f, LegR = 0f };
        Attack = new Move(1f, new[] { duck with { T = 0.01f }, duck with { T = 0.99f }, Rest with { T = 1f } }, (Fires, Blow));

        // Bare: the pipe on his shoulder, the other paw where it is most needed.
        _bareRest = new Key { R = V(-46f, 0f, 24f), Held = V(-192f, 0f, 20f), L = V(-34f, 48f), Head = V(0f, 14f), Low = 0.02f };
        _bareStride = _bareRest with { Head = V(0f), Low = 0f };
        var lips = _bareRest with { R = V(-108f, -38f), L = V(-104f, 38f), Held = V(-90f), Torso = V(-4f), Head = V(0f), A = 1f, LegL = -10f, LegR = 10f };
        var spit = lips with { Torso = V(12f), Head = V(-10f), At = V(0f, 0f, -0.03f), Snap = true };
        _bareBlow = new Move(1.1f, new[]
        {
            lips with { T = 0.2f }, lips with { T = Fires - 0.04f, Torso = V(-14f), Head = V(6f) }, spit with { T = Fires + 0.02f },
            spit with { T = 0.7f, Snap = false }, lips with { T = 0.8f }, _bareRest with { T = 1.1f },
        }, (Fires, Blow));

        var shock = _bareRest with { R = V(-150f, 0f, 40f), L = V(-150f, 0f, -40f), Held = V(-170f, 0f, 60f), Torso = V(-8f), Head = V(-10f), LegL = 0f, LegR = 0f };
        // Out at once, a start of shock, and on with the fight.
        _burst = new Move(0.6f, new[]
        {
            duck with { T = 0.02f }, shock with { T = Breaks + 0.05f }, shock with { T = 0.3f }, _bareRest with { T = 0.6f },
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
        foreach (float z in new[] { -0.1f, 0.06f, 0.2f, 0.345f }) B(f, on, 0f, 0f, z, 0.13f, 0.13f, 0.035f, Knot);   // ridges round it
    }

    // The barrel bursts round him, and he stands there bare.
    public void Burst() => Play(_burst);

    // The barrel gone for good; long ago, and nothing of it lies about any more.
    public void Break(bool longAgo)
    {
        _bare = true;
        _since = longAgo ? 99f : 0f;
        Rest = _bareRest;
        Stride = _bareStride;
        ArmSwing = 9f;
        Attack = _bareBlow;
        F.Muzzle = _bareMuzzle;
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

    // The puff at the pipe's mouth; the dart itself is the figure's shot (BlockFigure.Fire).
    void Blow()
    {
        Vector3 mouth = F.Muzzle.position;
        BossFx.Puff(mouth, 0.09f, 8);
        if (F.Bolt == Poisoned) BossFx.Burst(mouth, 6, 0.045f, Venom, 0.8f, 0.35f, 5f);
    }

    // Short quick steps under the barrel: the foot on the ground goes back just as fast as the ground does, the other comes
    // forward through the air.
    float March(float dt)
    {
        if (_carried <= 0f) return 0f;
        F.Body.localPosition = Vector3.zero;
        float leg = F.LegL.localPosition.y;
        _pace = Mathf.Repeat(_pace + F.Pace * dt / (4f * leg * Mathf.Sin(Reach * Mathf.Deg2Rad) * Tall), 1f);
        for (int i = 0; i < 2; i++)
        {
            var one = i == 0 ? F.LegL : F.LegR;
            float p = Mathf.Repeat(_pace + i * 0.5f, 1f) * 2f, back = p < 1f ? p * 2f - 1f : 1f - 2f * Mathf.SmoothStep(0f, 1f, p - 1f);
            one.localPosition = V((i * 2 - 1) * Apart, leg + (p < 1f ? 0f : Lift * Mathf.Sin((p - 1f) * Mathf.PI)), 0f);
            one.localRotation = Quaternion.Euler(Reach * back * _carried, 0f, 0f);
        }
        return -Mathf.Sin(_pace * Mathf.PI * 2f);
    }

    static float Ramp(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - from) / (to - from)));

    protected override void Also(float lean)
    {
        float dt = Time.deltaTime, t = Time.time;
        bool fight = InFight || F.InPlay;
        F.Bolt = F.Venomous ? Poisoned : Dart;
        bool marching = Walking > 0f, blowing = Playing(Attack);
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

        float slid = 1f - Mathf.SmoothStep(0f, 1f, _up);   // out of the hole whenever he is down in the barrel
        float breath = blowing ? Ramp(0.2f, Fires - 0.04f, Age) - Ramp(Fires - 0.02f, Fires + 0.05f, Age) : 0f;
        float kick = blowing ? Ramp(Fires - 0.02f, Fires + 0.03f, Age) - Ramp(Fires + 0.05f, Fires + 0.22f, Age) : 0f;

        _barrel.localPosition = V(0f, (Carry + 0.03f * Mathf.Abs(side)) * _carried);
        _barrel.localRotation = Quaternion.Euler(-kick * 7f, 0f, side * -3.5f * _carried + shake * 4f);
        _barrel.localScale = V(1f + shake * 0.03f + breath * 0.13f, 1f - shake * 0.04f + breath * 0.04f, 1f + shake * 0.03f + breath * 0.13f);
        _pipe.gameObject.SetActive(!_bare && slid > 0f);
        _pipe.localPosition = V(0f, Hole, Slide * slid - 0.07f * breath - 0.05f * kick);   // a little in and out with each dart
        _barrel.gameObject.SetActive(!_bare);

        bool lying = _bare && _since < Lies + 0.3f;
        _lid.gameObject.SetActive(!_bare || lying);
        if (lying) Fly(_since += dt);
        else if (!_bare)
        {
            // The lid lies on the barrel till his head comes up under it.
            _up = Mathf.MoveTowards(_up, A > 0.5f && !fight && _carried <= 0f ? 1f : 0f, dt * Ducks);
            F.Torso.localPosition = V(0f, _hip + Carry * _carried + Mathf.Lerp(Down, Up, Mathf.SmoothStep(0f, 1f, _up)), -0.08f * (1f - _up));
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
        bool lips = _bare && A > 0.9f;
        _held.gameObject.SetActive(!lips);
        _blown.gameObject.SetActive(lips);
        _blush.gameObject.SetActive(_bare);
        _cheeks.gameObject.SetActive(_bare && breath > 0.02f);
        _cheeks.localScale = V(1f, 1f, 1f) * (0.7f + 0.75f * breath);
        F.Head.gameObject.SetActive(_bare || _up > 0f);
        foreach (var part in new[] { F.ArmL, F.ArmR, F.Tail }) part.gameObject.SetActive(_bare);
    }

    // The staves fall open like a flower, the hoops drop round his feet and the lid comes down behind him; then they fade away.
    void Fly(float since)
    {
        float fall = Mathf.Clamp01(since / 0.4f), k = Mathf.Clamp01(since / 0.6f);
        float left = Mathf.Clamp01(1f - (since - Lies) / 0.3f);
        foreach (var part in _staves) F.FadePart(part, left);
        foreach (var part in _hoops) F.FadePart(part, left);
        F.FadePart(_lid, left);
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
