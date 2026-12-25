using System.Collections.Generic;
using UnityEngine;

// One with a blade in each paw. He strikes with one, the next time with the other; for his skill he goes at it eight times
// over and brings both down at the end.
abstract class TwoBladesDog : KeyedMoves
{
    static readonly Color Slash = new Color(0.95f, 0.98f, 1f);
    const int Blows = 8;

    // Builds him, with a grip and a blade in his left paw too (LeftGrip).
    protected abstract void Dress(BlockFigure f);

    protected sealed override void Lay(BlockFigure f)
    {
        Dress(f);
        Rest = new Key { R = V(-52f, 18f), L = V(-62f, -14f), Held = V(-118f, -18f), HeldL = V(-108f, 16f), Torso = V(12f), Head = V(-10f), Low = 0.05f };
        Stride = new Key { R = V(38f, 0f, 16f), L = V(38f, 0f, -16f), Held = V(70f, 12f), HeldL = V(70f, -12f), Torso = V(22f), Head = V(-16f) };
        ArmSwing = 14f;
        var right = Rest with { R = V(-88f, -10f), Held = V(-90f, -4f), L = V(20f, 0f, -24f), HeldL = V(-70f, -10f), Torso = V(14f, -28f), Head = V(-8f, 26f), At = V(0f, 0f, 0.13f), LegL = 20f, LegR = -30f, Snap = true };
        var left = Rest with { L = V(-88f, 10f), HeldL = V(-90f, 4f), R = V(20f, 0f, 24f), Held = V(-70f, 10f), Torso = V(14f, 28f), Head = V(-8f, -26f), At = V(0f, 0f, 0.13f), LegL = -30f, LegR = 20f, Snap = true };
        Move Blow(Key raised, Key down) => new Move(0.5f, new[]
        {
            raised with { T = 0.1f, At = V(0f, 0f, -0.04f), Snap = false }, down with { T = 0.18f }, down with { T = 0.27f },
        }, (0.17f, null));
        Attack = Blow(left, right);
        OtherAttack = Blow(right, left);

        var keys = new List<Key> { Rest with { T = 0.35f, Low = 0.11f, At = V(0f, 0f, -0.1f), R = V(40f, 0f, 20f), L = V(40f, 0f, -20f), Held = V(-80f), HeldL = V(-80f) } };
        var beats = new List<(float, System.Action)>();
        for (int i = 0; i < Blows; i++)
        {
            float t = 0.45f + i * 0.09f;
            keys.Add((i % 2 == 0 ? right : left) with { T = t });
            beats.Add((t, Streak));
        }
        keys.Add(Rest with { T = 1.32f, Torso = V(-12f), R = V(-140f, 10f), L = V(-140f, -10f), Held = V(-190f), HeldL = V(-190f), At = V(0f, 0.08f, 0.05f) });
        var both = Rest with { T = 1.42f, Torso = V(28f), R = V(-74f, -8f), L = V(-74f, 8f), Held = V(-72f, -8f), HeldL = V(-72f, 8f), At = V(0f, 0f, 0.16f), Snap = true };
        keys.Add(both);
        keys.Add(both with { T = 1.62f, Snap = false });
        beats.Add((1.41f, Burst));
        Skill = new Move(1.95f, keys.ToArray(), beats.ToArray());
    }

    void Streak()
    {
        Vector3 at = World(0f, 0.55f, 0.5f) + Random.insideUnitSphere * 0.1f;
        BossFx.Beam(at, at + F.transform.forward * 0.3f, 0.02f, Slash, 0.12f);
    }

    void Burst()
    {
        Vector3 at = World(0f, 0.5f, 0.75f);
        var bits = Spray.Create(0.25f, 0f);
        for (int i = 0; i < 8; i++) bits.Add(at, Random.onUnitSphere * Random.Range(0.8f, 1.6f), Random.Range(0.03f, 0.06f), Slash);
    }
}
