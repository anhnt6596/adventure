using UnityEngine;

// The ninja cat: a dark grey cat in black, hooded, masked to the eyes, a katana slung across its back. Shuriken Fan
// throws a spread of stars; Smoke Vanish is gone in a puff; Shadow Strike vanishes, comes out ahead and slashes;
// Shadow Clone splits into copies; Leap jumps high, tucked.
public sealed class NinjaCat : BossMoves
{
    static readonly Color Garb = new Color(0.024f, 0.031f, 0.08f);
    static readonly Color Wrap = new Color(0.091f, 0.13f, 0.35f);
    static readonly Color Fur = new Color(0.21f, 0.26f, 0.48f);
    static readonly Color Glow = new Color(0.58f, 1f, 0.068f);
    static readonly Color Cord = new Color(0.69f, 0.022f, 0.025f);   // round the sword's grip
    static readonly Color Pupil = new Color(0.04f, 0.04f, 0.04f);
    static readonly Color Star = new Color(0.62f, 0.65f, 0.7f);
    static readonly Color Slash = new Color(0.95f, 0.97f, 1f);
    const float Leap = 2.2f;           // how high it jumps, in its own heights

    Transform _backHilt, _blade;
    BlockFigure[] _clones;
    float _away;                       // how far ahead it has stepped out of sight, in its own heights

    public override string Title => "Mèo Ninja";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<NinjaCat>();
        f.Frame(legs: Garb, feet: Wrap, torso: Garb, sleeves: Garb, paws: Wrap, girth: 0.95f, stature: 1.05f);
        f.Holding = BlockFigure.Hold.Slap;
        f.Box(f.Torso, new Vector3(0f, 0.05f, 0f), new Vector3(0.38f, 0.05f, 0.27f), Wrap);
        foreach (var leg in new[] { f.LegL, f.LegR })
            f.Box(leg, new Vector3(0f, -0.14f, 0f), new Vector3(0.135f, 0.04f, 0.155f), Wrap);

        // The katana across the back, hilt over the right shoulder; a drawn blade in the paw, hidden until it slashes.
        var back = f.Pivot("Katana", f.Torso, new Vector3(0f, f.Neck * 0.5f, -0.15f), new Vector3(0f, 0f, 40f));
        f.Box(back, Vector3.zero, new Vector3(0.05f, 0.7f, 0.06f), Garb);
        boss._backHilt = f.Pivot("Hilt", back, new Vector3(0f, 0.35f, 0f));
        Katana.Hilt(f, boss._backHilt, Cord);
        boss._blade = f.Pivot("Blade", f.Grip, Vector3.zero);
        Katana.Drawn(f, boss._blade, Cord);
        boss._blade.gameObject.SetActive(false);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f), new Vector3(-25f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.05f, 0.05f, 0.2f), Garb);

        // The hood over all the head but a band across the eyes.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.19f, 0.01f), new Vector3(0.48f, 0.38f, 0.4f), Garb);
        Cat.Ear(f, head, -1f, Garb, 0.15f);
        Cat.Ear(f, head, 1f, Garb, 0.15f);
        f.Box(head, new Vector3(0f, 0.2f, 0.211f), new Vector3(0.36f, 0.09f, 0.01f), Fur, shadow: false);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.09f, 0.2f, 0.218f), new Vector3(0.08f, 0.05f, 0.01f), Glow, shadow: false);
            f.Box(head, new Vector3(side * 0.09f, 0.2f, 0.224f), new Vector3(0.015f, 0.045f, 0.008f), Pupil, shadow: false);
            var knot = f.Pivot("HoodTail", head, new Vector3(side * 0.04f, 0.24f, -0.2f), new Vector3(-20f, side * 15f, 0f));
            f.Box(knot, new Vector3(0f, 0f, -0.1f), new Vector3(0.04f, 0.02f, 0.2f), Garb);
        }
        boss.Bind(f);
    }

    protected override void Rest()
    {
        if (_away != 0f) Shift(Vector3.forward * _away);
    }

    protected override void Define()
    {
        Skill("Phi Tiêu", 1.2f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.75f, 1f);
            float throwing = Smooth(Span(k, 0.3f, 0.42f));
            Turn(F.ArmR, w, Mathf.Lerp(-60f, -90f, throwing), Mathf.Lerp(-60f, 30f, throwing));
            Turn(F.Torso, w, 5f, Mathf.Lerp(-20f, 20f, throwing));
            if (!At(0.4f)) return;
            for (int i = -2; i <= 2; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(i * 15f, Vector3.up) * Ahead;
                float s = 0.14f * H;
                BossFx.Shape(PawR, t =>
                {
                    BlockFigure.Cube(t, Vector3.zero, new Vector3(s, 0.02f * H, s * 0.3f), Star, new Vector3(0f, 45f, 0f), false);
                    BlockFigure.Cube(t, Vector3.zero, new Vector3(s, 0.02f * H, s * 0.3f), Star, new Vector3(0f, -45f, 0f), false);
                    BlockFigure.Cube(t, Vector3.zero, new Vector3(s * 0.3f, 0.025f * H, s * 0.3f), Pupil, default, false);
                }, dir * 8f * H, 0.6f, 1440f);
            }
        });
        Skill("Khói Biến", 1.8f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.9f, 1f);
            Arms(w, -80f, -80f, -40f, -40f);
            Shift(Vector3.down * 0.04f * w);
            if (At(0.15f)) Vanish(true);
            if (At(0.85f)) Vanish(false);
        }, () => Show(true));
        Skill("Thuấn Sát", 1.6f, k =>
        {
            if (At(0.05f)) Vanish(true);
            if (At(0.3f)) { _away = 2.5f; Vanish(false); Draw(true); }
            float cut = Smooth(Span(k, 0.35f, 0.47f));
            float w = Hold(k, 0.28f, 0.32f, 0.8f, 0.85f);
            Turn(F.ArmR, w, Mathf.Lerp(-160f, -40f, cut), Mathf.Lerp(30f, -40f, cut));
            Turn(F.Torso, w, 15f * cut, -20f * cut);
            if (At(0.42f))
                for (int i = 0; i < 10; i++)
                {
                    Vector3 at = F.transform.position + Vector3.up * Mathf.Lerp(1.1f, 0.2f, i / 9f) * H +
                                 Ahead * 0.6f * H + Right * Mathf.Lerp(0.5f, -0.5f, i / 9f) * H;
                    BossFx.Bit(at, new Vector3(0.06f, 0.06f, 0.25f) * H, Slash, Ahead * 0.5f * H, 0.3f + i * 0.02f,
                        facing: Quaternion.LookRotation(Right - Vector3.up));
                }
            if (At(0.85f)) { Vanish(true); }
            if (At(0.92f)) { _away = 0f; Vanish(false); Draw(false); }
        }, () => { _away = 0f; Show(true); Draw(false); });
        Skill("Phân Thân", 2.2f, k =>
        {
            float w = Hold(k, 0f, 0.1f, 0.3f, 0.4f);
            Arms(w, -80f, -80f, -40f, -40f);
            if (At(0.15f)) Clones(true);
            if (At(0.9f)) Clones(false);
        }, () => Clones(false));
        Skill("Nhảy Cao", 1.4f, k =>
        {
            float crouch = Hold(k, 0f, 0.15f, 0.2f, 0.25f) + Hold(k, 0.78f, 0.82f, 0.9f, 1f);
            float u = Span(k, 0.2f, 0.8f);
            float air = u > 0f && u < 1f ? 1f : 0f;
            Shift(Vector3.down * 0.08f * crouch + Vector3.up * 4f * u * (1f - u) * Leap);
            F.LegL.localRotation = Quaternion.Slerp(F.LegL.localRotation, Quaternion.Euler(-70f, 0f, 0f), air);
            F.LegR.localRotation = Quaternion.Slerp(F.LegR.localRotation, Quaternion.Euler(-60f, 0f, 0f), air);
            Arms(air, -170f, -170f, 20f, 20f);
            if (At(0.8f)) BossFx.Puff(Foot, 0.15f * H, 10);
        });
    }

    void Vanish(bool gone)
    {
        BossFx.Puff(F.transform.position + Ahead * _away * H + Vector3.up * 0.4f * H, 0.25f * H);
        Show(!gone);
        if (!gone) Draw(_blade.gameObject.activeSelf);
    }

    void Draw(bool drawn)
    {
        _blade.gameObject.SetActive(drawn);
        _backHilt.gameObject.SetActive(!drawn);
    }

    // Two copies of itself either side, gone again in a puff.
    void Clones(bool split)
    {
        if (split && _clones == null)
        {
            _clones = new BlockFigure[2];
            for (int i = 0; i < 2; i++)
            {
                var spot = new GameObject("Clone") { layer = BattleVisual.Layer }.transform;
                spot.SetParent(F.transform.parent, false);
                spot.position = F.transform.position + Right * (i == 0 ? -1.2f : 1.2f) * H;
                spot.rotation = F.transform.rotation;
                _clones[i] = BlockFigure.Create(TroopFigure.NinjaCat, spot, H / Mathf.Max(1e-4f, spot.lossyScale.y));
                BossFx.Puff(spot.position + Vector3.up * 0.4f * H, 0.2f * H);
            }
        }
        else if (!split && _clones != null)
        {
            foreach (var clone in _clones)
                if (clone != null)
                {
                    BossFx.Puff(clone.transform.position + Vector3.up * 0.4f * H, 0.2f * H);
                    Destroy(clone.transform.parent.gameObject);
                }
            _clones = null;
        }
    }

    void OnDestroy() => Clones(false);
}

// The samurai cat: a cream cat in red lacquered armour laced in gold, a horned helmet, a katana sheathed at its left
// hip. Stance guards with a paw on the hilt; Iai Draw cuts one fast line across; Counter catches a blow on the blade
// and cuts back; Charge runs forward, blade levelled.
public sealed class SamuraiCat : BossMoves
{
    static readonly Color Fur = new Color(1f, 0.81f, 0.54f);
    static readonly Color Armour = new Color(0.67f, 0.026f, 0.016f);
    static readonly Color ArmourDark = new Color(0.27f, 0.007f, 0.01f);
    static readonly Color Lacing = new Color(1f, 0.53f, 0.027f);
    static readonly Color Cloth = new Color(0.016f, 0.033f, 0.16f);
    static readonly Color Black = new Color(0.025f, 0.018f, 0.019f);
    static readonly Color Amber = new Color(1f, 0.7f, 0.2f);
    static readonly Color Slash = new Color(0.95f, 0.97f, 1f);
    static readonly Color Spark = new Color(1f, 0.85f, 0.3f);
    const float Girth = 1.2f;

    Transform _sheathHilt, _blade;
    float _ahead;

    public override string Title => "Mèo Samurai";

    internal static void Build(BlockFigure f)
    {
        var boss = f.gameObject.AddComponent<SamuraiCat>();
        f.Frame(legs: Cloth, feet: Black, torso: Armour, sleeves: Cloth, paws: Fur, girth: Girth, stature: 1.1f);
        f.Holding = BlockFigure.Hold.Club;
        foreach (var leg in new[] { f.LegL, f.LegR })
            f.Box(leg, new Vector3(0f, -0.07f, 0f), new Vector3(0.17f, 0.16f, 0.2f), Cloth);
        // Lames across the chest, gold lacing, the skirt of plates round the waist.
        float front = 0.13f * Girth + 0.006f;
        for (int i = 0; i < 3; i++)
        {
            f.Box(f.Torso, new Vector3(0f, f.Neck * (0.3f + i * 0.22f), front), new Vector3(0.36f * Girth, 0.02f, 0.012f), ArmourDark, shadow: false);
            for (int j = -1; j <= 1; j++)
                f.Box(f.Torso, new Vector3(j * 0.1f, f.Neck * (0.3f + i * 0.22f) + 0.03f, front + 0.002f), new Vector3(0.02f, 0.02f, 0.01f),
                    Lacing, shadow: false);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(f.Torso, new Vector3(side * 0.12f, -0.07f, 0.15f), new Vector3(0.17f, 0.14f, 0.03f), Armour);
            f.Box(f.Torso, new Vector3(side * 0.12f, -0.07f, -0.15f), new Vector3(0.17f, 0.14f, 0.03f), Armour);
            f.Box(f.Torso, new Vector3(side * 0.23f, -0.07f, 0f), new Vector3(0.03f, 0.14f, 0.24f), Armour);
        }
        // Square shoulder plates hanging outside the arms.
        foreach (var (arm, side) in new[] { (f.ArmL, -1f), (f.ArmR, 1f) })
        {
            f.Box(arm, new Vector3(side * 0.085f, -0.08f, 0f), new Vector3(0.04f, 0.2f, 0.22f), Armour);
            f.Box(arm, new Vector3(side * 0.106f, -0.05f, 0f), new Vector3(0.005f, 0.02f, 0.2f), Lacing, shadow: false);
            f.Box(arm, new Vector3(side * 0.106f, -0.12f, 0f), new Vector3(0.005f, 0.02f, 0.2f), Lacing, shadow: false);
        }

        // The sheathed katana at the left hip, hilt forward and up; the drawn blade in the paw, hidden until drawn.
        var sheath = f.Pivot("Sheath", f.Torso, new Vector3(-0.22f, 0.04f, 0.06f), new Vector3(-65f, 0f, 8f));
        f.Box(sheath, new Vector3(0f, -0.27f, 0f), new Vector3(0.05f, 0.56f, 0.06f), Black);
        boss._sheathHilt = f.Pivot("Hilt", sheath, Vector3.zero);
        Katana.Hilt(f, boss._sheathHilt, Cloth);
        boss._blade = f.Pivot("Blade", f.Grip, Vector3.zero);
        Katana.Drawn(f, boss._blade, Cloth);
        boss._blade.gameObject.SetActive(false);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * Girth), new Vector3(-20f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.06f, 0.06f, 0.2f), Fur);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Fur);
        Cat.Face(f, head, Amber, Color.white);
        for (int side = -1; side <= 1; side += 2)
            f.Box(head, new Vector3(side * 0.11f, 0.245f, 0.215f), new Vector3(0.1f, 0.022f, 0.012f), Black,
                new Vector3(0f, 0f, side * 18f), shadow: false);
        // The helmet: a bowl, a neck guard flaring back, turned-back flaps, gold horns in a V and a crest between.
        f.Box(head, new Vector3(0f, 0.36f, 0f), new Vector3(0.54f, 0.16f, 0.46f), ArmourDark);
        f.Box(head, new Vector3(0f, 0.27f, -0.14f), new Vector3(0.6f, 0.12f, 0.34f), Armour, new Vector3(20f, 0f, 0f));
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.3f, 0.3f, 0.15f), new Vector3(0.06f, 0.1f, 0.1f), Lacing);
            var horn = f.Pivot("Horn", head, new Vector3(side * 0.06f, 0.42f, 0.22f), new Vector3(0f, 0f, -side * 25f));
            f.Box(horn, new Vector3(0f, 0.13f, 0f), new Vector3(0.04f, 0.26f, 0.02f), Lacing);
        }
        f.Box(head, new Vector3(0f, 0.4f, 0.235f), new Vector3(0.08f, 0.08f, 0.02f), Lacing);
        boss.Bind(f);
    }

    protected override void Rest()
    {
        if (_ahead != 0f) Shift(Vector3.forward * _ahead);
    }

    protected override void Define()
    {
        Skill("Thủ Thế", 2f, k =>
        {
            float w = Hold(k, 0f, 0.2f, 0.85f, 1f);
            Guard(w);
            if (At(0.4f)) BossFx.Burst(_sheathHilt.position, 5, 0.03f * H, Slash, 0.4f * H, 0.4f);
        });
        Skill("Rút Kiếm Chém", 1.3f, k =>
        {
            Guard(Hold(k, 0f, 0.1f, 0.3f, 0.33f));
            if (At(0.31f)) Draw(true);
            float cut = Smooth(Span(k, 0.31f, 0.4f));
            float w = Hold(k, 0.3f, 0.31f, 0.75f, 0.9f);
            Turn(F.ArmR, w, -90f, Mathf.Lerp(-60f, 80f, cut));
            Turn(F.Torso, w, 10f, Mathf.Lerp(-20f, 30f, cut));
            _ahead = 0.3f * cut * w;
            if (At(0.36f))
            {
                Vector3 mid = Foot + Vector3.up * 0.5f * H + Ahead * 1.2f * H;
                BossFx.Beam(mid - Right * 2.5f * H, mid + Right * 2.5f * H, 0.03f * H, Slash, 0.4f);
            }
            if (At(0.9f)) Draw(false);
        }, () => { Draw(false); _ahead = 0f; });
        Skill("Phản Đòn", 1.6f, k =>
        {
            if (At(0.05f)) Draw(true);
            float block = Hold(k, 0f, 0.15f, 0.4f, 0.45f);
            float cut = Smooth(Span(k, 0.45f, 0.55f));
            float w = Hold(k, 0.4f, 0.45f, 0.85f, 0.95f);
            Turn(F.ArmR, block, -120f, -20f, 70f);
            Turn(F.ArmR, w, Mathf.Lerp(-150f, -40f, cut), Mathf.Lerp(30f, -30f, cut));
            Turn(F.Torso, Mathf.Max(block, w), Mathf.Lerp(-8f, 14f, cut));
            if (At(0.3f)) BossFx.Burst(PawR + Vector3.up * 0.2f * H, 12, 0.04f * H, Spark, 1.5f * H, 0.35f, 4f * H);
            if (At(0.5f))
                for (int i = 0; i < 9; i++)
                {
                    Vector3 at = Foot + Ahead * 0.7f * H + Vector3.up * Mathf.Lerp(1.2f, 0.2f, i / 8f) * H +
                                 Right * Mathf.Lerp(-0.5f, 0.5f, i / 8f) * H;
                    BossFx.Bit(at, new Vector3(0.06f, 0.06f, 0.25f) * H, Slash, Ahead * 0.5f * H, 0.3f + i * 0.02f,
                        facing: Quaternion.LookRotation(Right + Vector3.up));
                }
            if (At(0.95f)) Draw(false);
        }, () => Draw(false));
        Skill("Xung Phong", 1.6f, k =>
        {
            if (At(0.05f)) Draw(true);
            float run = Span(k, 0.15f, 0.7f);
            float w = Hold(k, 0f, 0.15f, 0.8f, 1f);
            _ahead = Mathf.Lerp(0f, 3f, Smooth(run)) * (1f - Smooth(Span(k, 0.8f, 1f)));
            float stride = run > 0f && run < 1f ? Mathf.Sin(Time.time * 22f) * 35f : 0f;
            F.LegL.localRotation = Quaternion.Euler(stride, 0f, 0f);
            F.LegR.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            Turn(F.Torso, w, 25f);
            Turn(F.ArmR, w, -90f, -10f);
            Turn(F.ArmL, w, -70f, 20f);
            if (run > 0f && run < 1f && Random.value < 0.3f)
                BossFx.Bit(F.transform.TransformPoint(F.Body.localPosition), Vector3.one * 0.06f * H, new Color(0.7f, 0.6f, 0.45f),
                    Vector3.up * 0.5f * H - Ahead * 0.5f * H, 0.4f, 0f, 0f, 1f);
            if (At(0.7f)) BossFx.Burst(PawR + Ahead * 0.4f * H, 12, 0.05f * H, Slash, 1.6f * H, 0.35f);
            if (At(0.95f)) Draw(false);
        }, () => { Draw(false); _ahead = 0f; });
    }

    // Crouched, the left paw on the sheath, the right on the hilt.
    void Guard(float w)
    {
        Turn(F.ArmR, w, -50f, -45f);
        Turn(F.ArmL, w, -30f, -20f);
        Turn(F.Torso, w, 10f);
        Shift(Vector3.down * 0.06f * w);
    }

    void Draw(bool drawn)
    {
        _blade.gameObject.SetActive(drawn);
        _sheathHilt.gameObject.SetActive(!drawn);
    }
}

// A katana in boxes: the grip wrapped in its owner's colour with its guard, and the drawn blade below it in a paw.
static class Katana
{
    static readonly Color Guard = new Color(1f, 0.53f, 0.027f);
    static readonly Color Steel = new Color(0.82f, 0.85f, 0.9f);
    static readonly Color Edge = new Color(0.97f, 0.98f, 1f);

    internal static void Hilt(BlockFigure f, Transform at, Color wrap)
    {
        f.Box(at, new Vector3(0f, 0.1f, 0f), new Vector3(0.045f, 0.2f, 0.05f), wrap);
        f.Box(at, Vector3.zero, new Vector3(0.1f, 0.02f, 0.1f), Guard);
    }

    // Held in the grip, the blade running down the grip's -y.
    internal static void Drawn(BlockFigure f, Transform at, Color wrap)
    {
        f.Box(at, new Vector3(0f, 0.04f, 0f), new Vector3(0.045f, 0.2f, 0.05f), wrap);
        f.Box(at, new Vector3(0f, -0.07f, 0f), new Vector3(0.1f, 0.02f, 0.1f), Guard);
        f.Box(at, new Vector3(0f, -0.45f, 0f), new Vector3(0.025f, 0.75f, 0.05f), Steel);
        f.Box(at, new Vector3(0f, -0.45f, 0.026f), new Vector3(0.026f, 0.75f, 0.01f), Edge);
    }
}
