using System;
using UnityEngine;
using static DogParts;

// A woodcutter with one axe. It flies on well past whoever it was thrown at, through all in its way, and until he has
// walked over to it he has nothing to fight with: he hurries along with his paws out for it.
sealed class Beaver : KeyedMoves
{
    static readonly Color Fur = new Color(0.33f, 0.14f, 0.05f), Pale = new Color(0.78f, 0.52f, 0.28f), Scale = new Color(0.1f, 0.055f, 0.045f), Ridge = new Color(0.2f, 0.115f, 0.085f);
    static readonly Color Tooth = new Color(1f, 0.95f, 0.8f), Wood = new Color(0.62f, 0.36f, 0.13f), Steel = new Color(0.4f, 0.45f, 0.52f), Edge = new Color(0.88f, 0.92f, 0.96f);
    const float Haft = 0.5f;            // paw to blade
    const float TakeUp = 0.14f;         // seconds from having it back to having it up by his shoulder
    static readonly Action<Transform> Loose = t => Axe((c, s, col) => BlockFigure.Cube(t, c + V(0f, Haft), s, col));

    Transform _axe;
    Key _armed, _empty, _armedWalk;
    float _bare;

    public static void Build(BlockFigure f) => new Beaver().Bind(f);

    static void Axe(Action<Vector3, Vector3, Color> box)
    {
        box(V(0f, -0.2f), V(0.055f, 0.84f, 0.055f), Wood);
        box(V(0f, -Haft, -0.03f), V(0.12f, 0.2f, 0.19f), Steel);
        box(V(0f, -Haft, 0.13f), V(0.085f, 0.31f, 0.15f), Steel);
        box(V(0f, -Haft, 0.24f), V(0.045f, 0.43f, 0.09f), Edge);
    }

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: Scale, torso: Fur, sleeves: Fur, paws: Scale, girth: 1.4f, stature: 0.8f, paw: 1.2f);
        var t = f.Torso;
        Color cloth = AnimalParts.Cloth(f);
        B(f, t, 0f, 0.11f, 0.13f, 0.34f, 0.21f, 0.14f, Pale);
        B(f, t, 0f, f.Neck - 0.045f, 0.02f, 0.53f, 0.12f, 0.42f, cloth);
        B(f, t, 0f, f.Neck - 0.12f, 0.2f, 0.17f, 0.17f, 0.075f, cloth, rz: 45f);

        // The paddle of a tail.
        f.Tail = f.Pivot("Tail", t, V(0f, 0.05f, -0.15f));
        B(f, f.Tail, 0f, 0f, -0.06f, 0.13f, 0.08f, 0.14f, Fur);
        B(f, f.Tail, 0f, 0f, -0.29f, 0.3f, 0.055f, 0.36f, Scale);
        for (int i = 0; i < 3; i++) B(f, f.Tail, 0f, 0f, -0.19f - i * 0.1f, 0.24f, 0.069f, 0.03f, Ridge);

        var head = f.Head = f.Pivot("Head", t, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, 0f, 0.5f, 0.36f, 0.4f, Fur);
        B(f, head, 0f, 0.1f, 0.21f, 0.34f, 0.17f, 0.14f, Pale);
        B(f, head, 0f, 0.185f, 0.27f, 0.13f, 0.08f, 0.07f, Black);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.04f, -0.015f, 0.262f, 0.07f, 0.13f, 0.03f, Tooth);
            B(f, head, s * 0.15f, 0.245f, 0.205f, 0.075f, 0.095f, 0.02f, Black);
            B(f, head, s * 0.138f, 0.27f, 0.213f, 0.026f, 0.026f, 0.016f, Shine);
            B(f, head, s * 0.2f, 0.385f, -0.04f, 0.12f, 0.09f, 0.07f, Fur);
        }

        _axe = f.Pivot("Axe", f.Grip, Vector3.zero);
        Axe((c, s, col) => f.Box(_axe, c, s, col));
        f.Hurled = Loose;

        _armed = Rest = new Key { R = V(-78f, 0f, 14f), Held = V(-194f, 0f, 30f), L = V(-6f, 0f, -14f) };   // up by his shoulder, clear of his head
        _armedWalk = Stride = Rest with { Torso = V(4f) };
        _empty = Rest with { R = V(-40f, 0f, 24f), Held = V(-60f), L = V(-40f, 0f, -24f), Torso = V(8f) };
        ArmSwing = 12f;
        var back = Rest with { R = V(-196f, 0f, 8f), Held = V(-236f), L = V(-188f, 0f, -8f), Torso = V(-20f), Head = V(12f), LegL = -20f, LegR = 18f, At = V(0f, 0f, -0.05f) };
        var gone = Rest with { R = V(-58f, 0f, 4f), Held = V(-70f), L = V(-58f, 0f, -4f), Torso = V(34f), Head = V(-26f), LegL = -34f, LegR = 36f, At = V(0f, 0f, 0.1f), Snap = true };
        Attack = new Move(1.25f, new[] { back with { T = 0.36f }, back with { T = 0.5f }, gone with { T = 0.65f }, gone with { T = 1f } }, (0.62f, null));
    }

    protected override void Also(float lean)
    {
        F.Tail.localRotation = Quaternion.Euler(-14f + 4f * Mathf.Sin(Time.time * 3f), 0f, 0f);
        _axe.gameObject.SetActive(!F.Unarmed);
        float bare = F.Unarmed ? 1f : Mathf.MoveTowards(_bare, 0f, Time.deltaTime / TakeUp);
        if (bare == _bare) return;
        _bare = bare;
        Rest = Between(_armed, _empty, bare);
        Stride = Between(_armedWalk, _empty, bare);
    }

    static Key Between(Key a, Key b, float k) => a with
    {
        R = Vector3.Lerp(a.R, b.R, k), Held = Vector3.Lerp(a.Held, b.Held, k), L = Vector3.Lerp(a.L, b.L, k), Torso = Vector3.Lerp(a.Torso, b.Torso, k),
    };
}
