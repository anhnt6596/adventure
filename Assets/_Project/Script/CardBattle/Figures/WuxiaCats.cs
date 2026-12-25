using UnityEngine;

// The old master (imagery: the monk who was once a king): a grey old cat in a saffron robe with a red sash across it,
// prayer beads on his chest, eyes closed, long white brows hanging past them and a long white beard. Golden Finger
// points one finger and a thin golden beam goes out: at a troop, at a cat to heal it, or far off at the player's base.
public sealed class MonkCat : BossMoves
{
    static readonly Color Fur = new Color(0.84f, 0.78f, 0.7f);
    static readonly Color Robe = new Color(0.91f, 0.32f, 0.014f);
    static readonly Color RobeDark = new Color(0.63f, 0.14f, 0.009f);
    static readonly Color Sash = new Color(0.49f, 0.024f, 0.014f);
    static readonly Color Sandal = new Color(0.25f, 0.084f, 0.021f);
    static readonly Color Bead = new Color(0.15f, 0.036f, 0.009f);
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
    static readonly Color Fur = new Color(0.87f, 0.8f, 0.96f);
    static readonly Color Robe = new Color(0.07f, 0.045f, 0.42f);
    static readonly Color RobeTrim = new Color(0.46f, 0.26f, 0.89f);
    static readonly Color Hair = new Color(0.03f, 0.017f, 0.068f);
    static readonly Color Wood = new Color(0.39f, 0.093f, 0.025f);
    static readonly Color WoodDark = new Color(0.17f, 0.036f, 0.01f);
    static readonly Color String = new Color(0.95f, 0.9f, 0.7f);
    static readonly Color Jade = new Color(0.05f, 0.69f, 0.36f);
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
