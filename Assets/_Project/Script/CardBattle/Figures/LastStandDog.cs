using System.Collections.Generic;
using UnityEngine;
using static DogParts;

// One with nothing to lose, and a weapon bigger than he is, brought down with both paws. Badly hurt he heaves for breath,
// steam at every one; brought down, he goes on one knee, leaning on the weapon, and gets up again.
abstract class LastStandDog : KeyedMoves
{
    static readonly Color Slash = new Color(0.95f, 0.98f, 1f), Hot = new Color(1f, 0.08f, 0.02f);
    const float Puffs = 0.37f, Worked = 2f;   // seconds between them; how fast he gets into that state, a second

    const float Bite = 0.03f;                 // how deep the weapon may go into the ground, in body heights

    readonly List<Vector3> _corners = new List<Vector3>();   // of the weapon's boxes, in the grip
    Move _rise;
    bool _down;
    float _hurt, _puff;

    protected abstract void Dress(BlockFigure f);

    protected sealed override void Lay(BlockFigure f)
    {
        Dress(f);
        foreach (Transform box in f.Grip)
            for (int i = 0; i < 8; i++)
                _corners.Add(box.localPosition + box.localRotation * Vector3.Scale(box.localScale, V((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f)));

        // The weapon up at his shoulder; dragged behind as he runs.
        Rest = new Key { R = V(-48f, 0f, 26f), L = V(-14f, 0f, -14f), Held = V(-198f, 0f, 22f), Torso = V(10f), Head = V(-4f) };
        Stride = Rest with { R = V(38f, 0f, 18f), Held = V(62f, 20f), Torso = V(18f), Head = V(-10f) };
        ArmSwing = 10f;

        var up = Rest with { R = V(-150f, 14f), Held = V(-215f, 14f), L = V(-150f, 26f), Torso = V(-18f), Head = V(8f), LegL = -20f, LegR = 18f };
        var land = Rest with { R = V(-62f, -10f), Held = V(-62f, -6f), L = V(-62f, 24f), Torso = V(30f), Head = V(-20f), At = V(0f, 0f, 0.14f), LegL = -38f, LegR = 34f, Snap = true };
        Attack = new Move(1.35f, new[] { up with { T = 0.55f }, land with { T = 0.64f }, land with { T = 0.95f } },
            (0.63f, () => SlashArc.Show(World(0f, 0.62f, 0.12f), F.transform.rotation * Quaternion.Euler(0f, 0f, 90f), 0.85f * Tall, 120f, Slash, 0.09f)));

        // All of it within the time the game keeps him down (Troop.DownTime).
        var down = Rest with { R = V(-142f, 6f), Held = V(-24f, 0f), L = V(-34f, 10f), Torso = V(18f), Head = V(26f), Low = 0.12f, LegL = -62f, LegR = 46f };
        var roar = Rest with { R = V(-20f, 0f, 60f), Held = V(-60f, 60f), L = V(-20f, 0f, -60f), Torso = V(-18f), Head = V(-18f), LegL = -14f, LegR = 14f };
        _rise = new Move(1.9f, new[]
        {
            Rest with { T = 0.15f, Torso = V(-16f), Head = V(-14f), R = V(10f, 0f, 30f), At = V(0f, 0f, -0.1f) },
            down with { T = 0.35f, Snap = true }, down with { T = 0.75f, Torso = V(24f), Head = V(32f) },
            down with { T = 0.88f, Torso = V(15f) }, down with { T = 1f, Torso = V(22f), Head = V(30f) },
            roar with { T = 1.3f }, roar with { T = 1.6f },
        }, (0.35f, () => BossFx.Puff(F.transform.position + V(0f, 0.05f, 0.2f), 0.12f, 8)),
           (1.25f, () => BossFx.Burst(World(0f, 0.6f, 0f), 14, 0.07f, Hot, 1.6f, 0.35f)));
    }

    protected override void Also(float lean)
    {
        if (F.Downed && !_down) Play(_rise);
        _down = F.Downed;

        KeepAbove();

        _hurt = Mathf.MoveTowards(_hurt, F.Desperate ? 1f : 0f, Worked * Time.deltaTime);
        float breath = Mathf.Sin(Time.time * (F.Desperate ? 17f : 3f));
        F.Torso.localScale = V(1f + breath * Mathf.Lerp(0.008f, 0.03f, _hurt), 1f + breath * Mathf.Lerp(0.005f, 0.02f, _hurt), 1f + breath * Mathf.Lerp(0.01f, 0.045f, _hurt));
        if (!F.Desperate || (_puff -= Time.deltaTime) > 0f) return;
        _puff = Puffs;
        BossFx.Bit(F.Head.TransformPoint(V(0f, 0.1f, 0.36f)), Vector3.one * 0.05f, White, F.transform.forward * 0.4f + Vector3.up * 0.25f, 0.35f, 0f, 90f, 1.2f);
    }

    // A pose that would drive the weapon into the ground tips it up, the way it already leans, till it only rests there.
    void KeepAbove()
    {
        Quaternion held = F.Grip.rotation;
        if (Sunk(held) <= Bite) return;
        Vector3 along = held * Vector3.down, ahead = V(along.x, 0f, along.z);
        if (ahead.sqrMagnitude < 0.0001f) ahead = F.transform.forward;
        Vector3 axis = Vector3.Cross(along, ahead.normalized).normalized;
        float from = 0f, to = 120f;
        for (int i = 0; i < 8; i++)
        {
            float half = (from + to) * 0.5f;
            if (Sunk(Quaternion.AngleAxis(half, axis) * held) > Bite) from = half;
            else to = half;
        }
        F.Grip.rotation = Quaternion.AngleAxis(to, axis) * held;
    }

    // How far under the ground its lowest corner is with the grip turned so, in body heights.
    float Sunk(Quaternion held)
    {
        float low = float.MaxValue;
        foreach (var corner in _corners) low = Mathf.Min(low, (held * corner).y);
        return (F.transform.position.y - F.Grip.position.y) / Tall - low;
    }
}
