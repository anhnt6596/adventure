using System;
using UnityEngine;
using static CatParts;
using static DogParts;

// Tall, thin and proud, dark at every end, a fish's whole skeleton for a javelin. For his skill he holds it up while it
// grows, draws right back, and throws it through the whole file of them.
sealed class SiameseCat : KeyedMoves
{
    static readonly Color Coat = new Color(1f, 0.8f, 0.55f), Warm = new Color(0.62f, 0.38f, 0.2f), Point = new Color(0.27f, 0.125f, 0.065f);
    static readonly Color Blue = new Color(0.12f, 0.75f, 1f), Collar = new Color(0.72f, 0.03f, 0.03f), Bell = new Color(0.95f, 0.58f, 0.05f);
    static readonly Color Bone = new Color(0.95f, 0.92f, 0.8f);
    const float Leaves = 1.36f, Again = 1.95f;         // seconds into the skill: the spear goes, another is taken from behind his back
    const float Grows = 0.42f, Grown = 0.78f, Great = 1.75f;
    static readonly Action<Transform> Flying = t => Spear((c, s, col) => BlockFigure.Cube(t, V(c.x, c.z, -c.y), V(s.x, s.z, s.y), col));
    static readonly Action<Transform> GreatFlying = t =>
    {
        Flying(t);
        foreach (int s in Sides) BlockFigure.Cube(t, V(s * 0.1f, 0f, -0.75f), V(0.025f, 0.025f, 0.7f), Blue, default, false);
    };
    Transform _spear;
    Transform[] _links;

    public static void Build(BlockFigure f) => new SiameseCat().Bind(f);

    // The bones of a whole fish, a body's length, its head the way a grip points (down, before it is turned).
    static void Spear(Action<Vector3, Vector3, Color> box)
    {
        box(V(0f, -0.41f), V(0.2f, 0.19f, 0.09f), Bone);
        box(V(0f, -0.53f), V(0.12f, 0.08f, 0.07f), Bone);
        box(V(0.045f, -0.43f), V(0.055f, 0.055f, 0.105f), Black);
        box(V(-0.045f, -0.43f), V(0.055f, 0.055f, 0.105f), Black);
        box(V(0f, 0.02f), V(0.045f, 0.72f, 0.045f), Bone);
        for (int i = 0; i < 4; i++) box(V(0f, -0.23f + i * 0.125f), V(0.34f - i * 0.055f, 0.045f, 0.04f), Bone);
        foreach (int s in Sides) box(V(s * 0.07f, 0.4f), V(0.085f, 0.13f, 0.042f), Bone);
    }

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Warm, feet: Point, torso: Coat, sleeves: Coat, paws: Point, girth: 0.78f, stature: 1.45f, paw: 1.45f);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.215f, 0f, 0.1f, 0.12f, 0.115f, Warm);   // the coat darkens towards the paws
        B(f, f.Torso, 0f, f.Neck - 0.035f, 0f, 0.31f, 0.085f, 0.235f, Collar);
        B(f, f.Torso, 0f, f.Neck - 0.09f, 0.115f, 0.085f, 0.085f, 0.06f, Bell);
        _links = LongTail(f, -0.09f, 0.065f, Warm, Point);
        var head = CatHead(f, Coat, Point, Point, 0.42f, 0.15f, 1.3f);
        B(f, head, 0f, 0.1f, 0.205f, 0.29f, 0.15f, 0.024f, Warm);   // darker round the muzzle and up the nose
        B(f, head, 0f, 0.21f, 0.205f, 0.075f, 0.13f, 0.02f, Warm);
        foreach (int s in Sides) CatEye(f, head, s, Blue, 0.1f);

        _spear = f.Pivot("Spear", f.Grip, Vector3.zero, V(0f, 50f));
        Spear((c, s, col) => f.Box(_spear, c, s, col));
        f.Thrown = Flying;
        f.ThrownStraight = true;
        f.Piercing = GreatFlying;
        f.PiercingSize = Great;

        // Stood up beside him like a lance.
        Rest = new Key { R = V(-52f, 0f, 26f), Held = V(-168f, -30f), L = V(-4f, 0f, -14f), Yaw = 8f, Head = V(0f, -6f) };
        Stride = Rest with { R = V(-54f, 0f, 24f), Held = V(-150f, -20f), Torso = V(5f), Yaw = 0f };
        ArmSwing = 6f;
        var drawn = Rest with { R = V(-196f, 0f, 30f), Held = V(-97f, 4f), L = V(-88f, 12f), Torso = V(-12f, 30f), Head = V(8f, -28f), Yaw = 0f, LegL = -26f, LegR = 22f, At = V(0f, 0f, -0.06f) };
        var thrown = Rest with { R = V(-62f, -18f), Held = V(-70f, -10f), L = V(38f, 0f, -20f), Torso = V(26f, -28f), Head = V(-18f, 24f), Yaw = 0f, LegL = -34f, LegR = 40f, At = V(0f, 0f, 0.12f), Snap = true };
        Attack = new Move(1.02f, new[]
        {
            drawn with { T = 0.3f }, drawn with { T = 0.38f }, thrown with { T = 0.48f }, thrown with { T = 0.6f },
            Rest with { T = 0.8f, R = V(40f, 0f, 14f), Held = V(-20f) },
        }, (0.44f, null));

        // Held up overhead while it grows, a skip ahead, and gone.
        var up = Rest with { R = V(-172f, 0f, 10f), Held = V(-180f), L = V(-150f, 0f, -24f), Torso = V(-8f), Head = V(-22f), Yaw = 0f };
        var aim = drawn with { Torso = V(-20f, 34f), Low = 0.04f };
        var far = thrown with { Torso = V(34f, -30f), At = V(0f, 0f, 0.3f) };
        Skill = new Move(2.2f, new[]
        {
            up with { T = 0.28f }, up with { T = Grown }, aim with { T = 1.02f }, aim with { T = 1.2f },
            aim with { T = 1.28f, At = V(0f, 0.14f, 0.14f) }, far with { T = Leaves + 0.03f }, far with { T = 1.7f },
            Rest with { T = Again, R = V(40f, 0f, 14f), Held = V(-20f) },
        }, (0.6f, Glint), (Leaves, null));
    }

    void Glint()
    {
        Vector3 at = World(0.1f, 1.35f, 0f);
        var bits = Spray.Create(0.4f, 0f);
        for (int i = 0; i < 9; i++) bits.Add(at, UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(0.55f, 1.1f), UnityEngine.Random.Range(0.03f, 0.06f), Blue);
    }

    protected override void Also(float lean)
    {
        Sway(_links, 26f);
        float skill = SkillAge;
        _spear.gameObject.SetActive(skill < Leaves || skill > Again);
        _spear.localScale = Vector3.one * (skill >= 0f && skill < Leaves ? Mathf.Lerp(1f, Great, Mathf.SmoothStep(0f, 1f, (skill - Grows) / (Grown - Grows))) : 1f);
    }
}
