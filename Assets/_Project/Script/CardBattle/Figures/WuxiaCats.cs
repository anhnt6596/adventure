using UnityEngine;

// The beggar-clan chief (imagery: the heroic beggar chief of the wuxia novels): a big brown tabby in a patched coat,
// a thick black beard over cheeks and chin, a cloth band round his head with its tails flying, a wine gourd at his
// hip. Dragon Palm pushes a dragon out along the ground; Dragon Grab reaches out, pulls and crushes; Dragon Rain
// roars a flight of dragons up into the sky to dive on the ground; Drink swigs from the gourd and leaves him swaying.
public sealed class BeggarChiefCat : BossMoves
{
    static readonly Color Tabby = new Color(0.62f, 0.42f, 0.24f);
    static readonly Color TabbyDark = new Color(0.36f, 0.22f, 0.12f);
    static readonly Color TabbyLight = new Color(0.93f, 0.82f, 0.64f);
    static readonly Color Coat = new Color(0.52f, 0.38f, 0.24f);
    static readonly Color PatchA = new Color(0.4f, 0.5f, 0.34f);
    static readonly Color PatchB = new Color(0.66f, 0.5f, 0.3f);
    static readonly Color Trousers = new Color(0.32f, 0.24f, 0.18f);
    static readonly Color Straw = new Color(0.78f, 0.66f, 0.38f);
    static readonly Color Rope = new Color(0.72f, 0.6f, 0.36f);
    static readonly Color Band = new Color(0.3f, 0.36f, 0.3f);
    static readonly Color Beard = new Color(0.08f, 0.07f, 0.07f);
    static readonly Color Amber = new Color(1f, 0.75f, 0.2f);
    static readonly Color GourdColor = new Color(0.9f, 0.68f, 0.25f);
    static readonly Color Cord = new Color(0.8f, 0.15f, 0.12f);
    static readonly Color Dragon = new Color(1f, 0.82f, 0.25f);
    static readonly Color DragonHead = new Color(0.95f, 0.35f, 0.15f);
    const float Girth = 1.3f;

    Transform _hipGourd, _handGourd;
    readonly Transform[] _tails = new Transform[2];
    bool _drunk;

    public override string Title => "Mèo Bang Chủ";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<BeggarChiefCat>();
        f.Frame(legs: Trousers, feet: Straw, torso: Coat, sleeves: Coat, paws: TabbyLight, girth: Girth, stature: 1.15f);
        f.Holding = BlockFigure.Hold.Slap;
        float front = 0.13f * Girth + 0.006f;
        f.Box(f.Torso, new Vector3(0.1f, f.Neck * 0.62f, front), new Vector3(0.11f, 0.1f, 0.012f), PatchA, shadow: false);
        f.Box(f.Torso, new Vector3(-0.12f, f.Neck * 0.3f, front), new Vector3(0.09f, 0.08f, 0.012f), PatchB, shadow: false);
        f.Box(f.Torso, new Vector3(0.05f, f.Neck * 0.5f, -front), new Vector3(0.14f, 0.12f, 0.012f), PatchB, shadow: false);
        f.Box(f.ArmL, new Vector3(0f, -0.1f, 0.075f), new Vector3(0.08f, 0.07f, 0.012f), PatchA, shadow: false);
        f.Box(f.Torso, new Vector3(0f, 0.04f, 0f), new Vector3(0.36f * Girth + 0.03f, 0.05f, 0.26f * Girth + 0.03f), Rope);

        boss._hipGourd = f.Pivot("Gourd", f.Torso, new Vector3(0.25f, 0.0f, 0.06f), new Vector3(0f, 0f, 10f));
        Gourd(f, boss._hipGourd);
        boss._handGourd = f.Pivot("Swig", f.Grip, new Vector3(0f, -0.06f, 0.03f), new Vector3(180f, 0f, 0f));
        Gourd(f, boss._handGourd);
        boss._handGourd.gameObject.SetActive(false);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * Girth), new Vector3(-15f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.07f, 0.07f, 0.2f), Tabby);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.06f), new Vector3(0.075f, 0.075f, 0.03f), TabbyDark);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.16f), new Vector3(0.075f, 0.075f, 0.03f), TabbyDark);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.19f, 0.01f), new Vector3(0.5f, 0.38f, 0.42f), Tabby);
        for (int i = -1; i <= 1; i++)
            f.Box(head, new Vector3(i * 0.07f, 0.33f, 0.221f), new Vector3(0.035f, 0.07f, 0.01f), TabbyDark, shadow: false);
        Cat.Face(f, head, Amber, TabbyLight, apart: 0.12f, face: 0.22f);
        Cat.Ear(f, head, -1f, Tabby, 0.16f);
        Cat.Ear(f, head, 1f, Tabby, 0.16f);
        // The beard, thick and black, over the cheeks, the chin and up to the ears; a moustache across the muzzle.
        f.Box(head, new Vector3(0f, -0.01f, 0.16f), new Vector3(0.36f, 0.16f, 0.16f), Beard);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.24f, 0.07f, 0.1f), new Vector3(0.09f, 0.2f, 0.22f), Beard);
            f.Box(head, new Vector3(side * 0.262f, 0.19f, 0.02f), new Vector3(0.05f, 0.14f, 0.14f), Beard);
        }
        f.Box(head, new Vector3(0f, 0.072f, 0.255f), new Vector3(0.24f, 0.035f, 0.03f), Beard);
        // The band round the head, knotted at the back, two tails flying.
        f.Box(head, new Vector3(0f, 0.3f, 0.01f), new Vector3(0.53f, 0.06f, 0.45f), Band);
        f.Box(head, new Vector3(0f, 0.3f, -0.23f), new Vector3(0.08f, 0.08f, 0.06f), Band);
        for (int i = 0; i < 2; i++)
        {
            boss._tails[i] = f.Pivot("BandTail", head, new Vector3((i == 0 ? -1f : 1f) * 0.03f, 0.3f, -0.25f));
            f.Box(boss._tails[i], new Vector3(0f, 0f, -0.12f), new Vector3(0.045f, 0.02f, 0.24f), Band);
        }
        boss.Bind(f);
    }

    static void Gourd(BlockFigure f, Transform at)
    {
        f.Box(at, new Vector3(0f, -0.07f, 0f), new Vector3(0.12f, 0.12f, 0.12f), GourdColor);
        f.Box(at, new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.03f, 0.05f), Cord);
        f.Box(at, new Vector3(0f, 0.045f, 0f), new Vector3(0.085f, 0.08f, 0.085f), GourdColor);
        f.Box(at, new Vector3(0f, 0.1f, 0f), new Vector3(0.03f, 0.035f, 0.03f), TabbyDark);
    }

    protected override void Rest()
    {
        float t = Time.time;
        for (int i = 0; i < _tails.Length; i++)
            _tails[i].localRotation = Quaternion.Euler(-12f + Mathf.Sin(t * 9f + i) * 8f, (i == 0 ? -12f : 12f) + Mathf.Sin(t * 6f + i * 2f) * 18f, 0f);
        if (!_drunk) return;
        float sway = Mathf.Sin(t * 1.6f);
        F.Torso.localRotation *= Quaternion.Euler(0f, 0f, sway * 9f);
        F.Head.localRotation *= Quaternion.Euler(4f, 0f, -sway * 7f);
        Shift(new Vector3(sway * 0.03f, 0f, 0f));
    }

    protected override void Define()
    {
        Skill("Chưởng Rồng", 2.4f, k =>
        {
            float w = Hold(k, 0f, 0.15f, 0.8f, 1f);
            float push = Smooth(Span(k, 0.33f, 0.45f));
            Shift(Vector3.down * 0.06f * w);
            float pitch = Mathf.Lerp(35f, -90f, push), spread = Mathf.Lerp(25f, -8f, push);
            Arms(w, pitch, pitch, spread, spread);
            Turn(F.Torso, w, Mathf.Lerp(-12f, 18f, push));
            if (At(0.42f))
            {
                Vector3 from = Foot + Ahead * 0.4f * H + Vector3.up * 0.25f * H, ahead = Ahead;
                float h = H;
                BossFx.Trail(u => from + ahead * u * 7f * h, 1.1f, 14, 0.18f * h, Dragon, DragonHead, 0.25f * h,
                    end => BossFx.Ring(end - Vector3.up * 0.25f * h, 0.8f * h, Dragon));
            }
        });
        Skill("Thu Long Thủ", 2f, k =>
        {
            float w = Hold(k, 0f, 0.15f, 0.85f, 1f);
            float pull = Smooth(Span(k, 0.3f, 0.55f));
            float squeeze = Span(k, 0.6f, 0.8f);
            Turn(F.ArmR, w, Mathf.Lerp(-95f, -50f, pull), 5f, squeeze > 0f && squeeze < 1f ? Mathf.Sin(Time.time * 60f) * 8f : 0f);
            Turn(F.ArmL, w, -20f, -15f);
            Turn(F.Torso, w, Mathf.Lerp(10f, -10f, pull));
            if (At(0.3f))
            {
                Vector3 far = Foot + Ahead * 4f * H + Vector3.up * 0.4f * H, hand = PawR + Ahead * 0.1f * H;
                BossFx.Trail(u => Vector3.Lerp(far, hand, u), 0.45f, 8, 0.1f * H, Dragon, Color.white, 0.08f * H);
            }
            if (At(0.68f)) BossFx.Burst(PawR + Ahead * 0.1f * H, 14, 0.06f * H, Dragon, 1.5f * H, 0.4f);
        });
        Skill("Mưa Rồng", 3.2f, k =>
        {
            float w = Hold(k, 0f, 0.15f, 0.85f, 1f);
            float rise = Smooth(Span(k, 0f, 0.2f));
            Shift(Vector3.up * 0.04f * w);
            Turn(F.Torso, w, -15f);
            float roar = k > 0.2f && k < 0.45f ? Mathf.Sin(Time.time * 45f) * 5f : 0f;
            Turn(F.Head, w, -30f * rise, 0f, roar);
            Arms(w, -165f, -165f, 25f, 25f);
            if (!At(0.28f)) return;
            Vector3 start = Foot + Vector3.up * 1.1f * H;
            float h = H;
            for (int i = 0; i < 6; i++)
            {
                Vector3 target = Foot + Ahead * (2f + Random.value * 3f) * h + Right * Random.Range(-2f, 2f) * h;
                Vector3 apex = start + Vector3.up * 6f * h + (target - start) * 0.3f + Random.insideUnitSphere * h;
                BossFx.Trail(u => Bezier(start, apex, target, u), 1.4f + i * 0.15f, 10, 0.14f * h, Dragon, DragonHead,
                    0.2f * h, end => BossFx.Ring(end, 0.6f * h, Dragon));
            }
        });
        Skill("Uống Rượu", 2.6f, k =>
        {
            if (At(0.05f)) Swap(true);
            float raise = Smooth(Span(k, 0.1f, 0.35f)) * (1f - Smooth(Span(k, 0.75f, 0.95f)));
            Turn(F.ArmR, raise, -150f, -35f);
            Turn(F.Head, raise, -25f);
            Turn(F.Torso, raise, -8f);
        }, () =>
        {
            Swap(false);
            _drunk = true;
        });
    }

    void Swap(bool drinking)
    {
        _hipGourd.gameObject.SetActive(!drinking);
        _handGourd.gameObject.SetActive(drinking);
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float u) =>
        Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u);
}

// The old master (imagery: the monk who was once a king): a grey old cat in a saffron robe with a red sash across it,
// prayer beads on his chest, eyes closed, long white brows hanging past them and a long white beard. Golden Finger
// points one finger and a thin golden beam goes out: at a troop, at a cat to heal it, or far off at the player's base.
public sealed class MonkCat : BossMoves
{
    static readonly Color Fur = new Color(0.78f, 0.78f, 0.8f);
    static readonly Color Robe = new Color(0.92f, 0.66f, 0.25f);
    static readonly Color RobeDark = new Color(0.8f, 0.54f, 0.18f);
    static readonly Color Sash = new Color(0.68f, 0.2f, 0.15f);
    static readonly Color Sandal = new Color(0.5f, 0.35f, 0.2f);
    static readonly Color Bead = new Color(0.35f, 0.2f, 0.12f);
    static readonly Color White = new Color(0.97f, 0.97f, 0.95f);
    static readonly Color Lid = new Color(0.25f, 0.24f, 0.26f);
    static readonly Color Nose = new Color(1f, 0.6f, 0.65f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    static readonly Color Heal = new Color(0.55f, 1f, 0.5f);
    const float Girth = 1.1f;

    public override string Title => "Mèo Đại Sư";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<MonkCat>();
        f.Frame(legs: Robe, feet: Sandal, torso: Robe, sleeves: Robe, paws: Fur, girth: Girth, stature: 1.05f);
        f.Holding = BlockFigure.Hold.Slap;
        f.Box(f.Torso, new Vector3(0f, -0.1f, 0f), new Vector3(0.42f, 0.22f, 0.32f), Robe);
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.55f, 0f), new Vector3(0.5f, 0.08f, 0.31f), Sash, new Vector3(0f, 0f, 35f));
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            f.Box(arm, new Vector3(0f, -0.15f, 0f), new Vector3(0.16f, 0.08f, 0.18f), RobeDark);
        // One finger out from the right paw, for pointing.
        f.Box(f.ArmR, new Vector3(0f, -0.3f, 0.02f), new Vector3(0.03f, 0.08f, 0.03f), Fur);

        // Prayer beads hanging in a loop on the chest, a big bead and a tassel at the bottom.
        float front = 0.13f * Girth + 0.02f;
        for (int i = 0; i <= 10; i++)
        {
            float a = i / 10f * Mathf.PI;
            f.Box(f.Torso, new Vector3(Mathf.Cos(a) * 0.14f, f.Neck - 0.02f - Mathf.Sin(a) * 0.16f, front),
                new Vector3(0.035f, 0.035f, 0.035f), Bead);
        }
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.2f, front + 0.005f), new Vector3(0.05f, 0.05f, 0.05f), Bead);
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.26f, front + 0.005f), new Vector3(0.03f, 0.06f, 0.02f), Sash);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * Girth), new Vector3(-30f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.09f), new Vector3(0.06f, 0.06f, 0.18f), Fur);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Fur);
        Cat.Ear(f, head, -1f, Fur);
        Cat.Ear(f, head, 1f, Fur);
        for (int side = -1; side <= 1; side += 2)
        {
            // Eyes closed in calm, brows hanging long past them.
            f.Box(head, new Vector3(side * 0.11f, 0.2f, 0.205f), new Vector3(0.08f, 0.015f, 0.01f), Lid,
                new Vector3(0f, 0f, -side * 10f), shadow: false);
            f.Box(head, new Vector3(side * 0.16f, 0.245f, 0.205f), new Vector3(0.14f, 0.03f, 0.02f), White,
                new Vector3(0f, 0f, -side * 30f), shadow: false);
            f.Box(head, new Vector3(side * 0.2f, 0.21f, 0.2f), new Vector3(0.1f, 0.025f, 0.02f), White,
                new Vector3(0f, 0f, -side * 50f), shadow: false);
            f.Box(head, new Vector3(side * 0.08f, 0.07f, 0.24f), new Vector3(0.12f, 0.025f, 0.02f), White,
                new Vector3(0f, 0f, -side * 25f), shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.09f, 0.21f), new Vector3(0.18f, 0.09f, 0.03f), White, shadow: false);
        f.Box(head, new Vector3(0f, 0.13f, 0.23f), new Vector3(0.05f, 0.03f, 0.015f), Nose, shadow: false);
        f.Box(head, new Vector3(0f, 0.27f, 0.205f), new Vector3(0.03f, 0.03f, 0.01f), Gold, shadow: false);
        // The beard, long and white, down onto the chest.
        f.Box(head, new Vector3(0f, -0.04f, 0.2f), new Vector3(0.14f, 0.24f, 0.06f), White);
        f.Box(head, new Vector3(0f, -0.18f, 0.205f), new Vector3(0.08f, 0.08f, 0.05f), White);
        boss.Bind(f);
    }

    protected override void Define()
    {
        Point("Kim Chỉ: Điểm", () => Foot + Ahead * 3f * H + Vector3.up * 0.4f * H, Gold, 0.04f, 0.35f, at =>
            BossFx.Burst(at, 10, 0.06f * H, Gold, 1.2f * H, 0.35f));
        Point("Kim Chỉ: Hồi Máu", () => Foot - Right * 2f * H + Vector3.up * 0.4f * H, Heal, 0.04f, 0.45f, at =>
        {
            for (int i = 0; i < 8; i++)
                BossFx.Shape(at + Random.insideUnitSphere * 0.3f * H, t =>
                {
                    BlockFigure.Cube(t, Vector3.zero, new Vector3(0.12f, 0.04f, 0.04f) * H, Heal, default, false);
                    BlockFigure.Cube(t, Vector3.zero, new Vector3(0.04f, 0.12f, 0.04f) * H, Heal, default, false);
                }, Vector3.up * 0.8f * H, 0.9f);
            BossFx.Ring(new Vector3(at.x, Foot.y, at.z), 0.5f * H, Heal);
        });
        Point("Kim Chỉ: Phá Thành", () => Foot + Ahead * 9f * H + Vector3.up * 0.6f * H, Gold, 0.08f, 0.6f, at =>
        {
            BossFx.Burst(at, 18, 0.1f * H, Gold, 2f * H, 0.5f);
            BossFx.Ring(new Vector3(at.x, Foot.y, at.z), 1.2f * H, Gold);
        });
    }

    // The one pose all three share: the left palm at the chest, the right arm thrust out, one finger leading.
    void Point(string name, System.Func<Vector3> target, Color color, float width, float life, System.Action<Vector3> hit) =>
        Skill(name, 1.8f, k =>
        {
            float w = Hold(k, 0f, 0.15f, 0.8f, 1f);
            float jab = Smooth(Span(k, 0.3f, 0.42f));
            Turn(F.ArmL, w, -70f, 45f);
            Turn(F.ArmR, w, Mathf.Lerp(-20f, -95f, jab), Mathf.Lerp(20f, 0f, jab));
            Turn(F.Torso, w, 8f * jab);
            if (!At(0.4f)) return;
            Vector3 to = target();
            BossFx.Beam(F.ArmR.TransformPoint(new Vector3(0f, -0.34f, 0f)), to, width * H, color, life);
            hit(to);
        });
}

// The zither demon: sits cross-legged with a long zither across its knees, long black hair down its back, eyes shut.
// Pluck flicks blades of sound off the strings; Pulse sends a ring of sound out over the ground; Charm Tune sways as
// it plays, notes drifting off it.
public sealed class ZitherCat : BossMoves
{
    static readonly Color Fur = new Color(0.82f, 0.8f, 0.88f);
    static readonly Color Robe = new Color(0.22f, 0.18f, 0.38f);
    static readonly Color RobeTrim = new Color(0.6f, 0.5f, 0.8f);
    static readonly Color Hair = new Color(0.1f, 0.08f, 0.12f);
    static readonly Color Wood = new Color(0.35f, 0.18f, 0.1f);
    static readonly Color WoodDark = new Color(0.22f, 0.11f, 0.06f);
    static readonly Color String = new Color(0.95f, 0.9f, 0.7f);
    static readonly Color Jade = new Color(0.4f, 0.8f, 0.65f);
    static readonly Color Lid = new Color(0.2f, 0.18f, 0.24f);
    static readonly Color Mark = new Color(0.85f, 0.15f, 0.3f);
    static readonly Color Nose = new Color(1f, 0.6f, 0.68f);
    static readonly Color Sound = new Color(0.7f, 0.95f, 1f);
    static readonly Color Pulse = new Color(0.75f, 0.6f, 1f);
    static readonly Color Note = new Color(1f, 0.45f, 0.8f);
    const float Hip = 0.26f;

    readonly Transform[] _hair = new Transform[3];

    public override string Title => "Mèo Cầm Ma";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<ZitherCat>();
        f.Frame(legs: Robe, feet: Robe, torso: Robe, sleeves: Robe, paws: Fur);
        f.Holding = BlockFigure.Hold.Slap;
        f.Box(f.Torso, new Vector3(0f, 0.0f, 0.06f), new Vector3(0.5f, 0.08f, 0.42f), Robe);
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.03f, 0.135f), new Vector3(0.1f, 0.06f, 0.01f), RobeTrim, shadow: false);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            f.Box(arm, new Vector3(0f, -0.15f, 0f), new Vector3(0.16f, 0.08f, 0.18f), RobeTrim);

        // The zither across its knees, on the body so it sinks with the body as it sits.
        var qin = f.Pivot("Zither", f.Body, new Vector3(0f, Hip + 0.07f, 0.24f), new Vector3(0f, 8f, 0f));
        f.Box(qin, Vector3.zero, new Vector3(0.8f, 0.04f, 0.2f), Wood);
        f.Box(qin, new Vector3(0f, -0.03f, 0f), new Vector3(0.78f, 0.03f, 0.18f), WoodDark);
        for (int i = -2; i <= 2; i++)
            f.Box(qin, new Vector3(0f, 0.025f, i * 0.03f), new Vector3(0.76f, 0.008f, 0.008f), String, shadow: false);
        for (int side = -1; side <= 1; side += 2)
            f.Box(qin, new Vector3(side * 0.34f, 0.03f, 0f), new Vector3(0.02f, 0.03f, 0.18f), WoodDark);
        for (int i = 0; i < 7; i++)
            f.Box(qin, new Vector3(-0.3f + i * 0.1f, 0.022f, 0.085f), new Vector3(0.015f, 0.006f, 0.015f), Jade, shadow: false);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Fur);
        Cat.Ear(f, head, -1f, Fur);
        Cat.Ear(f, head, 1f, Fur);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.11f, 0.2f, 0.205f), new Vector3(0.08f, 0.015f, 0.01f), Lid,
                new Vector3(0f, 0f, -side * 12f), shadow: false);
            f.Box(head, new Vector3(side * 0.24f, 0.12f, 0.12f), new Vector3(0.05f, 0.3f, 0.06f), Hair);
        }
        f.Box(head, new Vector3(0f, 0.27f, 0.205f), new Vector3(0.025f, 0.045f, 0.01f), Mark, shadow: false);
        f.Box(head, new Vector3(0f, 0.09f, 0.21f), new Vector3(0.16f, 0.08f, 0.03f), Color.white, shadow: false);
        f.Box(head, new Vector3(0f, 0.125f, 0.23f), new Vector3(0.045f, 0.03f, 0.015f), Nose, shadow: false);
        // Hair: a cap over the top, a jade pin through it, and a long fall down the back in three swaying lengths.
        f.Box(head, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.5f, 0.08f, 0.42f), Hair);
        f.Box(head, new Vector3(0.12f, 0.38f, -0.05f), new Vector3(0.22f, 0.02f, 0.02f), Jade, new Vector3(0f, 30f, 20f));
        Transform parent = head;
        Vector3 at = new Vector3(0f, 0.3f, -0.2f);
        for (int i = 0; i < boss._hair.Length; i++)
        {
            boss._hair[i] = f.Pivot("Hair", parent, at);
            float len = 0.24f - i * 0.02f;
            f.Box(boss._hair[i], new Vector3(0f, -len * 0.5f, 0f), new Vector3(0.44f - i * 0.05f, len, 0.05f), Hair);
            parent = boss._hair[i];
            at = new Vector3(0f, -len, 0f);
        }
        boss.Bind(f);
    }

    // Cross-legged every frame, the hair swaying.
    protected override void Rest()
    {
        F.Body.localPosition += Vector3.down * (Hip - 0.065f);
        F.LegL.localRotation = Quaternion.Euler(-85f, 35f, 0f);
        F.LegR.localRotation = Quaternion.Euler(-85f, -35f, 0f);
        Arms(1f, -55f, -55f, -10f, -10f);
        float t = Time.time;
        for (int i = 0; i < _hair.Length; i++)
            _hair[i].localRotation = Quaternion.Euler(8f + Mathf.Sin(t * 1.5f + i) * 6f, 0f, Mathf.Sin(t * 1.1f + i) * 4f);
    }

    protected override void Define()
    {
        Skill("Gảy Đàn", 1.2f, k =>
        {
            float flick = Smooth(Span(k, 0.15f, 0.3f)) * (1f - Smooth(Span(k, 0.3f, 0.5f)));
            Turn(F.ArmR, 1f, -55f - 35f * flick, 10f);
            Turn(_hair[0], flick, 30f);
            if (!At(0.3f)) return;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(i * 20f, Vector3.up) * Ahead;
                BossFx.Bit(Foot + Vector3.up * 0.35f * H + dir * 0.4f * H, new Vector3(0.35f, 0.03f, 0.08f) * H, Sound,
                    dir * 6f * H, 0.7f, facing: Quaternion.LookRotation(dir));
            }
        });
        Skill("Sóng Âm", 1.5f, k =>
        {
            float w = Hold(k, 0f, 0.15f, 0.8f, 1f);
            float open = Smooth(Span(k, 0.3f, 0.4f));
            Arms(w, Mathf.Lerp(-40f, -70f, open), Mathf.Lerp(-40f, -70f, open), 50f * open, 50f * open);
            Turn(F.Head, w, -15f * open);
            if (At(0.38f))
            {
                BossFx.Ring(Foot, 3f * H, Pulse);
                BossFx.Burst(Foot + Vector3.up * 0.5f * H, 8, 0.05f * H, Pulse, 1f * H, 0.8f);
            }
            if (At(0.5f)) BossFx.Ring(Foot, 2f * H, Pulse);
        });
        Skill("Khúc Mê Hồn", 3.2f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.85f, 1f);
            float sway = Mathf.Sin(k * Mathf.PI * 6f);
            F.Torso.localRotation *= Quaternion.Euler(0f, 0f, 12f * sway * w);
            F.Head.localRotation *= Quaternion.Euler(0f, 0f, -10f * sway * w);
            float play = Mathf.Sin(k * Mathf.PI * 12f) * 15f * w;
            Arms(1f, -55f + play, -55f - play, -10f, -10f);
            for (int i = 1; i <= 8; i++)
                if (At(i * 0.1f))
                {
                    Vector3 dir = Quaternion.AngleAxis(i * 50f, Vector3.up) * Ahead;
                    BossFx.Shape(Foot + Vector3.up * 0.5f * H, t =>
                    {
                        BlockFigure.Cube(t, Vector3.zero, new Vector3(0.07f, 0.06f, 0.03f) * H, Note, default, false);
                        BlockFigure.Cube(t, new Vector3(0.03f, 0.08f, 0f) * H, new Vector3(0.015f, 0.14f, 0.015f) * H, Note, default, false);
                    }, dir * 1f * H + Vector3.up * 0.8f * H, 1.4f, facing: Quaternion.LookRotation(-dir));
                }
            if (At(0.9f)) BossFx.Ring(Foot, 2.5f * H, Note);
        });
    }
}

// The lion king (imagery: the golden-maned lion king of the wuxia novels, before his blinding): a giant tawny cat
// with a great golden mane, fierce open eyes and fangs, a huge saber in his right paw. Overlord Blade raises it
// slowly and cleaves wide; Seven Hurts throws a run of heavy punches that hurt him too; Lion Roar sends a shockwave.
public sealed class LionKingCat : BossMoves
{
    static readonly Color Fur = new Color(0.85f, 0.65f, 0.35f);
    static readonly Color Mane = new Color(0.95f, 0.72f, 0.2f);
    static readonly Color ManeDark = new Color(0.75f, 0.45f, 0.12f);
    static readonly Color Belly = new Color(0.97f, 0.88f, 0.7f);
    static readonly Color Pants = new Color(0.25f, 0.2f, 0.18f);
    static readonly Color Belt = new Color(0.7f, 0.15f, 0.12f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.25f);
    static readonly Color Steel = new Color(0.78f, 0.8f, 0.86f);
    static readonly Color Edge = new Color(0.97f, 0.98f, 1f);
    static readonly Color Hilt = new Color(0.12f, 0.1f, 0.1f);
    static readonly Color Eye = new Color(1f, 0.85f, 0.15f);
    static readonly Color Black = new Color(0.06f, 0.05f, 0.05f);
    static readonly Color NoseBrown = new Color(0.35f, 0.2f, 0.15f);
    static readonly Color Hurt = new Color(0.9f, 0.15f, 0.15f);
    static readonly Color Roar = new Color(1f, 0.95f, 0.65f);
    const float Girth = 1.45f;

    Transform _mane;
    float _hurt;

    public override string Title => "Mèo Sư Vương";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<LionKingCat>();
        f.Frame(legs: Pants, feet: Fur, torso: Fur, sleeves: Fur, paws: Belly, girth: Girth, stature: 1.25f);
        f.Holding = BlockFigure.Hold.Club;
        Dog.Belly(f, Girth, Belly);
        f.Box(f.Torso, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f * Girth + 0.03f, 0.07f, 0.26f * Girth + 0.03f), Belt);
        f.Box(f.Torso, new Vector3(0f, 0.03f, 0.13f * Girth + 0.02f), new Vector3(0.08f, 0.08f, 0.02f), Gold);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            f.Box(arm, new Vector3(0f, -0.2f, 0f), new Vector3(0.17f, 0.04f, 0.2f), Gold);

        // The saber: a black grip, a gold guard, and a broad blade widening to its tip, a gold line down its back.
        var g = f.Grip;
        f.Box(g, new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.18f, 0.05f), Hilt);
        f.Box(g, new Vector3(0f, 0.12f, 0f), new Vector3(0.07f, 0.04f, 0.07f), Gold);
        f.Box(g, new Vector3(0f, -0.08f, 0f), new Vector3(0.16f, 0.03f, 0.1f), Gold);
        f.Box(g, new Vector3(0f, -0.51f, 0.03f), new Vector3(0.03f, 0.85f, 0.14f), Steel);
        f.Box(g, new Vector3(0f, -0.51f, 0.1f), new Vector3(0.031f, 0.85f, 0.02f), Edge);
        f.Box(g, new Vector3(0f, -0.51f, -0.04f), new Vector3(0.032f, 0.85f, 0.015f), Gold);
        f.Box(g, new Vector3(0f, -0.9f, 0.05f), new Vector3(0.03f, 0.14f, 0.2f), Steel);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * Girth), new Vector3(-20f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.14f), new Vector3(0.07f, 0.07f, 0.28f), Fur);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.3f), new Vector3(0.12f, 0.12f, 0.1f), ManeDark);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.19f, 0.01f), new Vector3(0.5f, 0.38f, 0.42f), Fur);
        // The mane on its own pivot so a roar can puff it out.
        var mane = boss._mane = f.Pivot("Mane", head, new Vector3(0f, 0.19f, 0f));
        f.Box(mane, new Vector3(0f, 0.01f, -0.14f), new Vector3(0.82f, 0.78f, 0.2f), Mane);
        for (int side = -1; side <= 1; side += 2)
            f.Box(mane, new Vector3(side * 0.35f, -0.02f, -0.02f), new Vector3(0.16f, 0.62f, 0.34f), Mane);
        f.Box(mane, new Vector3(0f, 0.24f, -0.04f), new Vector3(0.6f, 0.16f, 0.36f), Mane);
        f.Box(mane, new Vector3(0f, -0.23f, 0.04f), new Vector3(0.56f, 0.16f, 0.3f), ManeDark);
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            f.Box(mane, new Vector3(Mathf.Cos(a) * 0.44f, Mathf.Sin(a) * 0.42f, -0.16f), Vector3.one * 0.12f, ManeDark,
                new Vector3(0f, 0f, a * Mathf.Rad2Deg + 45f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.18f, 0.42f, 0.08f), new Vector3(0.1f, 0.08f, 0.06f), Fur);
            // Eyes wide open and fierce, small pupils, brows driven down toward the nose.
            f.Box(head, new Vector3(side * 0.12f, 0.21f, 0.225f), new Vector3(0.1f, 0.08f, 0.02f), Eye, shadow: false);
            f.Box(head, new Vector3(side * 0.12f, 0.21f, 0.236f), new Vector3(0.035f, 0.035f, 0.01f), Black, shadow: false);
            f.Box(head, new Vector3(side * 0.12f, 0.265f, 0.232f), new Vector3(0.13f, 0.03f, 0.015f), ManeDark,
                new Vector3(0f, 0f, side * 20f), shadow: false);
            f.Box(head, new Vector3(side * 0.04f, 0.03f, 0.27f), new Vector3(0.025f, 0.05f, 0.02f), Color.white, shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.09f, 0.25f), new Vector3(0.22f, 0.12f, 0.06f), Belly);
        f.Box(head, new Vector3(0f, 0.14f, 0.28f), new Vector3(0.08f, 0.05f, 0.03f), NoseBrown, shadow: false);
        f.Box(head, new Vector3(0f, 0.055f, 0.282f), new Vector3(0.12f, 0.015f, 0.01f), Black, shadow: false);
        boss.Bind(f);
    }

    protected override void Rest()
    {
        if (_hurt <= 0f) return;
        _hurt = Mathf.Max(0f, _hurt - Time.deltaTime * 4f);
        F.Torso.localRotation *= Quaternion.Euler(-20f * _hurt, 0f, 0f);
    }

    protected override void Define()
    {
        Skill("Bá Đao", 2.6f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.82f, 1f);
            float raise = Smooth(Span(k, 0f, 0.45f));
            float cut = Smooth(Span(k, 0.47f, 0.58f));
            float pitch = Mathf.Lerp(Mathf.Lerp(-20f, -150f, raise), -85f, cut);
            float yaw = Mathf.Lerp(60f * raise, -80f, cut);
            Turn(F.ArmR, w, pitch, yaw);
            Turn(F.ArmL, w, -30f, -20f);
            Turn(F.Torso, w, Mathf.Lerp(-8f * raise, 12f, cut), Mathf.Lerp(-30f * raise, 35f, cut));
            Shift(Vector3.down * 0.05f * cut * w);
            if (!At(0.52f)) return;
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.Lerp(70f, -80f, i / 13f);
                Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * Ahead;
                Vector3 tangent = Quaternion.AngleAxis(-90f, Vector3.up) * dir;
                BossFx.Bit(Foot + Vector3.up * 0.55f * H + dir * 1.6f * H, new Vector3(0.08f, 0.05f, 0.3f) * H, Edge,
                    dir * 1.5f * H, 0.35f + i * 0.02f, facing: Quaternion.LookRotation(tangent));
            }
            BossFx.Ring(Foot + Ahead * 1.2f * H, 1.5f * H, Steel);
        });
        Skill("Quyền Thất Thương", 3f, k =>
        {
            float w = Hold(k, 0f, 0.08f, 0.85f, 1f);
            int punch = Mathf.Clamp(Mathf.FloorToInt((k - 0.1f) / 0.1f), 0, 6);
            float p = k < 0.1f || k > 0.8f ? 0f : Mathf.Sin(Mathf.Repeat((k - 0.1f) / 0.1f, 1f) * Mathf.PI);
            bool right = punch % 2 == 0;
            float thrust = Mathf.Lerp(-40f, -95f, p), guard = -60f;
            Arms(w, right ? guard : thrust, right ? thrust : guard, 10f, 10f);
            Turn(F.Torso, w, 8f, (right ? 15f : -15f) * p);
            for (int i = 0; i < 7; i++)
            {
                if (!At(0.15f + i * 0.1f)) continue;
                Vector3 fist = (i % 2 == 0 ? PawR : PawL) + Ahead * 0.15f * H;
                BossFx.Burst(fist, 6, 0.05f * H, Roar, 1.2f * H, 0.3f);
                if (i % 2 == 0 && i > 0)
                {
                    _hurt = 1f;
                    F.Flash();
                    BossFx.Burst(F.Torso.position + Vector3.up * 0.2f * H, 8, 0.04f * H, Hurt, 0.8f * H, 0.5f, 3f * H);
                }
            }
        });
        Skill("Sư Hống", 2.2f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.85f, 1f);
            float inhale = Smooth(Span(k, 0f, 0.3f));
            float roar = Smooth(Span(k, 0.3f, 0.4f));
            Turn(F.Torso, w, Mathf.Lerp(-18f * inhale, 15f, roar));
            float shake = k > 0.35f && k < 0.75f ? Mathf.Sin(Time.time * 50f) * 4f : 0f;
            Turn(F.Head, w, Mathf.Lerp(-20f * inhale, 10f, roar), 0f, shake);
            Arms(w, Mathf.Lerp(-30f * inhale, 30f, roar), Mathf.Lerp(-30f * inhale, 30f, roar), 55f * roar, 55f * roar);
            _mane.localScale = Vector3.one * (1f + 0.12f * roar * w);
            if (At(0.36f))
            {
                BossFx.Ring(Foot, 4f * H, Roar);
                for (int i = 0; i < 18; i++)
                {
                    Vector3 dir = Quaternion.AngleAxis(Random.Range(-35f, 35f), Vector3.up) * Ahead;
                    BossFx.Bit(F.Head.position + dir * 0.3f * H, Vector3.one * 0.08f * H, Roar,
                        (dir + Vector3.up * Random.Range(-0.1f, 0.3f)) * 7f * H, 0.5f);
                }
            }
            if (At(0.5f)) BossFx.Ring(Foot, 2.5f * H, Color.white);
        });
    }
}
