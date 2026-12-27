using UnityEngine;
using static DogParts;

// Lord Mun, the first chapter's boss: a black cat with one eye, a great hook for a left hand and a wooden right leg, the
// chief of a band of robbers: a violet cloth round his head, a shaggy hide over his shoulders, his chest bare. He walks with a
// limp and his nose in the air, and strikes by bringing the hook down, a blade of wind going out from it three squares ahead, through all it meets; his skill swings it round him, about the wooden leg, in a half-moon that takes all before him.
sealed class MunCat : KeyedMoves, IEnthroned
{
    static readonly Color Fur = new Color(0.03f, 0.025f, 0.045f), Violet = new Color(0.2f, 0.03f, 0.5f), Hide = new Color(0.24f, 0.21f, 0.3f);
    static readonly Color Steel = new Color(0.62f, 0.69f, 0.78f), Iron = new Color(0.12f, 0.13f, 0.16f), Wood = new Color(0.5f, 0.23f, 0.075f);
    static readonly Color Cloth = new Color(0.06f, 0.035f, 0.12f), Muzzle = new Color(0.075f, 0.065f, 0.1f), Pink = new Color(1f, 0.3f, 0.36f);
    static readonly Color Slash = new Color(0.95f, 0.98f, 1f), Trail = new Color(0.42f, 0.08f, 0.95f);
    const float Square = BattleField.Side, Long = Square * 3.25f;   // of his wind and his half-moon, from his middle; the game's numbers for them are the troop's own
    const float Begins = 0.62f, Sweep = 0.26f;               // his arm's swing round
    const float Cuts = 0.725f, Cutting = 0.18f, Reaches = 0.06f, Half = 90f;  // the half-moon: from the hook coming round to his side, at the hook's own pace; when what flies off it is among them; how far to each side
    const int Beats = 10;                                    // it is told of on its way round
    const float Step = 0.06f, Foot = 0.16f;                  // from one puff of smoke to the next; how far to the side they rise, the blade being aslant
    static readonly Color Smoke = new Color(0.8f, 0.81f, 0.84f);
    bool _sat;
    readonly Transform[] _tail = new Transform[5];
    Transform _sash, _knot, _belly;

    Move _loll, _rise, _fall;

    public static void Build(BlockFigure f) => new MunCat().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Cloth, feet: Fur, torso: Cloth, sleeves: Fur, paws: Fur, girth: 1.56f, paw: 1.3f);
        foreach (Transform old in f.LegR) old.gameObject.SetActive(false);
        B(f, f.LegR, 0f, -0.055f, 0f, 0.215f, 0.13f, 0.24f, Cloth);
        B(f, f.LegR, 0f, -0.1775f, 0f, 0.095f, 0.145f, 0.095f, Wood);

        f.AtlasBox(f.Torso, V(0f, 0.17f), V(0.6f, 0.35f, 0.45f), Around("munVest", "munChest", "munVest", "munVest", "munVest"));
        B(f, f.Torso, 0f, 0.045f, 0f, 0.65f, 0.085f, 0.5f, Violet);
        _belly = f.Pivot("Belly", f.Torso, V(0f, 0.16f, 0.2f));   // over the sash
        B(f, _belly, 0f, 0f, 0.045f, 0.43f, 0.2f, 0.17f, Fur);
        B(f, _belly, 0f, -0.005f, 0.1f, 0.32f, 0.14f, 0.11f, Muzzle);
        _sash = f.Pivot("Sash", f.Torso, V(-0.23f, 0.03f, 0.265f));   // its ends, hanging
        B(f, _sash, 0f, 0f, 0f, 0.09f, 0.08f, 0.06f, Violet);
        B(f, _sash, -0.03f, -0.1f, 0.002f, 0.06f, 0.17f, 0.03f, Violet);
        B(f, _sash, 0.035f, -0.075f, -0.004f, 0.055f, 0.13f, 0.03f, Violet);

        // The hide, one with the head's hole in it, its edge in tufts.
        B(f, f.Torso, 0f, 0.325f, 0f, 0.84f, 0.1f, 0.54f, Hide);
        foreach (var (x, long_) in new[] { (-0.35f, 0.09f), (-0.215f, 0.14f), (0.22f, 0.12f), (0.36f, 0.08f) }) B(f, f.Torso, x, 0.29f - long_ / 2f, 0.245f, 0.11f, long_, 0.05f, Hide);
        foreach (var (x, long_) in new[] { (-0.34f, 0.1f), (-0.17f, 0.17f), (0.027f, 0.22f), (0.185f, 0.16f), (0.345f, 0.11f) }) B(f, f.Torso, x, 0.29f - long_ / 2f, -0.245f, 0.13f, long_, 0.05f, Hide);
        foreach (int s in Sides) foreach (var (z, long_) in new[] { (-0.1f, 0.07f), (0.08f, 0.05f) }) B(f, f.Torso, s * 0.405f, 0.29f - long_ / 2f, z, 0.03f, long_, 0.12f, Hide);

        Transform on = f.Torso;
        for (int i = 0; i < _tail.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.03f, -0.24f) : V(0f, 0f, -0.125f));
            B(f, on, 0f, 0f, -0.065f, 0.106f - i * 0.013f, 0.106f - i * 0.013f, 0.145f, Fur);
        }

        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck + 0.03f));
        f.AtlasBox(head, V(0f, 0.18f, 0.01f), V(0.56f, 0.36f, 0.44f), new BlockFigure.AtlasFaces { px = "munSide", nx = "munFur", pz = "munFace", nz = "munFur", py = "munFur", ny = "munFur" });
        B(f, head, 0f, 0.08f, 0.255f, 0.25f, 0.13f, 0.08f, Muzzle);
        foreach (int s in Sides) B(f, head, s * 0.2f, 0.055f, 0.2f, 0.19f, 0.13f, 0.1f, Fur);   // jowls
        B(f, head, 0f, 0.135f, 0.3f, 0.075f, 0.045f, 0.03f, Pink);
        B(f, head, 0f, 0.335f, 0.01f, 0.6f, 0.11f, 0.48f, Violet);   // the cloth round his head
        _knot = f.Pivot("Knot", head, V(0.31f, 0.32f, -0.12f));    // tied at the side, its ends loose
        B(f, _knot, 0.02f, 0f, 0f, 0.07f, 0.09f, 0.09f, Violet);
        B(f, _knot, 0.05f, -0.09f, -0.035f, 0.035f, 0.17f, 0.065f, Violet, rz: 14f);
        B(f, _knot, 0.045f, -0.065f, 0.045f, 0.034f, 0.12f, 0.06f, Violet, rz: 24f);
        foreach (int s in Sides)
        {
            var ear = f.Pivot("Ear", head, V(s * 0.19f, 0.385f, -0.01f));
            B(f, ear, 0f, 0.045f, 0f, 0.16f, 0.1f, 0.1f, Fur);
            if (s < 0) B(f, ear, 0f, 0.125f, 0f, 0.085f, 0.075f, 0.075f, Fur);
            else B(f, ear, 0.05f, 0.11f, 0f, 0.045f, 0.045f, 0.075f, Fur);   // the other torn in some old fight
        }

        f.ArmL.GetChild(1).gameObject.SetActive(false);   // no left paw
        LeftGrip();
        // The hook, its point turned down and back at him when the arm is held out: it bites as it comes down.
        B(f, GripL, 0f, 0.005f, 0f, 0.19f, 0.13f, 0.21f, Iron);
        B(f, GripL, 0f, -0.115f, 0f, 0.065f, 0.14f, 0.065f, Steel);
        B(f, GripL, 0f, -0.215f, -0.075f, 0.066f, 0.07f, 0.23f, Steel);
        B(f, GripL, 0f, -0.15f, -0.155f, 0.054f, 0.09f, 0.054f, Steel);
        B(f, GripL, 0f, -0.09f, -0.155f, 0.032f, 0.05f, 0.032f, Steel);

        Rest = Rest with { R = V(6f, 0f, 24f), L = V(-38f, -8f, -20f), HeldL = V(-66f, -8f, -8f), Torso = V(-5f), Head = V(-3f) };
        Stride = Rest with { Torso = V(-2f), Head = V(-6f) };
        ArmSwing = 16f;
        Key raised = Rest with { L = V(-172f, 0f, -16f), HeldL = V(-196f, 0f, -10f), R = V(-34f, 0f, 30f), Torso = V(-14f, -16f), Head = V(8f, 14f), Yaw = -10f, LegL = 16f, LegR = -8f };
        Key struck = Rest with { L = V(-52f, 16f), HeldL = V(-74f, 12f), R = V(30f, 0f, 34f), Torso = V(24f, 16f), Head = V(-14f, -12f), Yaw = 8f, At = V(0f, 0f, 0.08f), Low = 0.04f, LegL = -30f, LegR = 18f, Snap = true };
        Attack = new Move(1.5f, new[] { Rest, raised with { T = 0.38f }, raised with { T = 0.46f }, struck with { T = 0.57f }, struck with { T = 0.8f }, Rest with { T = 1.2f }, Rest with { T = 1.5f } }, (0.56f, null));
        f.Gale = Wind;

        Key wind = Rest with { L = V(-70f, -100f), HeldL = V(0f, -190f, 90f), R = V(-56f, 30f), Torso = V(6f, -30f, 5f), Head = V(4f, 60f), Yaw = -48f, Low = 0.06f, LegL = 20f, LegR = 0f };
        Key mid = Rest with { L = V(-88f, -20f), HeldL = V(0f, -110f, 90f), R = V(10f, 0f, 60f), Torso = V(10f), Head = V(-4f), Low = 0.03f, LegL = -20f, LegR = 0f };
        Key round = Rest with { L = V(-84f, 30f), HeldL = V(0f, -60f, 90f), R = V(36f, 0f, 48f), Torso = V(10f, 34f, -5f), Head = V(-4f, -44f), Yaw = 36f, Low = 0.05f, LegL = -34f, LegR = 0f };
        var beats = new (float, System.Action)[Beats];
        for (int i = 0; i < Beats; i++) beats[i] = (Cuts + Cutting * (i + 1) / Beats + Reaches, null);
        Skill = new Move(2.4f, new[]
        {
            Rest, wind with { T = 0.4f }, wind with { T = 0.62f, Yaw = -56f }, mid with { T = Begins + Sweep * 0.5f, Snap = true }, round with { T = Begins + Sweep },
            round with { T = 1.35f, Yaw = 40f }, Rest with { T = 1.85f }, Rest with { T = 2.4f },
        }, beats);
        // On his throne, in the middle of it: leaning back, his legs out before him, the hook in the air, wagging it and pointing
        // with it as he holds forth. B: how far he sits so. His feet are at the cushion's height here; his seat's owner moves him (IEnthroned).
        Key lolling = Rest with { B = 1f, At = V(0f, -0.235f, -0.02f), Torso = V(-9f, 0f, 4f), Head = V(2f, -8f, -6f), L = V(-150f, 0f, -34f), HeldL = V(-176f, 0f, -24f), R = V(-34f, 0f, 26f), LegL = -86f, LegR = -84f };
        Key point = lolling with { L = V(-88f, -8f, 0f), HeldL = V(-112f, -8f, 0f), Torso = V(4f, 10f, 0f), Head = V(-6f, -8f, 3f) }, drawn = point with { L = V(-112f, -14f, 0f), HeldL = V(-140f, -14f, 0f), Torso = V(-4f, 2f, 2f) };
        Key wagged = lolling with { L = V(-150f, 0f, -14f), HeldL = V(-176f, 0f, 4f), Head = V(0f, 6f, 5f) };
        Key gather = Rest with { B = 0.35f, At = V(0f, -0.15f, 0.26f), Torso = V(20f), Head = V(-14f), L = V(-20f, 0f, -34f), HeldL = V(-30f, 0f, -20f), R = V(14f, 0f, 30f), LegL = -66f, LegR = -58f };
        Key spring = Rest with { R = V(-20f, 0f, 60f), L = V(-20f, 0f, -60f), HeldL = V(-30f, 0f, -50f), Torso = V(8f), LegL = -26f, LegR = 14f };
        Key landed = Rest with { R = V(10f, 0f, 34f), L = V(-10f, 0f, -36f), HeldL = V(-20f, 0f, -26f), Torso = V(18f), Head = V(-8f), Low = 0.1f, LegL = 0f, LegR = 0f };
        _loll = new Move(8f, new[]
        {
            lolling, lolling with { T = 0.7f }, drawn with { T = 1.05f }, point with { T = 1.2f, Snap = true }, drawn with { T = 1.45f }, point with { T = 1.6f, Snap = true },
            point with { T = 2f }, point with { T = 2.5f, L = V(-92f, -20f, 0f), HeldL = V(-116f, -20f, 0f), Head = V(-4f, -30f, 3f) }, point with { T = 3f, L = V(-92f, -20f, 0f), HeldL = V(-116f, -20f, 0f), Head = V(-4f, -30f, 3f) },
            point with { T = 3.6f, L = V(-88f, 24f, 0f), HeldL = V(-112f, 24f, 0f), Head = V(-4f, 22f, 3f) }, point with { T = 4.1f, L = V(-88f, 24f, 0f), HeldL = V(-112f, 24f, 0f), Head = V(-4f, 22f, 3f) },
            lolling with { T = 4.7f }, wagged with { T = 5f }, lolling with { T = 5.3f }, wagged with { T = 5.6f }, lolling with { T = 5.9f }, wagged with { T = 6.2f }, lolling with { T = 6.6f }, lolling with { T = 8f },
        }) { Loops = true };
        _rise = new Move(Lands + 0.4f, new[] { lolling, lolling with { T = 0.4f }, gather with { T = Leaves - 0.12f }, spring with { T = Leaves + 0.12f }, spring with { T = Lands - 0.06f }, landed with { T = Lands + 0.06f }, Rest with { T = Lands + 0.4f } });
        // Beaten he does not lie down: he reels, goes down on his knees with the hook in the ground, and stays there.
        Key reel = Rest with { R = V(-30f, 0f, 60f), L = V(-20f, 0f, -60f), HeldL = V(-30f, 0f, -60f), Torso = V(-16f, 0f, 5f), Head = V(-14f), At = V(0f, 0f, -0.05f), LegL = 16f, LegR = -12f };
        Key down = Rest with { R = V(-18f, 0f, 10f), L = V(-58f, 0f, -16f), HeldL = V(-64f, 0f, -10f), Torso = V(16f, 0f, -4f), Head = V(12f, 0f, 5f), Low = 0.16f, LegL = 0f, LegR = 0f };
        _fall = new Move(float.PositiveInfinity, new[] { Rest, reel with { T = 0.35f }, reel with { T = 0.6f }, down with { T = 1f, Snap = true, Torso = V(24f, 0f, -4f) }, down with { T = 1.3f }, down with { T = 3f } });
        f.Ending = _ => { PlayOut(_fall); return false; };
        f.Remains = true;
    }

    // The wind off the hook: one great upright crescent, aslant as the hook fell, its foot in the ground, that goes its three
    // squares whoever stands in them, smoke parting before it.
    const float From = 0.12f, Round = 0.64f, High = 0.44f;
    static readonly GaleLook Wind = new GaleLook { Starts = From + Round, Flight = 0.45f, Build = Crescent, Draw = Part };

    static void Crescent(Transform gale)
    {
        const int Bits = 17;
        var blade = new GameObject("Blade") { layer = gale.gameObject.layer }.transform;
        blade.SetParent(gale, false);
        blade.localRotation = Quaternion.Euler(0f, 0f, 20f);
        for (int i = 0; i < Bits; i++)
        {
            float u = (i + 0.5f) / Bits, turn = (u * 2f - 1f) * 80f, thick = 0.36f * Mathf.Sin(u * Mathf.PI) + 0.03f, piece = Round * 160f * Mathf.Deg2Rad / Bits * 1.1f;
            var q = Quaternion.Euler(turn, 0f, 0f);
            BlockFigure.Cube(blade, q * V(0f, 0f, Round - thick * 0.35f), V(0.1f, piece, thick * 0.7f), Slash, default, false).transform.localRotation = q;
            BlockFigure.Cube(blade, q * V(0f, 0f, Round - thick * 0.8f), V(0.07f, piece, thick * 0.4f), Trail, default, false).transform.localRotation = q;
        }
    }

    // It keeps its size to the end, and is gone then. Grey smoke parts to either side of its foot all along; none under one thrown at a flyer.
    static bool Part(Gale g)
    {
        var at = g.transform;
        var blade = at.GetChild(0);
        blade.gameObject.SetActive(g.Over < 0f);
        blade.localPosition = V(0f, High, g.Front - Round);
        if (at.position.y > High) return g.Over < 0f;
        for (float ahead = g.Front - Round * 0.32f; 0.3f + g.Drawn * Step < ahead; g.Drawn++)
            foreach (int side in Sides)
            {
                float size = Random.Range(0.08f, 0.15f);
                BossFx.Bit(at.TransformPoint(V(Foot + side * 0.06f, size * 0.5f, 0.3f + g.Drawn * Step)), Vector3.one * size, Smoke * Random.Range(0.85f, 1.1f),
                    at.rotation * V(side * Random.Range(0.55f, 1f), Random.Range(0.15f, 0.45f), 0.3f), Random.Range(0.4f, 0.6f), 0f, side * 90f, 1.6f, at.rotation * Quaternion.Euler(0f, Random.Range(0f, 90f), 0f));
            }
        return g.Over < 0f;
    }

    // The half-moon, a point at either end and broad in the middle: flung off the hook piece by piece as it comes by, out as far as he
    // reaches, and gone at the end of its way. It does not swell or shrink as it goes.
    static readonly LoosePool<HalfMoon> Moons = new LoosePool<HalfMoon>("HalfMoon");
    bool _swept;

    sealed class HalfMoon : MonoBehaviour
    {
        const int Parts = 36;
        const float Broad = 1.5f;  // in the middle
        const float Flies = 0.24f, Life = 0.3f;   // each piece: its way out, and until it is gone: longer than the sweep, so the whole of it is seen
        const float From = 0.6f;                  // of the way out, where it leaves the hook
        readonly Transform[] _parts = new Transform[Parts];
        float _age;

        public static void Show(Vector3 middle, Quaternion facing)
        {
            var moon = Moons.Take(out bool fresh);
            if (fresh) moon.Build();
            moon.transform.SetPositionAndRotation(middle, facing);
            moon._age = 0f;
            moon.Draw();
        }

        void Build()
        {
            for (int i = 0; i < Parts; i++)
            {
                float u = (i + 0.5f) / Parts, turn = (u * 2f - 1f) * Half, wide = Broad * Mathf.Sin(u * Mathf.PI) + 0.03f, piece = Long * Half * 2f * Mathf.Deg2Rad / Parts * 1.12f;
                var t = _parts[i] = new GameObject("Part") { layer = gameObject.layer }.transform;
                t.SetParent(transform, false);
                t.localRotation = Quaternion.Euler(0f, turn, 0f);
                BlockFigure.Cube(t, V(0f, 0f, Long - wide / 2f), V(piece, 0.014f, wide), Trail, default, false);
                BlockFigure.Cube(t, V(0f, 0.012f, Long - wide * 0.3f), V(piece, 0.014f, wide * 0.6f), Slash, default, false);
            }
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age < Cutting + Life) Draw();
            else Moons.Rest(this);
        }

        void Draw()
        {
            for (int i = 0; i < Parts; i++)
            {
                float since = _age - Cutting * i / Parts;
                bool seen = since >= 0f && since < Life;
                _parts[i].gameObject.SetActive(seen);
                if (!seen) continue;
                float left = 1f - Mathf.Clamp01(since / Flies), at = Mathf.Lerp(1f, From, left * left);
                _parts[i].localPosition = _parts[i].localRotation * V(0f, 0f, Long * (at - 1f));
                _parts[i].localScale = V(at, 1f, 1f);   // the nearer in, the shorter its share of the round
            }
        }
    }

    // The plum blossom hall's throne and stairs, as its mockup has them (cat-forts.js). Heights and places in the hall's own
    // measure, z ahead of the middle of the seat.
    const float Cushion = 1.38f, Floor = 0.97f, Ledge = 0.66f, Leaves = 0.95f, Lands = 1.3f;

    public float Pace => 0.85f;
    public void Sit() => Play(_loll);
    public void Rise() => Play(_rise);

    // Off the seat, down onto the ledge before it, and down the stairs: five steps, the first of them level with the ledge.
    public (float high, float ahead) Down(float t, float hall)
    {
        float hop = Mathf.Clamp01((t - Leaves) / (Lands - Leaves)), walked = Mathf.Max(0f, t - Lands - 0.4f) * Pace / hall;
        float ahead = Ledge * hop + walked, high = Mathf.Lerp(Cushion, Floor, hop) + 0.5f * hop * (1f - hop);
        for (int i = 1; i <= 5; i++) high -= Floor / 5f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ahead - (0.72f + 0.29f * i)) / 0.16f));
        return (Mathf.Max(0f, high) * hall, ahead * hall);
    }

    protected override void Also(float lean)
    {
        if (B > 0f)
        {
            float legL = Mathf.DeltaAngle(0f, F.LegL.localEulerAngles.x), legR = Mathf.DeltaAngle(0f, F.LegR.localEulerAngles.x);
            // His legs lie out before him on the cushion, one to either side of his belly; the wooden one beats time.
            F.LegR.localRotation = Quaternion.Euler(legR - 7f * Mathf.Abs(Mathf.Sin(Time.time * 4f)) * B, 15f * B, 0f);
            F.LegR.localPosition = V(0.156f + 0.05f * B, F.LegR.localPosition.y + 0.122f * B, 0.236f * B);
            F.LegL.localPosition = V(-0.156f - 0.05f * B, F.LegL.localPosition.y + 0.122f * B, 0.236f * B);
            _sat = true;
            F.LegL.localRotation = Quaternion.Euler(legL, -15f * B, 0f);
        }
        else if (_sat)
        {
            F.LegR.localPosition = V(0.156f, F.LegR.localPosition.y);
            F.LegL.localPosition = V(-0.156f, F.LegL.localPosition.y);
            _sat = false;
        }
        bool sweeps = SkillAge >= Cuts;
        if (sweeps && !_swept) HalfMoon.Show(F.transform.position + V(0f, 0.3f * Tall), F.transform.rotation);
        _swept = sweeps;
        for (int i = 0; i < _tail.Length; i++)
            _tail[i].localRotation = Quaternion.Euler((i == 0 ? 14f : 24f) + Mathf.Sin(Time.time * 2.4f - i) * 5f, Mathf.Sin(Time.time * 1.7f - i * 0.8f) * 10f - (i == 0 ? 82f : 6f) * B, 0f);   // seated, out to his side
        // The limp: he drops onto the wooden leg and swings himself over it.
        float step = Mathf.DeltaAngle(F.LegR.localEulerAngles.x, F.LegL.localEulerAngles.x) / 80f * Walking;
        F.Body.localRotation *= Quaternion.Euler(0f, 0f, step * 8f - 2.5f * Walking);
        F.Head.localRotation *= Quaternion.Euler(0f, 0f, -step * 6f);
        float shake = step * step * 0.12f + 0.012f * Mathf.Sin(Time.time * 2.1f);
        _belly.localScale = V(1f + shake * 0.5f, 1f - shake, 1f + shake);
        _sash.localRotation = Quaternion.Euler(-Mathf.Abs(step) * 16f - 3f, 0f, step * 10f - 74f * B);   // seated, its ends lie on the cushion beside him
        _sash.localPosition = Vector3.Lerp(V(-0.23f, 0.03f, 0.265f), V(-0.34f, 0.045f, 0.17f), B);
        _knot.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.1f) * 4f + 12f * Walking, 0f, Mathf.Abs(step) * 12f);
    }
}
