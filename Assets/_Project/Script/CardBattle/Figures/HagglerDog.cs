using UnityEngine;
using static DogParts;

// The auntie from the market: a conical hat, a flowered suit and the shopping on her arm, both paws on her hips. She never
// fights. Touched, she points at the goods, waves the price away, turns to leave, and looks back to see whether it has come down.
sealed class HagglerDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.78f, 0.47f, 0.2f), Pale = new Color(0.95f, 0.84f, 0.66f), Hair = new Color(0.5f, 0.49f, 0.5f);
    static readonly Color Leaf = new Color(0.95f, 0.8f, 0.48f), LeafDark = new Color(0.82f, 0.63f, 0.32f);
    static readonly Color Handle = new Color(1f, 0.72f, 0.15f), Green = new Color(0.16f, 0.52f, 0.1f);
    const float Hip = 0.2f, Upper = 0.15f, Fore = 0.16f;           // of her body, in body heights: the hip's height, and an arm's two parts
    const float Talks = 0.3f, Silent = 1.95f, SkillEnds = 3.6f;    // of the haggling: her mouth going, shut, over
    const float LookEvery = 6f, LookTime = 2f;                     // standing about, a look at the goods and a shake of the head
    static readonly Vector3 OnHip = V(0.288f, 0.1f, 0.05f);

    Transform _foreL, _foreR, _finger, _basket, _jaw, _brow;
    Vector3 _shoulderL, _shoulderR;
    float _idle, _sway, _swing, _was;

    public static void Build(BlockFigure f) => new HagglerDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, V(-0.12f, Hip)); f.LegR = f.Pivot("LegR", f.Body, V(0.12f, Hip));
        foreach (var leg in new[] { f.LegL, f.LegR })
        {
            f.AtlasBox(leg, V(0f, -0.06f), V(0.19f, 0.16f, 0.22f), Cloth);
            B(f, leg, 0f, 0.035f - Hip, 0.025f, 0.15f, 0.07f, 0.22f, Fur);
        }

        f.Torso = f.Pivot("Torso", f.Body, V(0f, Hip));
        f.AtlasBox(f.Torso, V(0f, 0.24f), V(0.43f, 0.22f, 0.3f), Around("suitSide", "suitChest", "suitChest", "suitChest"));
        f.AtlasBox(f.Torso, V(0f, 0.065f), V(0.486f, 0.18f, 0.36f), Around("suitSide", "suitHips", "suitHips", "suitHips", "suitPatch"));
        f.Tail = f.Pivot("Tail", f.Torso, V(0f, 0.1f, -0.18f), V(50f));
        B(f, f.Tail, 0f, 0f, -0.07f, 0.075f, 0.075f, 0.16f, Fur);

        f.ArmL = f.Pivot("ArmL", f.Torso, V(-0.25f, 0.29f)); f.ArmR = f.Pivot("ArmR", f.Torso, V(0.25f, 0.29f));
        (_shoulderL, _shoulderR) = (f.ArmL.localPosition, f.ArmR.localPosition);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            f.AtlasBox(arm, V(0f, -0.06f), V(0.14f, 0.18f, 0.16f), Cloth);
            var fore = f.Pivot("Fore", arm, V(0f, -Upper));
            B(f, fore, 0f, -0.05f, 0f, 0.1f, 0.15f, 0.115f, Fur);
            B(f, fore, 0f, -Fore + 0.005f, 0f, 0.125f, 0.1f, 0.135f, Pale);
            if (arm == f.ArmL) _foreL = fore; else _foreR = fore;
        }
        f.Grip = f.Pivot("Grip", f.ArmR, V(0f, -Upper - Fore));
        _finger = f.Pivot("Finger", _foreR, V(0f, -Fore - 0.04f));
        B(f, _finger, 0f, -0.035f, 0f, 0.05f, 0.09f, 0.05f, Pale);

        Face(f);
        Shopping(f);

        // A: her right paw off her hip; B: that arm drawn in; C: its finger out.
        Rest = new Key();
        Stride = Rest;
        var cocked = Rest with { A = 1f, B = 0.7f, C = 1f, R = V(-128f, 6f), Torso = V(-5f, 8f), Head = V(0f, -6f) };
        var points = Rest with { A = 1f, C = 1f, R = V(-70f, -8f), Torso = V(15f, -10f), Head = V(-8f, 8f), At = V(0f, 0f, 0.04f), Snap = true };
        Key Waves(float t, float side) => Rest with
            { T = t, A = 1f, B = 0.45f, R = V(-112f, side * 38f), Torso = V(-7f, side * 5f), Head = V(4f, side * -20f) };
        var leaves = Rest with { Yaw = 68f, Head = V(-17f, 10f), Torso = V(-5f) };
        var glances = leaves with { Head = V(2f, -66f), Torso = V(0f, -8f) };
        Skill = new Move(SkillEnds, new[]
        {
            cocked with { T = 0.24f }, points with { T = 0.36f }, cocked with { T = 0.54f, R = V(-100f) }, points with { T = 0.66f }, points with { T = 0.92f },
            Waves(1.12f, 1f), Waves(1.3f, -1f), Waves(1.48f, 1f), Waves(1.66f, -1f), Waves(1.84f, 1f),
            leaves with { T = 2.15f }, leaves with { T = 2.55f }, glances with { T = 2.72f }, glances with { T = 3.2f },
        }, (0.36f, null));
    }

    // A painted box: its sides, front and back, top, and its bottom if that is ever seen.
    static BlockFigure.AtlasFaces Around(string sides, string front, string back, string top, string bottom = null) =>
        new BlockFigure.AtlasFaces { px = sides, nx = sides, pz = front, nz = back, py = top, ny = bottom };

    static readonly BlockFigure.AtlasFaces Cloth = Around("suitPatch", "suitPatch", "suitPatch", "suitPatch", "suitPatch");

    void Face(BlockFigure f)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, 0.35f, 0.02f));
        f.AtlasBox(head, V(0f, 0.17f), V(0.44f, 0.34f, 0.36f), Around("auntFace", "auntFace", "auntFace", "auntHair", "auntFur"));
        B(f, head, 0f, 0.13f, -0.215f, 0.17f, 0.15f, 0.12f, Hair);   // the bun
        foreach (int s in Sides)
        {
            Eye(f, head, s, 0.195f, 0.08f, 0.075f);
            B(f, head, s * 0.115f, 0.228f, 0.2f, 0.1f, 0.034f, 0.07f, Fur, rz: s * -4f);   // the lids, half down
            B(f, head, s * 0.105f, 0.075f, 0.2f, 0.15f, 0.12f, 0.1f, Pale);
            Floppy(f, head, s, Hair * 0.8f, 0.2f);
        }
        B(f, head, 0f, 0.115f, 0.235f, 0.17f, 0.09f, 0.11f, Pale);
        B(f, head, 0f, 0.15f, 0.29f, 0.09f, 0.05f, 0.04f, Black);
        B(f, head, 0f, 0.049f, 0.18f, 0.13f, 0.048f, 0.11f, Mouth);
        _jaw = f.Pivot("Jaw", head, V(0f, 0.025f, 0.2f));
        f.AtlasBox(_jaw, V(0f, 0.003f), V(0.15f, 0.045f, 0.13f), Around("auntPale", "auntLips", null, "auntPale", "auntPale"));
        B(f, head, -0.115f, 0.256f, 0.2f, 0.12f, 0.026f, 0.05f, Hair * 0.45f, rz: 6f);
        _brow = f.Pivot("Brow", head, V(0.115f, 0.272f, 0.2f), V(0f, 0f, -10f));
        B(f, _brow, 0f, 0f, 0f, 0.12f, 0.026f, 0.05f, Hair * 0.45f);

        // Ring upon ring of leaf, eight-sided, tipped back off her face.
        var hat = f.Pivot("Hat", head, V(0f, 0.325f, -0.03f), V(-15f));
        const int rings = 5;
        for (int i = 0; i < rings; i++)
        {
            float across = 2f * Mathf.Lerp(0.38f, 0.045f, i / (rings - 1f));
            f.Octagon(hat, V(0f, 0.03f + i * 0.066f), across, 0.072f, i % 2 == 0 ? Leaf : LeafDark);
        }
    }

    // On her left elbow: a red plastic basket with leeks and a bone in it.
    void Shopping(BlockFigure f)
    {
        _basket = f.Pivot("Basket", f.Torso, Vector3.zero);
        f.AtlasBox(_basket, V(0f, -0.23f), V(0.18f, 0.16f, 0.32f), Around("basketSide", "basketSide", "basketSide", "basketTop", "basketSide"));
        foreach (int s in Sides) B(f, _basket, 0f, -0.075f, s * 0.08f, 0.035f, 0.19f, 0.03f, Handle, rx: s * -14f);
        B(f, _basket, 0f, 0.022f, 0f, 0.049f, 0.03f, 0.13f, Handle);
        var leeks = f.Pivot("Leeks", _basket, V(0f, -0.15f, 0.12f), V(34f));
        B(f, leeks, 0f, 0.05f, 0f, 0.09f, 0.14f, 0.044f, White);
        foreach (int s in Sides) B(f, leeks, s * 0.04f, 0.18f, s * 0.004f, 0.075f, 0.17f, 0.065f, Green, rz: s * -12f);
        var bone = f.Pivot("Bone", _basket, V(0f, -0.13f, -0.125f), V(-24f));
        B(f, bone, 0f, 0.05f, 0f, 0.055f, 0.17f, 0.055f, White);
        foreach (int s in Sides) B(f, bone, s * 0.035f, 0.14f, 0f, 0.065f, 0.065f, 0.066f, White);
    }

    protected override void Also(float lean)
    {
        float dt = Time.deltaTime, t = Time.time;
        bool haggling = Playing(Skill);

        // Waiting: her weight from one side to the other, a foot tapping, and now and then the goods will not do.
        _idle = haggling ? 0f : _idle + dt;
        float calm = Mathf.Clamp01(_idle * 3f);
        float look = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((_idle % LookEvery - LookEvery + LookTime) / LookTime) * Mathf.PI) * 2f);
        F.Torso.localRotation *= Quaternion.Euler(6f * look, 0f, Mathf.Sin(t * Mathf.PI / 2f) * 2.5f * calm);
        F.Head.localRotation *= Quaternion.Euler(12f * look, Mathf.Sin(_idle * 13f) * 13f * look, 5f * calm * (1f - look));
        float tap = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 4f)) * calm * (1f - look) * (Mathf.Repeat(t, 4f) < 2f ? 1f : 0f);
        F.LegR.localPosition += V(0f, 0.022f * tap);
        F.LegR.localRotation *= Quaternion.Euler(-9f * tap, 0f, 0f);

        Bend(F.ArmL, _foreL, _shoulderL, V(-OnHip.x, OnHip.y, OnHip.z), V(-1f, 0.1f, -0.25f), Upper, Fore);
        Vector3 free = _shoulderR + F.ArmR.localRotation * Vector3.down * Mathf.Lerp(Upper + Fore - 0.01f, 0.2f, B);
        Vector3 round = V(0.1f, 0f, 0.1f) * Mathf.Sin(A * Mathf.PI);
        Bend(F.ArmR, _foreR, _shoulderR, Vector3.Lerp(OnHip, free, A) + round, Vector3.Lerp(V(1f, 0.1f, -0.25f), V(0.8f, -1f, 0f), A), Upper, Fore);
        _finger.localScale = V(1f, 1f, 1f) * Mathf.Max(0.01f, C);

        // The basket hangs straight down from her elbow and lags behind her.
        float turn = F.Body.localEulerAngles.y + F.Torso.localEulerAngles.x, moved = Mathf.DeltaAngle(_was, turn);
        _was = turn;
        _swing += (-_sway * 60f - _swing * 5f) * dt + moved * 2.5f;
        _sway = Mathf.Clamp(_sway + _swing * dt, -22f, 22f);
        _basket.localPosition = F.Torso.InverseTransformPoint(_foreL.position) + V(-0.015f, 0.045f);
        _basket.localRotation = Quaternion.Inverse(F.Torso.localRotation) * Quaternion.Euler(_sway + Mathf.Sin(t * Mathf.PI / 2f) * 3f, 0f, -4f);

        bool talking = haggling && SkillAge > Talks && SkillAge < Silent;
        float open = talking ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(SkillAge * 15f)) : 0f;
        _jaw.localPosition = V(0f, 0.025f - 0.05f * open, 0.2f);
        _jaw.localRotation = Quaternion.Euler(16f * open, 0f, 0f);
        _brow.localPosition = V(0.115f, 0.272f + (talking || SkillAge > 2.6f ? 0.02f : 0f), 0.2f);
    }
}
