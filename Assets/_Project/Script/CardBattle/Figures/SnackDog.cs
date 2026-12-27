using UnityEngine;
using static DogParts;

// A grey bulldog shaped like a pear, sour of face. Its right arm never lets go of the bag of biscuits against its belly, on
// the side the battle's camera sees; the left punches; for the
// skill it throws back its head and empties the bag into its mouth, and is the healthier for it.
sealed class SnackDog : KeyedMoves
{
    static readonly Color Fur = new Color(0.3f, 0.33f, 0.4f), Dark = new Color(0.1f, 0.11f, 0.145f), Pale = new Color(0.86f, 0.84f, 0.8f);
    static readonly Color Shirt = new Color(0.05f, 0.27f, 0.5f);
    static readonly Color Bag = new Color(0.72f, 0.04f, 0.05f), Band = new Color(1f, 0.72f, 0.12f), Biscuit = new Color(0.8f, 0.46f, 0.15f);
    const float Pours = 0.5f, Poured = 1.35f, Eaten = 1.9f, SkillEnds = 2.6f;   // of the skill: biscuits falling, no more, gone down, over
    const int Mouthfuls = 20;                                      // it is told of, from the first biscuit in to the last gone down
    const float Chews = 24f, CrumbEvery = 0.12f;
    const float PieceEvery = 0.17f, Falls = 0.26f;                 // the biscuits out of the bag, and each one's way down
    const float PeekEvery = 5f, PeekTime = 1.3f;                   // standing about, a look into the bag

    static readonly Vector3 BagAt = V(0.27f, 0.19f, 0.37f);        // round at its right, where the battle's camera sees it
    static readonly Vector3 PourFrom = V(0.03f, 0.28f, 0.02f);     // the bag's mouth off its own, to pour
    const float Hip = 0.21f, Upper = 0.15f, Fore = 0.17f;          // of its body, in body heights: the hip's height, and an arm's two parts

    Transform _belly, _bag, _foreR, _jaw, _open, _shut;
    readonly Transform[] _pieces = new Transform[2];
    readonly Transform[] _cheeks = new Transform[2];
    Vector3 _shoulderR;
    float _crumb, _idle;
    int _spilt;

    public static void Build(BlockFigure f) => new SnackDog().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, V(-0.14f, Hip)); f.LegR = f.Pivot("LegR", f.Body, V(0.14f, Hip));
        foreach (var leg in new[] { f.LegL, f.LegR })
        {
            B(f, leg, 0f, -0.08f, 0f, 0.18f, 0.2f, 0.2f, Fur);
            B(f, leg, 0f, 0.03f - Hip, 0.02f, 0.21f, 0.06f, 0.26f, Pale);
        }
        // Narrow at the shoulders, broad and round below; the shirt stops short of the belly.
        f.Torso = f.Pivot("Torso", f.Body, V(0f, Hip));
        B(f, f.Torso, 0f, 0.235f, 0f, 0.45f, 0.26f, 0.31f, Shirt);
        _belly = f.Pivot("Belly", f.Torso, V(0f, 0.11f, 0.04f));
        B(f, _belly, 0f, 0.03f, 0f, 0.64f, 0.18f, 0.42f, Shirt);
        B(f, _belly, 0f, 0.035f, 0.01f, 0.5f, 0.2f, 0.56f, Shirt);
        B(f, _belly, 0f, -0.075f, 0f, 0.615f, 0.13f, 0.4f, Pale);
        B(f, _belly, 0f, -0.08f, 0.01f, 0.47f, 0.13f, 0.53f, Pale);
        f.Tail = f.Pivot("Tail", f.Torso, V(0f, 0.1f, -0.23f), V(30f));
        B(f, f.Tail, 0f, 0f, -0.03f, 0.08f, 0.08f, 0.09f, Fur);

        f.ArmL = f.Pivot("ArmL", f.Torso, V(-0.285f, 0.3f, 0.02f)); f.ArmR = f.Pivot("ArmR", f.Torso, V(0.285f, 0.3f, 0.02f));
        _shoulderR = f.ArmR.localPosition;
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -0.065f, 0f, 0.15f, 0.2f, 0.17f, Shirt);
            var fore = f.Pivot("Fore", arm, V(0f, -Upper));
            B(f, fore, 0f, -0.045f, 0f, 0.13f, 0.17f, 0.145f, Fur);
            B(f, fore, 0f, -Fore + 0.01f, 0f, 0.155f, 0.12f, 0.165f, Pale);
            _foreR = fore;
        }
        f.Grip = f.Pivot("Grip", f.ArmR, V(0f, -Upper - Fore));

        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, 0.345f, 0.03f));
        B(f, head, 0f, 0.175f, 0f, 0.47f, 0.35f, 0.38f, Fur);
        _open = f.Pivot("Open", head, Vector3.zero);
        _shut = f.Pivot("Shut", head, Vector3.zero);
        foreach (int s in Sides)
        {
            Eye(f, _open, s, 0.215f, 0.075f, 0.075f);
            B(f, _open, s * 0.12f, 0.27f, 0.21f, 0.15f, 0.045f, 0.035f, Dark, rz: s * 17f);   // the scowl
            B(f, _shut, s * 0.12f, 0.225f, 0.2f, 0.11f, 0.03f, 0.02f, Dark, rz: s * -14f);
            var cheek = _cheeks[s < 0 ? 0 : 1] = f.Pivot("Cheek", head, V(s * 0.15f, 0.075f, 0.2f));
            B(f, cheek, 0f, 0f, 0.01f, 0.16f, 0.17f, 0.15f, Pale);
        }
        B(f, head, 0f, 0.125f, 0.225f, 0.2f, 0.11f, 0.13f, Pale);
        B(f, head, 0f, 0.175f, 0.285f, 0.11f, 0.06f, 0.05f, Black);
        B(f, head, 0f, 0.045f, 0.19f, 0.15f, 0.06f, 0.13f, Mouth);
        _jaw = f.Pivot("Jaw", head, V(0f, 0.03f, 0.22f));
        B(f, _jaw, 0f, 0f, 0.01f, 0.18f, 0.08f, 0.13f, Fur);
        foreach (int s in Sides) B(f, _jaw, s * 0.05f, 0.05f, 0.062f, 0.03f, 0.045f, 0.02f, White);

        foreach (int s in Sides)
        {
            // Folded over: out from the corner of the head, then down.
            var ear = f.Pivot("Ear", head, V(s * 0.2f, 0.335f, -0.02f), V(0f, 0f, s * 10f));
            B(f, ear, s * 0.045f, 0.01f, 0f, 0.15f, 0.055f, 0.16f, Dark);
            B(f, ear, s * 0.1f, -0.055f, 0.003f, 0.054f, 0.12f, 0.166f, Dark);
        }

        _bag = f.Pivot("Bag", f.Torso, BagAt);
        _bag.localScale = Vector3.one * 1.13f;
        B(f, _bag, 0f, 0f, 0f, 0.24f, 0.26f, 0.13f, Bag);
        B(f, _bag, 0f, -0.01f, 0f, 0.252f, 0.12f, 0.142f, Band);
        B(f, _bag, 0f, -0.01f, 0.074f, 0.1f, 0.03f, 0.012f, Biscuit);
        foreach (int s in Sides) B(f, _bag, s * 0.05f, -0.01f, 0.075f, 0.035f, 0.065f, 0.014f, Biscuit);
        B(f, _bag, 0f, 0.13f, 0f, 0.2f, 0.02f, 0.09f, Mouth);
        B(f, _bag, -0.055f, 0.145f, 0.01f, 0.07f, 0.09f, 0.035f, Biscuit, rz: 14f);
        B(f, _bag, 0.045f, 0.14f, -0.015f, 0.07f, 0.08f, 0.035f, Biscuit, rz: -10f);

        for (int i = 0; i < _pieces.Length; i++)
        {
            var piece = _pieces[i] = f.Pivot("Piece", f.Torso, Vector3.zero);
            B(f, piece, 0f, 0f, 0f, 0.15f, 0.06f, 0.06f, Biscuit);
            foreach (int s in Sides) B(f, piece, s * 0.075f, 0f, 0f, 0.06f, 0.12f, 0.065f, Biscuit);
        }

        // A: the bag lifted over its mouth; B: turned over; C: cheeks full.
        Rest = new Key { L = V(-6f, 0f, -26f) };
        Stride = Rest with { Torso = V(4f), L = V(-6f, 0f, -30f) };
        ArmSwing = 22f;

        var cocked = Rest with { L = V(48f, 0f, -24f), Torso = V(-4f, -24f), Head = V(0f, 18f), At = V(0f, 0f, -0.04f), Low = 0.03f };
        var punch = Rest with { L = V(-94f, 8f), Torso = V(10f, 30f), Head = V(-8f, -24f), At = V(0f, 0f, 0.13f), LegR = 24f, LegL = -28f, Snap = true };
        Attack = new Move(1.05f, new[] { cocked with { T = 0.3f }, punch with { T = 0.42f }, punch with { T = 0.6f } }, (0.42f, null));
        var under = Rest with { L = V(34f, 0f, -10f), Torso = V(16f, -16f), Head = V(-10f, 10f), Low = 0.08f };
        var upper = Rest with { L = V(-142f, 12f), Torso = V(-12f, 26f), Head = V(4f, -18f), At = V(0f, 0.03f, 0.1f), LegR = 18f, LegL = -22f, Snap = true };
        OtherAttack = new Move(1.05f, new[] { under with { T = 0.3f }, upper with { T = 0.42f }, upper with { T = 0.6f } }, (0.42f, null));

        var stand = Rest with { Low = 0.03f, LegR = 0f, LegL = 0f };
        var pour = stand with { A = 1f, B = 1f, Head = V(-58f), Torso = V(-9f), L = V(-24f, 0f, -52f) };
        var chew = stand with { C = 1f, Head = V(-4f), L = V(-20f, 0f, -14f) };
        var pat = stand with { L = V(-48f, 10f), Torso = V(-9f), Head = V(-8f) };
        Skill = new Move(SkillEnds, new[]
        {
            stand with { T = 0.12f, Low = 0.05f, Torso = V(6f) }, pour with { T = 0.38f, B = 0.1f }, pour with { T = Pours },
            pour with { T = 0.9f, C = 0.5f }, pour with { T = Poured + 0.05f, C = 1f }, chew with { T = 1.6f }, chew with { T = Eaten - 0.1f },
            chew with { T = Eaten, C = 0f, Head = V(-14f) },
            pat with { T = 2.04f }, pat with { T = 2.14f, L = V(-68f, 4f) }, pat with { T = 2.24f }, pat with { T = 2.34f, L = V(-68f, 4f) }, pat with { T = 2.42f },
        }, Meal());
    }

    static (float, System.Action)[] Meal()
    {
        var beats = new (float, System.Action)[Mouthfuls];
        for (int i = 0; i < Mouthfuls; i++) beats[i] = (Mathf.Lerp(Pours + Falls, Eaten, i / (Mouthfuls - 1f)), null);
        return beats;
    }

    protected override void Also(float lean)
    {
        bool eating = Playing(Skill);
        float step = Mathf.DeltaAngle(0f, F.LegL.localEulerAngles.x) / BlockFigure.LegSwing * Walking;
        F.Body.localRotation *= Quaternion.Euler(0f, 0f, step * 6f);
        F.Body.localPosition += V(0f, 0.05f * Mathf.Abs(step));   // up on the foot it leans over

        // Out of its stand now and then, nose into the bag.
        _idle = Walking > 0f || eating || Playing(Attack) || Playing(OtherAttack) ? 0f : _idle + Time.deltaTime;
        float peek = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((_idle % PeekEvery - PeekEvery + PeekTime) / PeekTime) * Mathf.PI) * 2f);
        F.Head.localRotation *= Quaternion.Euler(20f * peek, 24f * peek, 0f);
        // The bag against its belly, up a little to be looked into, or lifted, turned over its mouth and shaken.
        bool pours = eating && SkillAge >= Pours && SkillAge < Poured;
        Vector3 mouth = F.Torso.InverseTransformPoint(F.Head.TransformPoint(V(0f, 0.05f, 0.27f)));
        Quaternion turned = Quaternion.Slerp(Quaternion.Euler(-6f, 36f, 6f), Quaternion.Euler(0f, 0f, 152f), B);
        Vector3 over = mouth + PourFrom - turned * V(0f, 0.15f) + V(0f, pours ? 0.025f * Mathf.Sin(SkillAge * 37f) : 0f), round = V(0.1f, 0f, 0.14f) * Mathf.Sin(A * Mathf.PI);
        _bag.localPosition = Vector3.Lerp(BagAt + V(0f, 0.05f * peek), over, A) + round;
        _bag.localRotation = turned;
        Vector3 hold = Vector3.Lerp(V(0.05f, -0.16f, -0.02f), V(-0.13f, -0.05f, 0.02f), A);
        Bend(F.ArmR, _foreR, _shoulderR, F.Torso.InverseTransformPoint(_bag.TransformPoint(hold)), V(1f, -0.3f, -0.6f), Upper, Fore);
        Pour(mouth);

        // The belly gives at every footfall and every pat.
        float give = 0.07f * (1f - Mathf.Abs(step)) * Walking;
        if (eating && SkillAge > Eaten) give = 0.08f * Mathf.Abs(Mathf.Sin((SkillAge - Eaten) * 15.7f)) * Mathf.Clamp01((SkillEnds - SkillAge) * 4f);
        _belly.localScale = V(1f + give * 0.6f, 1f - give, 1f + give);

        float bite = Mathf.Sin(SkillAge * Chews);
        for (int i = 0; i < 2; i++)
            _cheeks[i].localScale = Vector3.one * (1f + C * (0.42f + 0.1f * (i == 0 ? bite : -bite)));
        float wide = eating && SkillAge < Eaten ? Mathf.Clamp01(A * 1.5f) : 0f;
        _jaw.localPosition = V(0f, 0.03f - 0.065f * wide - 0.014f * C * (1f - wide) * (1f + bite), 0.22f);
        _jaw.localRotation = Quaternion.Euler(24f * wide, 0f, 0f);
        bool glad = eating && SkillAge > Pours;
        _open.gameObject.SetActive(!glad);
        _shut.gameObject.SetActive(glad);
        if (!eating || SkillAge < Poured || C < 0.5f || (_crumb -= Time.deltaTime) > 0f) return;
        _crumb = CrumbEvery;
        BossFx.Bit(F.Head.TransformPoint(V(Random.Range(-0.12f, 0.12f), 0.02f, 0.32f)), Vector3.one * Tall * 0.05f, Biscuit,
            F.transform.forward * 0.25f + Random.insideUnitSphere * 0.25f, 0.45f, 4f, 200f);
    }

    // Biscuits big enough to count, one after another out of the bag into its mouth; every other one brings along one that misses.
    void Pour(Vector3 mouth)
    {
        float since = SkillAge - Pours;
        int last = Mathf.FloorToInt((Poured - Pours) / PieceEvery);
        Vector3 from = F.Torso.InverseTransformPoint(_bag.TransformPoint(V(0f, 0.15f)));
        for (int i = 0; i < _pieces.Length; i++)
        {
            // The youngest of those this one stands for that is out by now.
            int n = Mathf.FloorToInt(since / PieceEvery);
            if ((n - i) % _pieces.Length != 0) n--;
            float k = (since - n * PieceEvery) / Falls;
            bool falling = since >= 0f && n >= 0 && n <= last && k < 1f;
            _pieces[i].gameObject.SetActive(falling);
            if (!falling) continue;
            _pieces[i].localPosition = Vector3.Lerp(from, mouth, k * (0.4f + 0.6f * k));
            _pieces[i].localRotation = Quaternion.Euler(n * 50f, n * 70f, 160f * k + n * 40f);
        }
        if (since < 0f) { _spilt = 0; return; }
        if (since < _spilt * 2 * PieceEvery + 0.08f || SkillAge > Poured) return;
        float side = _spilt++ % 2 == 0 ? 1f : -1f;
        BossFx.Bit(F.Torso.TransformPoint(from), V(0.15f, 0.08f, 0.06f) * Tall, Biscuit, F.transform.TransformDirection(V(side * 0.9f, 0.5f, 0.35f)), 0.7f, 5f, 260f);
    }
}
