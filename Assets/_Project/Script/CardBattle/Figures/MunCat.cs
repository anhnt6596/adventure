using UnityEngine;
using static DogParts;

// Lord Mun, the first chapter's boss: a black cat with one eye, a great hook for a left hand and a wooden right leg, the
// chief of a band of robbers: a violet cloth round his head, a shaggy hide over his shoulders, his chest bare. He walks with a
// limp and his nose in the air, and strikes by bringing the hook down, a blade of wind going out from it three squares ahead, through all it meets; his skill swings it round him, about the wooden leg, in a half-moon that takes all before him.
sealed class MunCat : KeyedMoves, IEnthroned
{
    static readonly Color Fur = new Color(0.03f, 0.025f, 0.045f), Violet = new Color(0.34f, 0.018f, 0.54f), Hide = new Color(0.135f, 0.085f, 0.19f);
    static readonly Color Steel = new Color(0.82f, 0.87f, 0.98f), Iron = new Color(0.12f, 0.13f, 0.16f), Wood = new Color(0.5f, 0.23f, 0.075f);
    static readonly Color Cloth = new Color(0.06f, 0.035f, 0.12f), Muzzle = new Color(0.064f, 0.042f, 0.075f), Pink = new Color(1f, 0.3f, 0.36f);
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
        B(f, _belly, 0f, 0.026f, 0.1f, 0.275f, 0.124f, 0.11f, Muzzle);
        _sash = f.Pivot("Sash", f.Torso, V(-0.23f, 0.03f, 0.265f));   // its ends, hanging
        B(f, _sash, 0f, 0f, 0f, 0.09f, 0.08f, 0.06f, Violet);
        B(f, _sash, -0.03f, -0.1f, 0.002f, 0.06f, 0.17f, 0.03f, Violet);
        B(f, _sash, 0.035f, -0.075f, -0.004f, 0.055f, 0.13f, 0.03f, Violet);

        // The ruff stands out from the shoulder, shorter at the front to leave the chest open.
        B(f, f.Torso, 0f, 0.32f, -0.018f, 0.77f, 0.115f, 0.492f, Hide);
        foreach (int s in Sides)
        {
            B(f, f.Torso, s * 0.35f, 0.313f, 0f, 0.22f, 0.145f, 0.405f, Hide, rz: -s * 19f);
            B(f, f.Torso, s * 0.336f, 0.273f, 0.218f, 0.17f, 0.161f, 0.127f, Hide, rz: s * 32f);
            B(f, f.Torso, s * 0.225f, 0.228f, 0.274f, 0.124f, 0.163f, 0.102f, Hide, rz: -s * 30f);
            B(f, f.Torso, s * 0.31f, 0.248f, -0.215f, 0.183f, 0.167f, 0.14f, Hide, rz: s * 32f);
            B(f, f.Torso, s * 0.145f, 0.213f, -0.239f, 0.182f, 0.222f, 0.118f, Hide, rz: s * 25f);
        }
        B(f, f.Torso, 0f, 0.18f, -0.259f, 0.156f, 0.234f, 0.11f, Hide);

        Transform on = f.Torso;
        for (int i = 0; i < _tail.Length; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.03f, -0.24f) : V(0f, 0f, -0.125f));
            B(f, on, 0f, 0f, -0.065f, 0.106f - i * 0.013f, 0.106f - i * 0.013f, 0.145f, Fur);
        }

        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck + 0.03f));
        f.AtlasBox(head, V(0f, 0.198f, 0.01f), V(0.568f, 0.396f, 0.45f), new BlockFigure.AtlasFaces { px = "munSide", nx = "munFur", pz = "munFace", nz = "munFur", py = "munFur", ny = "munFur" });
        // A heavy jaw tipped up, a single fang on the sighted side.
        B(f, head, 0f, 0.062f, 0.242f, 0.462f, 0.167f, 0.136f, Fur);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.228f, 0.084f, 0.194f, 0.144f, 0.146f, 0.161f, Fur, rz: s * 19f);
            B(f, head, s * 0.073f, 0.119f, 0.292f, 0.154f, 0.078f, s < 0 ? 0.093f : 0.078f, Muzzle, rz: -s * 9f);
        }
        B(f, head, -0.115f, 0.077f, 0.319f, 0.043f, 0.081f, 0.031f, White, rz: -10f);
        B(f, head, 0f, 0.157f, 0.342f, 0.078f, 0.045f, 0.043f, Pink);
        f.AtlasBox(head, V(0f, 0.37f, 0.01f), V(0.608f, 0.119f, 0.492f),
            Around("munSilk", "munSilk", "munSilk", "munSilk", "munSilk"));
        _knot = f.Pivot("Knot", head, V(0.295f, 0.37f, -0.108f));
        B(f, _knot, 0.022f, 0f, 0f, 0.095f, 0.09f, 0.12f, Violet);
        B(f, _knot, 0.113f, -0.012f, -0.025f, 0.2f, 0.065f, 0.059f, Violet, rz: -10f);
        B(f, _knot, 0.086f, -0.078f, 0.031f, 0.17f, 0.058f, 0.046f, Violet, rz: -47f);
        foreach (int s in Sides)
        {
            var ear = f.Pivot("Ear", head, V(s * 0.193f, 0.415f, -0.012f), V(0f, 0f, -s * 12f));
            f.AtlasBox(ear, V(0f, 0.051f), V(0.173f, 0.123f, 0.137f),
                Around("munFur", "munEar", "munFur", "munFur", "munFur"));
            B(f, ear, s * 0.012f, 0.145f, 0f, 0.094f, 0.079f, 0.109f, Fur);
            if (s > 0) B(f, ear, 0.025f, 0.202f, 0f, 0.054f, 0.045f, 0.082f, Fur);
        }

        f.ArmL.GetChild(1).gameObject.SetActive(false);   // no left paw
        LeftGrip();
        // The hook, its point turned down and back at him when the arm is held out: it bites as it comes down.
        f.Octagon(GripL, V(0f, 0.008f), 0.212f, 0.135f, Iron);
        f.Octagon(GripL, V(0f, -0.065f), 0.17f, 0.047f, Steel);
        B(f, GripL, 0f, -0.162f, 0f, 0.081f, 0.175f, 0.077f, Steel);
        B(f, GripL, 0f, -0.268f, -0.043f, 0.093f, 0.082f, 0.141f, Steel, rx: -42f);
        B(f, GripL, 0f, -0.291f, -0.14f, 0.076f, 0.071f, 0.158f, Steel, rx: 13f);
        B(f, GripL, 0f, -0.231f, -0.208f, 0.061f, 0.137f, 0.065f, Steel, rx: 4f);
        B(f, GripL, 0f, -0.157f, -0.183f, 0.039f, 0.081f, 0.04f, Steel, rx: 26f);

        Rest = Rest with { R = V(6f, 0f, 24f), L = V(-69f, 0f, -16f), HeldL = V(-164f, 53f, 4f), Torso = V(-5f), Head = V(-6f) };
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
        Key lolling = Rest with { B = 1f, At = V(0f, -0.235f, -0.02f), Torso = V(-9f, 0f, 4f), Head = V(2f, -8f, -6f), L = V(-150f, 0f, -34f), HeldL = V(-176f, 48f, -24f), R = V(-34f, 0f, 26f), LegL = -86f, LegR = -84f };
        Key point = lolling with { L = V(-88f, -8f, 0f), HeldL = V(-112f, -8f, 0f), Torso = V(4f, 10f, 0f), Head = V(-6f, -8f, 3f) }, drawn = point with { L = V(-112f, -14f, 0f), HeldL = V(-140f, -14f, 0f), Torso = V(-4f, 2f, 2f) };
        Key wagged = lolling with { L = V(-150f, 0f, -14f), HeldL = V(-176f, 46f, 4f), Head = V(0f, 6f, 5f) };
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
    static readonly GaleLook Wind = new GaleLook { Starts = From + Round, Flight = 0.45f, Build = t => Crescent(t, 20f, Trail), Draw = g => Part(g, tears: false) };

    // The same blade stood upright, splitting the ground brown under it as it goes, not parting smoke: an anchor brought down (Lão Chân Gỗ's skill).
    internal static readonly GaleLook Cleave = new GaleLook { Starts = From + Round, Flight = 0.45f, Build = t => Crescent(t, 0f, Stone), Draw = g => Part(g, tears: true) };

    static readonly Color Stone = new Color(0.45f, 0.45f, 0.47f);   // its inner edge, grey: the violet is Mun's own

    static void Crescent(Transform gale, float aslant, Color inner)
    {
        const int Bits = 17;
        var blade = new GameObject("Blade") { layer = gale.gameObject.layer }.transform;
        blade.SetParent(gale, false);
        blade.localRotation = Quaternion.Euler(0f, 0f, aslant);
        for (int i = 0; i < Bits; i++)
        {
            float u = (i + 0.5f) / Bits, turn = (u * 2f - 1f) * 80f, thick = 0.36f * Mathf.Sin(u * Mathf.PI) + 0.03f, piece = Round * 160f * Mathf.Deg2Rad / Bits * 1.1f;
            var q = Quaternion.Euler(turn, 0f, 0f);
            BlockFigure.Cube(blade, q * V(0f, 0f, Round - thick * 0.35f), V(0.1f, piece, thick * 0.7f), Slash, default, false).transform.localRotation = q;
            BlockFigure.Cube(blade, q * V(0f, 0f, Round - thick * 0.8f), V(0.07f, piece, thick * 0.4f), inner, default, false).transform.localRotation = q;
        }
    }

    // It keeps its size to the end, and is gone then. Grey smoke parts to either side of its foot all along; none under one thrown at a flyer.
    static bool Part(Gale g, bool tears)
    {
        var at = g.transform;
        var blade = at.GetChild(0);
        blade.gameObject.SetActive(g.Over < 0f);
        blade.localPosition = V(0f, High, g.Front - Round);
        if (at.position.y > High) return g.Over < 0f;
        if (tears)
        {
            for (float ahead = g.Front - Round * 0.32f; 0.3f + g.Drawn * Step < ahead; g.Drawn++)
                BossFx.Tear(at, 0f, 0.3f + g.Drawn * Step, Step, g.Drawn);
            return g.Over < 0f;
        }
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
