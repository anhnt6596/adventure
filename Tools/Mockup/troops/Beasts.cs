using System;
using System.Collections.Generic;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Draft troops that fight for either side: animals neither dog nor cat. One model each; only the cloth it wears tells
// whose it is.
abstract class Beast : Actor
{
    protected static readonly Color Cloth = new Color(0.02f, 0.15f, 0.62f), CatCloth = new Color(0.72f, 0.03f, 0.03f);
    protected static readonly Color Dirt = new Color(0.3f, 0.16f, 0.07f);

    // Dressed for the cats instead.
    public void ForCats()
    {
        foreach (var r in F.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.color == Cloth) r.sharedMaterial = BlockFigure.Material(CatCloth, false);
    }

    protected bool Four;   // on four legs: the arms are the front pair

    // The body of one on four legs. The torso's joint is at the hips' height, over the middle; the front legs are its arms.
    protected void Quad(BlockFigure f, float hip, float x, float front, float back, Vector3 leg, Color fur, Color foot, float foreX = 0f)
    {
        Four = Level = true;
        if (foreX == 0f) foreX = x;
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, V(0f, hip));
        f.LegL = f.Pivot("LegL", f.Body, V(-x, hip, back));
        f.LegR = f.Pivot("LegR", f.Body, V(x, hip, back));
        f.ArmL = f.Pivot("ArmL", f.Torso, V(-foreX, 0f, front));
        f.ArmR = f.Pivot("ArmR", f.Torso, V(foreX, 0f, front));
        foreach (var l in new[] { f.LegL, f.LegR, f.ArmL, f.ArmR })
        {
            B(f, l, 0f, (0.06f - hip) * 0.5f + 0.03f, 0f, leg.x, hip, leg.z, fur);
            B(f, l, 0f, 0.03f - hip, 0.015f, leg.x + 0.02f, 0.06f, leg.z + 0.04f, foot);
        }
        f.Grip = f.Pivot("Grip", f.ArmR, V(0f, -hip));
        _thick = leg.z * 0.5f + 0.038f;
    }

    float _thick, _push, _nod;
    Vector3[] _joints;
    protected bool Dying => Playing("Die");
    protected float Alive => Dying ? Mathf.Clamp01(1f - Age / 0.35f) : 1f;   // how much of its idle fidgeting is left

    // Its death: the legs slide out from under it, it drops on its belly, the head sinks last. belly: its underside from
    // the hips; droop, nod: how far the head comes down and tips to rest on the ground; push: how far the legs slide out.
    protected void Dies(float belly, float droop, float nod, float push = 0.05f)
    {
        _push = push; _nod = nod;
        K down = Rest with { Low = F.LegL.localPosition.y + belly - 0.004f };
        Define("Die", new[]
        {
            Rest, Rest with { T = 0.12f, Torso = V(-6f), Head = V(-12f) }, down with { T = 0.42f, Snap = true }, down with { T = 0.5f, At = V(0f, 0.025f) }, down with { T = 0.58f, Snap = true },
            down with { T = 0.85f, Reach = V(0f, -droop), Snap = true }, down with { T = 0.9f, Reach = V(0f, -droop) },
        }, (0.42f, () => Dust(F.transform.position + V(0f, 0.03f), 8, 0.06f)));
    }

    protected override void Also(K now)
    {
        if (Four) F.ArmL.localScale = F.ArmR.localScale = F.LegL.localScale;
        if (!Dying) return;
        F.Head.localRotation = Quaternion.Slerp(F.Head.localRotation, Quaternion.Euler(_nod * Mathf.Clamp01((Age - 0.55f) / 0.3f), 10f, 0f), 1f - Alive);
        F.Torso.localPosition = Vector3.Lerp(V(0f, Hip - now.Low), F.Torso.localPosition, Alive);
        if (F.Tail != null) F.Tail.localRotation = Quaternion.Slerp(Quaternion.Euler(-12f, 14f, 0f), F.Tail.localRotation, Alive);
        if (Age > 1.4f) F.Fade = Mathf.Clamp01(1f - (Age - 1.4f) / 0.4f);
        if (Four) Sprawl(Mathf.Clamp01((Age - 0.1f) / 0.32f), now.Low);
    }

    void Sprawl(float k, float low)
    {
        _joints ??= new[] { F.ArmL.localPosition, F.ArmR.localPosition, V(F.LegL.localPosition.x, 0f, F.LegL.localPosition.z), V(F.LegR.localPosition.x, 0f, F.LegR.localPosition.z) };
        const float Limp = 0.6f;   // a leg with nothing on it lies flatter
        k *= k;
        var legs = new[] { F.ArmL, F.ArmR, F.LegL, F.LegR };
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, along = i < 2 ? 1f : -1f;   // the front pair ahead, the hind pair behind
            var way = Quaternion.Euler(0f, side * along * 52f, 0f);
            float stands = i < 2 ? 0f : Hip - low, lies = _thick * Limp - (i < 2 ? Hip - low : 0f);
            legs[i].localRotation = Quaternion.Euler(0f, side * along * 52f * k, 0f) * Quaternion.Euler(-along * 90f * k, 0f, 0f);
            legs[i].localScale = V(1f, Mathf.Lerp(1f - low / Hip, 1f, k), Mathf.Lerp(1f, Limp, k));
            legs[i].localPosition = V(_joints[i].x, Mathf.Lerp(stands, lies, k), _joints[i].z) + way * V(0f, 0f, along * _push * k);
        }
    }

    protected static float Beat(float speed, float late = 0f) => Mathf.Sin(Time.time * speed - late);

    protected void Dust(Vector3 at, int count = 7, float size = 0.07f) => BossFx.Burst(at, count, size, Dirt, 1.3f, 0.35f, 5f);
}

// A miner: round, all claws, a lamp on his helmet. He goes to ground and comes up where nobody is looking.
sealed class Mole : Beast
{
    static readonly Color Fur = new Color(0.085f, 0.05f, 0.045f), Snout = new Color(0.2f, 0.12f, 0.1f), Pink = new Color(0.95f, 0.36f, 0.4f);
    static readonly Color Helmet = new Color(1f, 0.6f, 0.03f), Claw = new Color(0.95f, 0.88f, 0.72f), Lamp = new Color(1f, 0.97f, 0.7f);
    public const float Travel = 2.2f;
    Transform _mound;
    float _crumb;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: Pink, torso: Fur, sleeves: Fur, paws: Pink, girth: 1.45f, stature: 0.72f);
        B(f, f.Torso, 0f, f.Neck - 0.03f, 0f, 0.56f, 0.09f, 0.45f, Cloth);
        B(f, f.Torso, 0.12f, f.Neck - 0.12f, 0.2f, 0.13f, 0.15f, 0.04f, Cloth, rz: 8f);
        B(f, f.Torso, 0f, 0.05f, -0.23f, 0.06f, 0.06f, 0.12f, Pink);
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.17f, 0f, 0.5f, 0.34f, 0.42f, Fur);
        B(f, head, 0f, 0.11f, 0.28f, 0.24f, 0.17f, 0.18f, Snout);
        B(f, head, 0f, 0.13f, 0.4f, 0.13f, 0.11f, 0.09f, Pink);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.15f, 0.215f, 0.212f, 0.045f, 0.045f, 0.02f, White);
            B(f, head, s * 0.148f, 0.212f, 0.22f, 0.024f, 0.024f, 0.02f, Black);
            B(f, head, s * 0.07f, 0.015f, 0.34f, 0.05f, 0.05f, 0.02f, White);
        }
        B(f, head, 0f, 0.285f, 0.03f, 0.58f, 0.035f, 0.56f, Helmet);
        B(f, head, 0f, 0.36f, 0f, 0.53f, 0.13f, 0.46f, Helmet);
        B(f, head, 0f, 0.44f, 0f, 0.36f, 0.05f, 0.32f, Helmet);
        B(f, head, 0f, 0.37f, 0.235f, 0.15f, 0.13f, 0.05f, Black);
        B(f, head, 0f, 0.37f, 0.262f, 0.1f, 0.085f, 0.03f, Lamp);

        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, -0.02f, 0f, 0.22f, 0.13f, 0.17f, Pink);
            for (int i = 0; i < 4; i++) B(f, paw, -0.084f + i * 0.056f, -0.15f, 0f, 0.036f, i == 1 || i == 2 ? 0.17f : 0.14f, 0.06f, Claw);
        }
        _mound = f.Pivot("Mound", null, Vector3.zero);
        Color dark = Dirt * 0.7f; dark.a = 1f;
        B(f, _mound, 0f, 0.05f, 0f, 0.68f, 0.13f, 0.6f, Dirt);
        B(f, _mound, 0.03f, 0.13f, 0.03f, 0.46f, 0.15f, 0.42f, dark, ry: 18f);
        B(f, _mound, -0.02f, 0.22f, 0f, 0.24f, 0.11f, 0.24f, Dirt, ry: 40f);

        Rest = Rest with { R = V(-46f, 0f, 14f), L = V(-46f, 0f, -14f), HR = V(-62f), HL = V(-62f) };
        Stride = Rest with { R = V(-30f, 0f, 20f), L = V(-30f, 0f, -20f), Torso = V(6f) };
        Swing = 18f;
        K up = Rest with { R = V(-150f, 0f, 20f), HR = V(-175f), Torso = V(-10f, 16f), LegL = -14f, LegR = 14f };
        K down = Rest with { R = V(-52f, -16f), HR = V(-40f, -12f), Torso = V(22f, -18f), Head = V(-10f, 12f), At = V(0f, 0f, 0.12f), LegL = -28f, LegR = 28f, Snap = true };
        Define("Claw", new[] { Rest, up with { T = 0.32f }, down with { T = 0.41f }, down with { T = 0.6f }, Rest with { T = 0.9f } },
            (0.4f, () => { for (int i = -1; i <= 1; i++) Cut(World(0.05f + i * 0.09f, 0.45f, 0.12f), F.transform.rotation * Quaternion.Euler(0f, 0f, 78f), 0.62f * Tall, 100f, White, 0.03f); Strike(); }));
        K dive = Rest with { R = V(-165f, 0f, 6f), L = V(-165f, 0f, -6f), HR = V(-170f), HL = V(-170f) };
        const float far = Travel / 0.52f;
        Define("Dig", new[]
        {
            Rest, Rest with { T = 0.2f, Low = 0.08f, Torso = V(14f) }, dive with { T = 0.36f, At = V(0f, 0.26f) },
            dive with { T = 0.6f, At = V(0f, -1.35f), Torso = V(20f), Snap = true }, dive with { T = 0.8f, At = V(0f, -1.35f) },
            dive with { T = 1.9f, At = V(0f, -1.35f, far) }, dive with { T = 2.05f, At = V(0f, -1.35f, far) },
            dive with { T = 2.24f, At = V(0f, 0.32f, far) },
            down with { T = 2.42f, L = V(-52f, 16f), HL = V(-40f, 12f), At = V(0f, 0f, far + 0.05f) }, down with { T = 2.7f, L = V(-52f, 16f), HL = V(-40f, 12f), At = V(0f, 0f, far + 0.05f) },
            Rest with { T = 3f, At = V(0f, 0f, far) },
        }, (0.48f, () => Dust(F.transform.position + V(0f, 0.08f), 16, 0.12f)), (2.12f, () => Dust(F.transform.position + V(0f, 0.1f, Travel), 20, 0.13f)),
           (2.4f, () => Strike()));
    }

    protected override void Also(K now)
    {
        bool under = now.At.y < -0.8f;
        float size = under ? 1f : 0.001f;
        _mound.gameObject.SetActive(under);
        _mound.localPosition = V(0f, Beat(24f) * 0.02f, now.At.z);
        _mound.localScale = V(size, size * (1f + 0.15f * Beat(19f)), size);
        _mound.localRotation = Quaternion.Euler(0f, Beat(13f) * 6f, 0f);
        _crumb -= Time.deltaTime;
        if (!under || _crumb > 0f || Age < 0.85f || Age > 1.9f) return;
        _crumb = 0.07f;   // the furrow it leaves
        BossFx.Bit(F.transform.position + V(UnityEngine.Random.Range(-0.12f, 0.12f), 0.02f, now.At.z * Tall - 0.15f), Vector3.one * 0.12f, Dirt, Vector3.up * 0.15f, 0.9f, 1f);
    }
}

// Bees: what the hive lets out, and each a small troop of its own.
sealed class Bee : Beast
{
    static readonly Color Gold = new Color(1f, 0.55f, 0.02f), Dark = new Color(0.03f, 0.02f, 0.02f), Wing = new Color(0.85f, 0.95f, 1f);
    Transform[] _wings;
    const float Up = 1.7f;

    // Lies along +z, about one long.
    public static Transform[] Boxes(Transform on, Func<Transform, Vector3, Transform> pivot, Action<Transform, Vector3, Vector3, Color> box, bool cloth)
    {
        box(on, V(0f, 0.02f, 0.4f), V(0.46f, 0.42f, 0.26f), Dark);
        box(on, V(0f, 0f, 0.17f), V(0.58f, 0.54f, 0.22f), Gold);
        box(on, V(0f, 0f, -0.02f), V(0.62f, 0.58f, 0.17f), Dark);
        box(on, V(0f, 0f, -0.19f), V(0.56f, 0.52f, 0.19f), Gold);
        box(on, V(0f, 0f, -0.34f), V(0.4f, 0.36f, 0.13f), Dark);
        box(on, V(0f, 0f, -0.48f), V(0.08f, 0.08f, 0.2f), White);
        if (cloth) box(on, V(0f, 0f, 0.29f), V(0.65f, 0.61f, 0.07f), Cloth);
        for (int s = -1; s <= 1; s += 2)
        {
            box(on, V(s * 0.14f, 0.08f, 0.53f), V(0.15f, 0.17f, 0.03f), White);
            box(on, V(s * 0.12f, 0.07f, 0.55f), V(0.07f, 0.1f, 0.02f), Dark);
            box(on, V(s * 0.1f, 0.28f, 0.46f), V(0.04f, 0.18f, 0.04f), Dark);
        }
        var wings = new[] { pivot(on, V(-0.16f, 0.27f, 0f)), pivot(on, V(0.16f, 0.27f, 0f)) };
        for (int i = 0; i < 2; i++) box(wings[i], V((i * 2 - 1) * 0.26f, 0f, -0.05f), V(0.52f, 0.03f, 0.3f), Wing);
        return wings;
    }

    public static void Flap(Transform[] wings, float late = 0f)
    {
        for (int i = 0; i < 2; i++) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i * 2 - 1) * (22f + 42f * Mathf.Sin(Time.time * 70f + late)));
    }

    protected override void Lay(BlockFigure f)
    {
        f.Body = f.Pivot("Body", null, V(0f, 0f));
        f.Torso = f.Pivot("Torso", f.Body, V(0f, 0.3f));
        f.LegL = f.Pivot("LegL", f.Body, V(0f, 0.3f)); f.LegR = f.Pivot("LegR", f.Body, V(0f, 0.3f));
        f.ArmL = f.Pivot("ArmL", f.Torso, Vector3.zero); f.ArmR = f.Pivot("ArmR", f.Torso, Vector3.zero);
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.zero);
        f.Head = f.Pivot("Head", f.Torso, Vector3.zero);
        _wings = Boxes(f.Torso, (on, at) => f.Pivot("Wing", on, at), (on, at, size, c) => f.Box(on, at, size, c), true);
        f.FallTurn = V(0f, 0f, 170f);
        f.LieLift = 0.55f;
        Rest.At = V(0f, Up);
        Stride = Rest with { Torso = V(16f) };
        K back = Rest with { At = V(0f, Up + 0.5f, -0.5f), Torso = V(-20f) };
        K sting = Rest with { At = V(0f, Up - 0.35f, 1.25f), Torso = V(-105f), Snap = true };   // tail first
        Define("Sting", new[] { Rest, back with { T = 0.28f }, sting with { T = 0.4f }, sting with { T = 0.48f }, Rest with { T = 0.8f } }, (0.39f, () => Strike()));
    }

    protected override void Also(K now)
    {
        F.Body.localPosition += V(Beat(3.1f) * 0.12f, Beat(5.3f) * 0.14f);
        F.Torso.localRotation *= Quaternion.Euler(0f, Beat(2.3f) * 8f, Beat(3.1f) * 8f);
        Flap(_wings);
    }

    // One let out of a hive: out of the hole, over to the mark, and round it stinging.
    public sealed class Loose : MonoBehaviour
    {
        Transform[] _wings;
        Vector3 _from, _to;
        float _age, _late, _stung;
        Action _strike;

        public static void Go(Vector3 from, Vector3 to, float size, float late, Action strike)
        {
            var bee = new GameObject("Bee").AddComponent<Loose>();
            var t = bee.transform;
            t.position = from;
            t.localScale = Vector3.one * size;
            bee._from = from; bee._to = to; bee._late = late; bee._strike = strike;
            bee._wings = Boxes(t, (on, at) => { var p = new GameObject("Wing").transform; p.SetParent(on, false); p.localPosition = at; return p; },
                (on, at, s, c) => BlockFigure.Cube(on, at, s, c), false);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, _age / 0.9f), a = _age * 4.2f + _late;
            Vector3 round = _to + V(Mathf.Cos(a) * 0.3f, 0.42f + 0.07f * Mathf.Sin(a * 2.3f), Mathf.Sin(a) * 0.3f), was = transform.position;
            transform.position = Vector3.Lerp(_from, round, k) + V(0.1f * Mathf.Sin(_age * 9f + _late), 0.35f * Mathf.Sin(k * Mathf.PI)) * (1f - k * 0.7f);
            Vector3 way = transform.position - was; way.y *= 0.4f;
            if (way.sqrMagnitude > 1e-8f) transform.rotation = Quaternion.LookRotation(way);
            Flap(_wings, _late);
            _stung += Time.deltaTime;
            if (k < 1f || _stung < 0.9f) return;
            _stung = 0f;
            _strike();
        }
    }
}

// A nest hung from a post: it stands where it is and lets out bees until somebody breaks it. Those already out fly on.
sealed class Hive : Beast
{
    static readonly Color Gold = new Color(0.86f, 0.46f, 0.07f), Deep = new Color(0.58f, 0.26f, 0.03f), Hole = new Color(0.05f, 0.02f, 0.01f);
    static readonly Color Honey = new Color(1f, 0.55f, 0.02f), Post = new Color(0.27f, 0.13f, 0.05f);
    readonly Transform[] _bees = new Transform[3];
    readonly Transform[][] _wings = new Transform[3][];
    Transform _post, _nest;
    Transform _flag;

    protected override void Lay(BlockFigure f)
    {
        f.Body = f.Pivot("Body", null, Vector3.zero);
        _post = f.Pivot("Post", f.Body, Vector3.zero);
        f.Torso = f.Pivot("Torso", _post, V(0f, 1.18f));
        f.LegL = f.Pivot("LegL", f.Body, V(0f, 1f)); f.LegR = f.Pivot("LegR", f.Body, V(0f, 1f));
        f.ArmL = f.Pivot("ArmL", f.Body, Vector3.zero); f.ArmR = f.Pivot("ArmR", f.Body, Vector3.zero);
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.zero);
        f.Head = f.Pivot("Head", f.Torso, Vector3.zero);
        B(f, _post, -0.42f, 0.66f, 0f, 0.1f, 1.32f, 0.1f, Post);
        B(f, _post, -0.1f, 1.25f, 0f, 0.82f, 0.09f, 0.09f, Post);
        B(f, _post, -0.29f, 1.09f, 0f, 0.07f, 0.34f, 0.06f, Post, rz: -45f);
        B(f, _post, -0.42f, 0.04f, 0f, 0.34f, 0.08f, 0.34f, Post);
        _flag = f.Pivot("Flag", _post, V(-0.42f, 1.36f, 0f));
        B(f, _flag, 0f, 0.09f, 0f, 0.045f, 0.24f, 0.045f, Post);
        B(f, _flag, -0.17f, 0.12f, 0f, 0.3f, 0.17f, 0.025f, Cloth);

        _nest = f.Pivot("Nest", f.Torso, V(0.06f, 0f));
        B(f, _nest, 0f, 0f, 0f, 0.05f, 0.14f, 0.05f, Post);
        (float y, float w, float h)[] rings = { (-0.1f, 0.34f, 0.12f), (-0.215f, 0.52f, 0.14f), (-0.35f, 0.64f, 0.15f), (-0.495f, 0.67f, 0.16f), (-0.64f, 0.58f, 0.15f), (-0.77f, 0.4f, 0.13f) };
        for (int i = 0; i < rings.Length; i++) B(f, _nest, 0f, rings[i].y, 0f, rings[i].w, rings[i].h, rings[i].w * 0.95f, i % 2 == 0 ? Gold : Deep);
        B(f, _nest, 0f, -0.49f, 0.32f, 0.2f, 0.19f, 0.03f, Honey);
        B(f, _nest, 0f, -0.49f, 0.33f, 0.14f, 0.13f, 0.03f, Hole);
        B(f, _nest, 0.17f, -0.68f, 0.28f, 0.07f, 0.17f, 0.04f, Honey);
        B(f, _nest, -0.14f, -0.72f, 0.22f, 0.06f, 0.14f, 0.07f, Honey);
        for (int i = 0; i < 3; i++)
        {
            _bees[i] = f.Pivot("Bee" + i, f.Body, Vector3.zero);
            _wings[i] = Bee.Boxes(_bees[i], (on, at) => f.Pivot("Wing", on, at), (on, at, size, c) => f.Box(on, at, size, c), false);
            _bees[i].localScale = Vector3.one * 0.15f;
        }

        var keys = new List<K> { Rest };
        var events = new List<(float, Action)>();
        for (int i = 0; i < 3; i++)
        {
            float t = 0.35f + i * 0.45f;
            keys.Add(Rest with { T = t, A = 1f });
            keys.Add(Rest with { T = t + 0.08f, A = -0.7f, Snap = true });
            keys.Add(Rest with { T = t + 0.25f });
            int n = i;
            events.Add((t + 0.05f, () => Bee.Loose.Go(_nest.TransformPoint(V(0f, -0.49f, 0.4f)), Target, 0.2f, n * 2.1f, () => Strike())));
        }
        Define("Release", keys.ToArray(), events.ToArray());
        Define("Break", new[] { Rest, Rest with { T = 0.4f }, Rest with { T = 0.52f, A = 1.6f }, Rest with { T = 0.56f, B = 1f }, Rest with { T = 1.1f, B = 1f, Yaw = 0f } },
            (0.54f, () =>
            {
                Vector3 at = _nest.TransformPoint(V(0f, -0.45f, 0f));
                BossFx.Burst(at, 16, 0.17f, Gold, 1.6f, 0.75f, 6f);
                BossFx.Burst(at, 10, 0.14f, Deep, 1.4f, 0.7f, 6f);
                BossFx.Burst(at, 12, 0.08f, Honey, 1.9f, 0.6f, 7f);
            }));
    }

    protected override void Also(K now)
    {
        bool broken = now.B > 0.5f;
        float t = Time.time;
        _nest.gameObject.SetActive(!broken);
        _nest.localScale = V(1f + 0.13f * now.A, 1f - 0.05f * now.A, 1f + 0.13f * now.A);
        float jolt = Mathf.Sin(t * 60f) * 2.5f * Mathf.Clamp01(Mathf.Abs(now.A));
        F.Torso.localRotation = Quaternion.Euler(Beat(1.9f) * 2f, 0f, Beat(1.4f) * 3f + jolt);
        F.Torso.localPosition = V(0f, 1.18f);
        _post.localRotation = Quaternion.Euler(0f, 0f, broken ? 9f * Mathf.Exp(-3f * (Age - 0.56f)) * Mathf.Cos((Age - 0.56f) * 16f) + 6f : 0f);
        _flag.localRotation = Quaternion.Euler(0f, Beat(4f) * 16f, 0f);
        for (int i = 0; i < 3; i++)
        {
            float a = t * (1.7f + i * 0.25f) * (broken ? 1.9f : 1f) + i * 2.1f, wide = 0.5f + 0.06f * i;
            _bees[i].localPosition = V(0.06f + Mathf.Cos(a) * wide, 0.7f + i * 0.13f + 0.06f * Mathf.Sin(a * 2.7f), Mathf.Sin(a) * wide);
            _bees[i].localRotation = Quaternion.LookRotation(V(-Mathf.Sin(a), 0.2f * Mathf.Cos(a * 2.7f), Mathf.Cos(a)));
            Bee.Flap(_wings[i], i);
        }
    }
}

// All shell. Hurt badly he draws in head and legs, and there is nothing left to hit.
sealed class Turtle : Beast
{
    static readonly Color Skin = new Color(0.21f, 0.48f, 0.027f), SkinDark = new Color(0.078f, 0.25f, 0.016f), Shell = new Color(0.21f, 0.06f, 0.014f);
    static readonly Color Plate = new Color(0.43f, 0.14f, 0.025f), Rim = new Color(0.85f, 0.46f, 0.068f);

    protected override void Lay(BlockFigure f)
    {
        Quad(f, 0.2f, 0.33f, 0.31f, -0.31f, V(0.21f, 0f, 0.22f), Skin, SkinDark);
        var t = f.Torso;
        B(f, t, 0f, 0.05f, 0f, 0.88f, 0.13f, 1.02f, Rim);
        B(f, t, 0f, 0.2f, 0f, 0.82f, 0.22f, 0.95f, Shell);
        B(f, t, 0f, 0.38f, 0f, 0.66f, 0.18f, 0.78f, Shell);
        B(f, t, 0f, 0.5f, 0f, 0.44f, 0.1f, 0.54f, Shell);
        B(f, t, 0f, 0.55f, 0f, 0.24f, 0.045f, 0.32f, Plate);
        foreach (int s in Sides)
        {
            B(f, t, s * 0.325f, 0.4f, 0f, 0.05f, 0.1f, 0.3f, Plate);
            foreach (float z in new[] { -0.28f, 0f, 0.28f }) B(f, t, s * 0.405f, 0.2f, z, 0.05f, 0.13f, 0.2f, Plate);
            B(f, t, s * 0.2f, 0.2f, 0.47f, 0.24f, 0.13f, 0.05f, Plate);
            B(f, t, s * 0.2f, 0.2f, -0.47f, 0.24f, 0.13f, 0.05f, Plate);
        }
        f.Tail = f.Pivot("Tail", t, V(0f, 0.02f, -0.48f));
        B(f, f.Tail, 0f, 0f, -0.08f, 0.1f, 0.08f, 0.2f, Skin);
        var head = f.Head = f.Pivot("Head", t, V(0f, 0.1f, 0.42f));
        B(f, head, 0f, 0.05f, 0.12f, 0.21f, 0.2f, 0.3f, Skin);
        B(f, head, 0f, 0.05f, 0.15f, 0.28f, 0.25f, 0.1f, Cloth);
        B(f, head, 0f, 0.13f, 0.38f, 0.34f, 0.3f, 0.32f, Skin);
        B(f, head, 0f, 0.05f, 0.55f, 0.2f, 0.12f, 0.06f, SkinDark);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.1f, 0.18f, 0.545f, 0.09f, 0.1f, 0.02f, Black);
            B(f, head, s * 0.1f, 0.235f, 0.552f, 0.13f, 0.04f, 0.04f, SkinDark, rz: -s * 8f);   // sleepy lids
        }
        LegSwing = 0.45f; Swing = 16f;
        Dies(-0.015f, 0.015f, 8f, 0.15f);
        K back = Rest with { Reach = V(0f, 0f, -0.16f), Torso = V(-5f) };
        K bite = Rest with { Reach = V(0f, 0.02f, 0.2f), Torso = V(5f), Head = V(8f), At = V(0f, 0f, 0.08f), Snap = true };
        Define("Bite", new[] { Rest, back with { T = 0.45f }, bite with { T = 0.54f }, bite with { T = 0.7f }, Rest with { T = 1.1f } }, (0.53f, () => Strike()));
        K inside = Rest with { Reach = V(0f, -0.03f, -0.63f), Low = 0.185f, Snap = true };
        K rocked = inside with { Torso = V(-7f, 0f, 6f), At = V(0f, 0.02f, -0.05f) };
        K peek = inside with { Reach = V(0f, 0f, -0.2f), Snap = false };
        Define("Tuck", new[]
        {
            Rest, Rest with { T = 0.3f, Head = V(-14f), Reach = V(0f, 0.03f, 0.03f) }, inside with { T = 0.46f },
            inside with { T = 0.9f }, rocked with { T = 0.96f }, inside with { T = 1.14f }, inside with { T = 1.35f }, rocked with { T = 1.41f, Torso = V(-6f, 0f, -7f) }, inside with { T = 1.6f },
            inside with { T = 2.1f }, peek with { T = 2.4f }, peek with { T = 2.6f, Head = V(0f, 22f) }, peek with { T = 2.85f, Head = V(0f, -22f) }, peek with { T = 3f }, Rest with { T = 3.5f },
        }, (0.46f, () => Dust(F.transform.position + V(0f, 0.04f, 0.2f), 6, 0.05f)), (0.92f, Glance), (1.37f, Glance));
    }

    void Glance() => BossFx.Burst(World(0f, 0.42f, 0.55f), 9, 0.05f, new Color(1f, 0.8f, 0.3f), 1.8f, 0.3f, 4f);
}

// Grey, heavy, one horn. Pawing the ground, then straight through everything; should he miss, he sees stars.
sealed class Rhino : Beast
{
    static readonly Color Hide = new Color(0.3f, 0.32f, 0.37f), HideDark = new Color(0.17f, 0.18f, 0.22f), Horn = new Color(0.93f, 0.85f, 0.66f), Star = new Color(1f, 0.75f, 0.08f);
    public const float Dash = 3.6f;   // how far it charges, in units
    const float Off = 0.55f, Stops = 0.95f;
    Transform _stars;
    float _trail;

    protected override void Lay(BlockFigure f)
    {
        Quad(f, 0.3f, 0.2f, 0.2f, -0.6f, V(0.2f, 0f, 0.22f), Hide, HideDark);   // two places long, one wide
        var t = f.Torso;
        B(f, t, 0f, 0.21f, -0.21f, 0.62f, 0.5f, 1.1f, Hide);
        B(f, t, 0f, 0.27f, 0.16f, 0.66f, 0.52f, 0.4f, Hide);
        B(f, t, 0f, 0.28f, -0.055f, 0.64f, 0.44f, 0.035f, HideDark);   // the folds of his hide
        B(f, t, 0f, 0.24f, -0.36f, 0.675f, 0.48f, 0.42f, Cloth);
        B(f, t, 0f, 0.05f, -0.36f, 0.69f, 0.04f, 0.43f, Brass);
        f.Tail = f.Pivot("Tail", t, V(0f, 0.32f, -0.75f), V(-50f));
        B(f, f.Tail, 0f, 0f, -0.1f, 0.05f, 0.05f, 0.22f, Hide);
        B(f, f.Tail, 0f, 0f, -0.23f, 0.08f, 0.08f, 0.08f, HideDark);
        var head = f.Head = f.Pivot("Head", t, V(0f, 0.27f, 0.33f));
        B(f, head, 0f, -0.01f, 0.17f, 0.44f, 0.4f, 0.4f, Hide);
        B(f, head, 0f, -0.075f, 0.43f, 0.36f, 0.27f, 0.24f, Hide);
        B(f, head, 0f, -0.17f, 0.45f, 0.37f, 0.06f, 0.215f, HideDark);
        var horn = f.Pivot("Horn", head, V(0f, 0.05f, 0.47f), V(24f));
        B(f, horn, 0f, 0.07f, 0f, 0.17f, 0.16f, 0.17f, Horn);
        B(f, horn, 0f, 0.2f, 0.005f, 0.12f, 0.15f, 0.12f, Horn);
        B(f, horn, 0f, 0.32f, 0.01f, 0.065f, 0.13f, 0.065f, Horn);
        B(f, head, 0f, 0.22f, 0.25f, 0.11f, 0.12f, 0.11f, Horn, rx: 14f);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.215f, 0.06f, 0.27f, 0.03f, 0.07f, 0.075f, Black);
            B(f, head, s * 0.225f, 0.11f, 0.27f, 0.04f, 0.035f, 0.13f, HideDark, rx: 16f);
            B(f, head, s * 0.19f, 0.24f, 0.04f, 0.1f, 0.16f, 0.06f, Hide, rz: -s * 18f);
            B(f, head, s * 0.09f, -0.05f, 0.553f, 0.05f, 0.04f, 0.02f, Black);
        }
        _stars = f.Pivot("Stars", t, V(0f, 0.78f, 0.49f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 0f, 0.27f);
            foreach (float turn in new[] { 0f, 45f }) f.Box(_stars, at, V(0.12f, 0.12f, 0.03f + turn * 0.0002f), Star, V(0f, i * 120f, turn), shadow: false);
        }
        LegSwing = 0.6f; Swing = 24f;
        Dies(-0.04f, 0.02f, 8f);
        K low = Rest with { Head = V(30f), Torso = V(5f), At = V(0f, 0f, -0.08f) };
        K toss = Rest with { Head = V(-34f), Torso = V(-9f), At = V(0f, 0f, 0.16f), Snap = true };
        Define("Gore", new[] { Rest, low with { T = 0.4f }, low with { T = 0.48f, At = V(0f, 0f, 0.12f), Snap = true }, toss with { T = 0.58f }, toss with { T = 0.75f }, Rest with { T = 1.1f } }, (0.5f, () => Strike()));

        const float far = Dash / 0.82f;
        K ready = Rest with { Head = V(26f), Torso = V(6f), At = V(0f, 0f, -0.1f) };
        K run = ready with { Head = V(32f), A = 1f };
        K daze = Rest with { At = V(0f, 0f, far), B = 1f, Low = 0.05f };
        // Two short scrapes and it is gone: gathering speed all the way, then a long skid.
        Define("Charge", new[]
        {
            Rest, ready with { T = 0.12f, R = V(-42f) }, ready with { T = 0.21f, R = V(36f), Snap = true }, ready with { T = 0.31f, R = V(-42f) }, ready with { T = 0.4f, R = V(36f), Snap = true },
            ready with { T = Off, At = V(0f, 0f, -0.25f), Low = 0.05f }, run with { T = Stops, At = V(0f, 0f, far * 0.9f), Snap = true },
            Rest with { T = 1.25f, At = V(0f, 0f, far), Head = V(-24f), Torso = V(-9f), LegL = -30f, LegR = -30f, R = V(-30f), L = V(-30f) },
            daze with { T = 1.5f }, daze with { T = 2.9f }, Rest with { T = 3.2f, At = V(0f, 0f, far) },
        }, (0.18f, Scrape), (0.37f, Scrape), (Off + 0.02f, () => Dust(World(0f, 0.05f, -0.6f), 16, 0.12f)),
           (0.84f, () => { Strike(); BossFx.Burst(Target + V(0f, 0.3f), 14, 0.1f, White, 3f, 0.35f, 4f); }), (1.02f, () => Dust(World(0f, 0.05f, 0.3f), 16, 0.12f)));
    }

    void Scrape() => Dust(World(0.2f, 0.05f, 0.1f), 6, 0.08f);

    protected override void Also(K now)
    {
        base.Also(now);
        _stars.gameObject.SetActive(now.B > 0.5f);
        _stars.localRotation = Quaternion.Euler(0f, Time.time * 260f, 0f);
        if (now.B > 0f)
        {
            F.Head.localRotation *= Quaternion.Euler(now.B * (10f + 9f * Beat(6f)), now.B * 12f * Beat(6f, 1.5f), now.B * 9f * Beat(6f, 0.8f));
            F.Torso.localRotation *= Quaternion.Euler(0f, 0f, now.B * 3.5f * Beat(5f));
        }
        if (now.A <= 0.02f) { _trail = 0f; return; }
        // Dust in its wake, and the air drawn into lines beside it.
        for (_trail += Time.deltaTime; _trail > 0.022f; _trail -= 0.022f)
        {
            Dust(World(UnityEngine.Random.Range(-0.25f, 0.25f), 0.05f, -0.7f), 3, 0.11f);
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            BossFx.Bit(World(side * UnityEngine.Random.Range(0.36f, 0.5f), UnityEngine.Random.Range(0.15f, 0.75f), -0.7f), V(0.02f, 0.02f, 0.6f), White, Vector3.zero, 0.2f);
        }
        float g = Beat(34f) * 46f * now.A;   // a gallop: front pair against hind pair
        F.ArmL.localRotation = Quaternion.Euler(g, 0f, 0f);
        F.ArmR.localRotation = Quaternion.Euler(g * 0.8f + 8f, 0f, 0f);
        F.LegL.localRotation = Quaternion.Euler(-g, 0f, 0f);
        F.LegR.localRotation = Quaternion.Euler(-g * 0.8f - 8f, 0f, 0f);
        F.Body.localPosition += V(0f, 0.05f * Mathf.Abs(Beat(34f)) * now.A);
    }
}

// All mouth. It goes in short even hops; its great tongue swallows whole whoever has little life left.
sealed class Frog : Beast
{
    static readonly Color Skin = new Color(0.1f, 0.52f, 0.06f), Spot = new Color(0.03f, 0.26f, 0.03f), Belly = new Color(0.88f, 0.86f, 0.48f);
    Transform _jaw, _tongue, _tip, _belly;
    BlockFigure _prey;
    Vector3 _preyAt;

    protected override void Lay(BlockFigure f)
    {
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, V(0f, 0.2f));
        f.LegL = f.Pivot("LegL", f.Body, V(-0.34f, 0.2f, -0.12f)); f.LegR = f.Pivot("LegR", f.Body, V(0.34f, 0.2f, -0.12f));
        foreach (int s in Sides)
        {
            var leg = s < 0 ? f.LegL : f.LegR;
            B(f, leg, s * 0.03f, 0f, 0f, 0.21f, 0.28f, 0.42f, Skin);
            B(f, leg, s * 0.06f, -0.17f, 0.12f, 0.28f, 0.06f, 0.44f, Spot);
        }
        _belly = f.Pivot("Belly", f.Torso, V(0f, 0.12f));
        B(f, _belly, 0f, 0f, -0.05f, 0.56f, 0.4f, 0.56f, Skin);
        B(f, _belly, 0f, -0.03f, 0.06f, 0.46f, 0.32f, 0.42f, Belly);
        f.ArmL = f.Pivot("ArmL", f.Torso, V(-0.26f, 0.08f, 0.22f)); f.ArmR = f.Pivot("ArmR", f.Torso, V(0.26f, 0.08f, 0.22f));
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -0.11f, 0f, 0.12f, 0.24f, 0.13f, Skin);
            B(f, arm, 0f, -0.25f, 0.04f, 0.2f, 0.055f, 0.2f, Spot);
        }
        f.Grip = f.Pivot("Grip", f.ArmR, V(0f, -0.24f));
        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, 0.32f, 0.04f));
        B(f, head, 0f, 0.13f, 0f, 0.74f, 0.2f, 0.62f, Skin);
        B(f, head, 0f, 0.035f, -0.01f, 0.66f, 0.03f, 0.56f, Mouth);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.22f, 0.27f, 0.06f, 0.23f, 0.22f, 0.24f, Skin);
            B(f, head, s * 0.225f, 0.285f, 0.18f, 0.17f, 0.16f, 0.03f, White);
            B(f, head, s * 0.215f, 0.28f, 0.196f, 0.075f, 0.12f, 0.02f, Black);
            B(f, head, s * 0.06f, 0.18f, 0.312f, 0.035f, 0.025f, 0.012f, Spot);
        }
        B(f, head, 0.08f, 0.235f, -0.2f, 0.18f, 0.02f, 0.14f, Spot);
        B(f, head, -0.2f, 0.235f, -0.16f, 0.13f, 0.02f, 0.13f, Spot);
        _jaw = f.Pivot("Jaw", head, V(0f, 0.03f, -0.26f));
        B(f, _jaw, 0f, -0.045f, 0.265f, 0.72f, 0.075f, 0.59f, Belly);
        B(f, _jaw, 0f, -0.115f, 0.28f, 0.44f, 0.08f, 0.5f, Cloth);
        _tongue = f.Pivot("Tongue", head, V(0f, 0.04f, 0.2f));
        B(f, _tongue, 0f, 0f, 0.5f, 0.12f, 0.045f, 1f, Tongue);
        _tip = f.Pivot("Tip", head, V(0f, 0.04f, 0.2f));
        B(f, _tip, 0f, 0f, 0f, 0.2f, 0.1f, 0.18f, Tongue);

        Swing = 0f;
        Dies(-0.08f, 0.06f, 10f);
        // A: how far the tongue is out, in body heights; B: how full the belly.
        Define("Lick", new[]
        {
            Rest, Rest with { T = 0.35f, Torso = V(-8f), Low = 0.04f }, Rest with { T = 0.45f, A = 2.1f, Torso = V(6f), Snap = true },
            Rest with { T = 0.52f, A = 2.1f, Torso = V(6f) }, Rest with { T = 0.66f, A = 0f }, Rest with { T = 1f },
        }, (0.45f, () => Strike()));
        // The great tongue: a breath, out, and back, alone or with whoever was too weak to hold on. Gulped, that one swells it
        // up for a blink and is life for it.
        const float reach = 2f / 0.52f;
        K breath = Rest with { T = 0.27f, Torso = V(-15f), Low = 0.05f, At = V(0f, 0f, -0.06f), B = 0.4f };
        K lash = Rest with { A = reach, Torso = V(9f), At = V(0f, 0f, 0.06f), Snap = true };
        Define("Lash", new[] { Rest, breath, lash with { T = Hits }, lash with { T = Back }, Rest with { T = 0.58f }, Rest with { T = 0.7f } }, (Hits, Hit));
        Define("Gulp", new[]
        {
            Rest, breath, lash with { T = Hits }, lash with { T = Back }, Rest with { T = In, Torso = V(-10f), Snap = true },
            Rest with { T = In + 0.08f, B = 1.25f, Torso = V(-6f), Low = 0.02f }, Rest with { T = In + 0.26f }, Rest with { T = In + 0.36f },
        }, (Hits, Hit), (In + 0.06f, () => HitSpark.Healed(F.transform.position, Tall)));
    }

    const float Hits = 0.36f, Back = 0.41f, In = 0.54f;   // of the great tongue: on its foe, starting back, home

    // Somebody to lash, with this share of its life left: only for show.
    public void Bait(float life)
    {
        _prey = Foil(_preyAt = V(0f, 0f, 2.17f));
        var spot = _prey.transform.parent;
        BlockFigure.Cube(spot, V(0f, 0.6f), V(0.44f, 0.07f, 0.03f), Black, default, false);
        _life = new GameObject("Life").transform;
        _life.SetParent(spot, false);
        _life.localPosition = V(0.2f, 0.6f, 0f);
        BlockFigure.Cube(_life, V(-0.2f, 0f), V(0.4f, 0.04f, 0.045f), new Color(0.85f, 0.05f, 0.04f), default, false);
        Life(life);
    }

    void Life(float share) { _left = share; _life.localScale = V(share, 1f, 1f); }

    Transform _life;
    float _left;

    void Hit()
    {
        _prey.Flash();
        BossFx.Burst(_prey.transform.position + V(0f, 0.25f), 10, 0.07f, White, 2f, 0.3f, 3f);
        if (Playing("Lash")) Life(_left - 0.3f);
    }

    // Squat, spring, land. Its feet stay put while it squats: all the ground is covered in the air.
    void Hop()
    {
        const float Period = 0.5f, Leaves = 0.32f, Lands = 0.86f;
        float p = Mathf.Repeat(Time.time / Period, 1f);
        float k = Mathf.Clamp01((p - Leaves) / (Lands - Leaves)), up = 4f * k * (1f - k);
        float squat = p < Leaves ? Mathf.Sin(p / Leaves * Mathf.PI) : p > Lands ? 0.6f * Mathf.Sin((p - Lands) / (1f - Lands) * Mathf.PI) : 0f;
        float low = 0.09f * squat, stretch = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.6f);
        F.Body.localPosition = V(0f, 0.3f * up, F.Moving.magnitude * Period / Tall * (k - p + 0.09f));
        F.Torso.localRotation = Quaternion.Euler(9f * squat + (k > 0f && k < 1f ? Mathf.Lerp(-20f, 14f, k) : 0f), 0f, 0f);
        F.Torso.localPosition = V(0f, Hip - low);
        foreach (var leg in new[] { F.LegL, F.LegR })
        {
            leg.localRotation = Quaternion.Euler(62f * stretch, 0f, 0f);
            leg.localScale = V(1f, 1f - low / Hip, 1f);
            leg.localPosition = V(leg.localPosition.x, Hip - low, leg.localPosition.z);
        }
        F.ArmL.localRotation = F.ArmR.localRotation = Quaternion.Euler(-52f * Mathf.Sin(k * Mathf.PI), 0f, 0f);
    }

    protected override void Also(K now)
    {
        base.Also(now);
        if (Dying)
        {
            float k = Mathf.Clamp01((Age - 0.1f) / 0.32f);
            k *= k;
            foreach (int s in Sides)
            {
                var leg = s < 0 ? F.LegL : F.LegR;
                leg.localRotation = Quaternion.Euler(0f, -s * 38f * k, 0f);
                leg.localPosition = V(s * (0.34f + 0.07f * k), leg.localPosition.y, -0.12f - 0.12f * k);
                var arm = s < 0 ? F.ArmL : F.ArmR;
                arm.localRotation = Quaternion.Euler(0f, s * 35f * k, 0f) * Quaternion.Euler(-84f * k, 0f, 0f);
                arm.localPosition = V(s * 0.26f, 0.08f - 0.07f * k, 0.22f);
            }
        }
        if (Walking > 0f) Hop();
        float open = Mathf.Clamp01(now.A * 1.5f);
        bool great = Playing("Gulp") || Playing("Lash");
        if (great && now.A > 0.03f || Playing("Gulp") && Age > Hits && Age < In + 0.03f) open = 1.6f;
        _jaw.localRotation = Quaternion.Euler(24f * open, 0f, 0f);
        F.Head.localRotation *= Quaternion.Euler(-14f * open, 0f, 0f);
        bool lick = now.A > 0.03f;
        _tongue.gameObject.SetActive(lick);
        _tip.gameObject.SetActive(lick);
        // Level, whichever way the head tips.
        Quaternion level = Quaternion.Euler(-Mathf.DeltaAngle(0f, (F.Torso.localRotation * F.Head.localRotation).eulerAngles.x) + (great ? 2.5f : 5f), 0f, 0f);
        _tongue.localRotation = _tip.localRotation = level;
        _tongue.localScale = V(great ? 3.2f : 1f, great ? 3.4f : 1f, Mathf.Max(0.01f, now.A));
        _tip.localScale = Vector3.one * (great ? 2.7f : 1f);
        _tip.localPosition = _tongue.localPosition + level * V(0f, 0f, now.A);
        float churn = now.B > 0.5f ? 0.05f * Beat(17f) : 0f;
        _belly.localScale = V(1f + (0.55f + churn) * now.B, 1f + (0.12f - churn) * now.B, 1f + (0.42f + churn) * now.B);
        if (_prey == null || Age < Hits) return;
        var spot = _prey.transform.parent;
        if (Playing("Lash"))   // knocked back a step
        {
            float k = Mathf.Clamp01((Age - Hits) / 0.25f);
            spot.position = _preyAt + V(0f, 0.28f * k * (1f - k), 0.18f * k);
        }
        else if (Age >= Back)   // stuck to the tongue
        {
            float k = Mathf.Clamp01((Age - Back) / (In - Back));
            spot.position = V(0f, 0.17f * k, Mathf.Lerp(_preyAt.z, 0.12f, k * k));
            spot.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k * k);
            if (k >= 1f) spot.gameObject.SetActive(false);
        }
    }
}

// A ball of quills with a shy face. Whoever hits him close is pricked; his skill throws them all round.
sealed class Hedgehog : Beast
{
    static readonly Color Fur = new Color(0.17f, 0.08f, 0.035f), Face = new Color(0.9f, 0.66f, 0.38f), Quill = new Color(0.08f, 0.035f, 0.02f), Tip = new Color(0.97f, 0.88f, 0.66f);
    readonly Transform[] _rows = new Transform[5];

    protected override void Lay(BlockFigure f)
    {
        Quad(f, 0.13f, 0.2f, 0.2f, -0.24f, V(0.13f, 0f, 0.14f), Face, Face);
        var t = f.Torso;
        B(f, t, 0f, 0.17f, -0.05f, 0.6f, 0.36f, 0.74f, Fur);
        B(f, t, 0f, 0.37f, -0.07f, 0.44f, 0.08f, 0.54f, Fur);
        B(f, t, 0f, 0.1f, 0.03f, 0.57f, 0.27f, 0.63f, Face);
        var head = f.Head = f.Pivot("Head", t, V(0f, 0.12f, 0.33f));
        B(f, head, 0f, 0.03f, 0.05f, 0.42f, 0.32f, 0.22f, Face);
        B(f, head, 0f, -0.03f, 0.21f, 0.2f, 0.16f, 0.16f, Face);
        B(f, head, 0f, 0.02f, 0.31f, 0.1f, 0.09f, 0.07f, Black);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.13f, 0.07f, 0.165f, 0.075f, 0.09f, 0.02f, Black);
            B(f, head, s * 0.115f, 0.095f, 0.174f, 0.025f, 0.025f, 0.014f, Shine);
            B(f, head, s * 0.19f, 0.2f, 0.06f, 0.11f, 0.1f, 0.05f, Fur);
        }
        B(f, head, 0f, 0.143f, 0.05f, 0.44f, 0.065f, 0.245f, Cloth);
        for (int r = 0; r < _rows.Length; r++)
        {
            float z = 0.24f - r * 0.145f;
            _rows[r] = f.Pivot("Quills" + r, t, V(0f, 0.17f, z));
            int count = r % 2 == 0 ? 7 : 6;
            for (int i = 0; i < count; i++)
            {
                float turn = (i - (count - 1) * 0.5f) * (r % 2 == 0 ? 31f : 34f);
                var way = Quaternion.Euler(0f, 0f, turn);
                Vector3 at(float up) => Vector3.Scale(way * V(0f, up), V(1.2f, 1f, 1f));
                f.Box(_rows[r], at(0.3f), V(0.062f, 0.24f, 0.062f), Quill, V(0f, 0f, turn));
                f.Box(_rows[r], at(0.44f), V(0.036f, 0.12f, 0.036f), Tip, V(0f, 0f, turn));
            }
        }
        LegSwing = 0.6f; Swing = 24f;
        Dies(-0.015f, -0.02f, 7f);
        // A: how far the quills stand up; B: gone, thrown.
        K curl = Rest with { Torso = V(38f), Reach = V(0f, -0.02f, -0.12f), At = V(0f, 0.02f, -0.1f), A = 0.5f };
        K ram = Rest with { Torso = V(64f), Reach = V(0f, -0.02f, -0.14f), At = V(0f, 0.16f, 0.34f), A = 1f, Snap = true };
        Define("Ram", new[] { Rest, curl with { T = 0.32f }, ram with { T = 0.43f }, ram with { T = 0.52f }, Rest with { T = 0.9f } }, (0.42f, () => Strike()));
        K flare = Rest with { A = 1f, Low = 0.05f, Torso = V(8f), Reach = V(0f, -0.02f, -0.08f) };
        Define("Shoot", new[]
        {
            Rest, flare with { T = 0.35f }, flare with { T = 0.8f, A = 1.15f }, flare with { T = 0.86f, B = 1f, At = V(0f, 0.1f), Snap = true },
            Rest with { T = 1.05f, B = 1f }, Rest with { T = 1.45f, B = 1f }, Rest with { T = 1.9f }, Rest with { T = 2.2f },
        }, (0.83f, Volley));
        Define("Prick", new[] { Rest, Rest with { T = 0.3f }, flare with { T = 0.38f, A = 1.25f, At = V(0f, 0.04f, -0.05f), Snap = true }, flare with { T = 0.8f }, Rest with { T = 1.2f } },
            (0.32f, () => F.Flash()), (0.38f, () => { for (int i = -2; i <= 2; i++) Dart(i * 14f, 0.28f); Strike(); }));
    }

    void Dart(float yaw, float life)
    {
        Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        BossFx.Bit(World(0f, 0.36f, 0f) + way * (0.3f * Tall), V(0.028f, 0.028f, 0.17f), Tip, way * 3.6f, life, 0f, 0f, 0f, Quaternion.LookRotation(way));
    }

    void Volley()
    {
        for (int i = 0; i < 20; i++) Dart(i * 18f, 0.42f);
        Strike();
    }

    protected override void Also(K now)
    {
        base.Also(now);
        float shake = now.A > 0.9f ? 3f * Beat(70f) : 0f;
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].localRotation = Quaternion.Euler((-34f - i * 5f + (48f - i * 7f) * now.A) + shake, 0f, 0f);
            float size = Mathf.Lerp(1f + 0.16f * now.A, 0.45f, now.B);
            _rows[i].localScale = Vector3.one * size;
        }
    }
}

// A woodcutter with one axe. It flies on well past whoever it was thrown at, through all in its way, and until he has
// walked over to it he has nothing to fight with.
sealed class Beaver : Beast
{
    static readonly Color Fur = new Color(0.33f, 0.14f, 0.05f), Pale = new Color(0.78f, 0.52f, 0.28f), Scale = new Color(0.1f, 0.055f, 0.045f), Ridge = new Color(0.2f, 0.115f, 0.085f);
    static readonly Color Tooth = new Color(1f, 0.95f, 0.8f), Wood = new Color(0.62f, 0.36f, 0.13f), Steel = new Color(0.4f, 0.45f, 0.52f), Edge = new Color(0.88f, 0.92f, 0.96f);
    static readonly Color Plank = new Color(0.45f, 0.26f, 0.11f), Sea = new Color(0.05f, 0.4f, 0.68f);
    const float Tile = 0.667f, Pace = 1.2f, Leaves = 0.62f, Flight = 5.5f, From = 0.35f, Stands = 0.05f;
    public const float Reach = 2f * Tile, Far = 5f * Tile;   // where the one he throws at stands; how far the axe goes
    const float Haft = 0.5f, Stuck = -35f;                   // paw to blade, in body heights; how the axe stands in the ground
    float _lands, _down, _there;                             // where it comes down, and when; when he is there, and has it
    readonly List<(BlockFigure foe, Vector3 at, float hit)> _foes = new List<(BlockFigure, Vector3, float)>();
    Transform _axe, _loose;
    float _walked;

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
        B(f, t, 0f, 0.11f, 0.13f, 0.34f, 0.21f, 0.14f, Pale);
        B(f, t, 0f, f.Neck - 0.045f, 0.02f, 0.53f, 0.12f, 0.42f, Cloth);
        B(f, t, 0f, f.Neck - 0.12f, 0.2f, 0.17f, 0.17f, 0.075f, Cloth, 45f);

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
        Rest = Rest with { R = V(-78f, 0f, 14f), HR = V(-194f, 0f, 30f), L = V(-6f, 0f, -14f) };   // up by his shoulder, clear of his head
        Stride = Rest with { Torso = V(4f) };
        Swing = 12f;
        Throws("Throw", Far);
        Throws("Rim", 2f);
    }

    void Throws(string name, float lands)
    {
        float down = Leaves + (lands - From) / Flight, off = down + Stands, there = off + Way(lands) / Pace;
        K back = Rest with { R = V(-196f, 0f, 8f), HR = V(-236f, 0f), L = V(-188f, 0f, -8f), Torso = V(-20f), Head = V(12f), LegL = -20f, LegR = 18f, At = V(0f, 0f, -0.05f) };
        K gone = Rest with { R = V(-58f, 0f, 4f), HR = V(-70f), L = V(-58f, 0f, -4f), Torso = V(34f), Head = V(-26f), LegL = -34f, LegR = 36f, At = V(0f, 0f, 0.1f), Snap = true };
        K empty = Rest with { R = V(-40f, 0f, 24f), HR = V(-60f), L = V(-40f, 0f, -24f), Torso = V(8f) };   // hurrying, paws out for it
        Define(name, new[]
        {
            Rest, back with { T = 0.36f }, back with { T = 0.5f }, gone with { T = Leaves + 0.03f }, gone with { T = down }, empty with { T = off },
            empty with { T = there - 0.02f }, Rest with { T = there + 0.14f }, Rest with { T = there + 0.5f },
        },
        (down, () => Dust(V(0f, 0.05f, lands), 12, 0.08f)), (there, () => Dust(V(0f, 0.05f, lands), 8, 0.07f)));
    }

    // How far he walks: to where the haft leans towards him.
    float Way(float lands) => lands - (Haft * Mathf.Sin(-Stuck * Mathf.Deg2Rad) + 0.27f) * Height;
    public const float Height = 0.6f;

    public void Range(float lands)
    {
        _lands = lands;
        _down = Leaves + (lands - From) / Flight;
        _there = _down + Stands + Way(lands) / Pace;
        _loose = new GameObject("Loose axe").transform;
        _loose.localScale = Vector3.one * Tall;
        Axe((c, s, col) => BlockFigure.Cube(_loose, c, s, col));
        _loose.gameObject.SetActive(false);
        foreach (var at in lands >= Far ? new[] { V(-0.36f, 0f, Reach), V(0.36f, 0f, 3.5f * Tile) } : new[] { V(-0.36f, 0f, Reach) })
            _foes.Add((Foil(at), at, Leaves + (at.z - From) / Flight));
        if (lands >= Far) return;
        // The deck ends here.
        var rim = new GameObject("Rim").transform;
        BlockFigure.Cube(rim, V(0f, 0.02f, lands + 0.16f), V(2.6f, 0.05f, 0.12f), Plank);
        BlockFigure.Cube(rim, V(0f, 0.004f, lands + 0.92f), V(2.6f, 0.012f, 1.4f), Sea, default, false);
    }

    protected override void Also(K now)
    {
        F.Tail.localRotation = Quaternion.Euler(-14f + 4f * Beat(3f), 0f, 0f);
        if (!Playing("Throw") && !Playing("Rim")) return;
        float off = _down + Stands;
        bool walks = Age > off && Age < _there;
        F.Moving = walks ? Vector3.forward * Pace : Vector3.zero;
        _walked = Mathf.Clamp(Age - off, 0f, _there - off) * Pace;
        F.Body.localPosition += V(0f, 0f, _walked / Tall);

        bool loose = Age >= Leaves && Age < _there;
        _axe.gameObject.SetActive(!loose);
        _loose.gameObject.SetActive(loose);
        if (loose)
        {
            // It turns about its blade, and comes down with the blade in the ground and the haft leaning back to him.
            float k = Mathf.Clamp01((Age - Leaves) / (_down - Leaves));
            float turns = _lands >= Far ? 720f : 360f;
            var turn = Quaternion.Euler(Mathf.Lerp(-150f - turns, Stuck, k), 0f, 0f);
            Vector3 blade = V(0f, Mathf.Lerp(0.42f, 0.05f, k * k) + 0.12f * Mathf.Sin(k * Mathf.PI), Mathf.Lerp(From, _lands, k));
            _loose.rotation = turn;
            _loose.position = blade - turn * V(0f, -Haft * Tall);
        }
        foreach (var (foe, at, hit) in _foes)
        {
            Tossed(foe, at, Age - hit, 0.1f, 0.22f, 0.4f, 0.9f);
            if (Age < hit || Age - Time.deltaTime >= hit) continue;
            foe.Flash();
            HitSpark.Heavy(at + V(0f, 0.28f));
        }
    }
}

// Black, one white stripe, and a tail bigger than the rest of him: turn it on somebody and nobody fights well for a while.
sealed class Skunk : Beast
{
    static readonly Color Fur = new Color(0.03f, 0.028f, 0.045f), Stripe = new Color(0.95f, 0.94f, 0.92f), Pink = new Color(0.9f, 0.4f, 0.42f);
    static readonly Color Reek = new Color(0.5f, 0.68f, 0.06f), ReekDark = new Color(0.3f, 0.48f, 0.04f);
    readonly Transform[] _tail = new Transform[4];
    float _puff;

    protected override void Lay(BlockFigure f)
    {
        Quad(f, 0.18f, 0.13f, 0.18f, -0.2f, V(0.13f, 0f, 0.14f), Fur, Fur);
        var t = f.Torso;
        B(f, t, 0f, 0.13f, -0.02f, 0.4f, 0.32f, 0.6f, Fur);
        B(f, t, 0f, 0.285f, -0.03f, 0.17f, 0.03f, 0.6f, Stripe);
        var head = f.Head = f.Pivot("Head", t, V(0f, 0.2f, 0.27f));
        B(f, head, 0f, 0.1f, 0.07f, 0.44f, 0.36f, 0.36f, Fur);
        B(f, head, 0f, 0.285f, 0.05f, 0.14f, 0.03f, 0.34f, Stripe);
        B(f, head, 0f, 0.2f, 0.25f, 0.12f, 0.19f, 0.022f, Stripe);
        B(f, head, 0f, 0.02f, 0.29f, 0.2f, 0.13f, 0.12f, Stripe);
        B(f, head, 0f, 0.07f, 0.355f, 0.085f, 0.055f, 0.03f, Pink);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.135f, 0.12f, 0.253f, 0.085f, 0.1f, 0.02f, White);
            B(f, head, s * 0.125f, 0.115f, 0.262f, 0.042f, 0.07f, 0.02f, Black);
            B(f, head, s * 0.17f, 0.3f, 0.04f, 0.12f, 0.1f, 0.08f, Fur);
        }
        B(f, t, 0f, 0.17f, 0.24f, 0.47f, 0.36f, 0.09f, Cloth);
        Transform on = t;
        (float w, float l)[] parts = { (0.2f, 0.2f), (0.36f, 0.26f), (0.44f, 0.28f), (0.32f, 0.2f) };
        for (int i = 0; i < 4; i++)
        {
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.2f, -0.28f) : V(0f, 0f, -parts[i - 1].l * 0.85f));
            B(f, on, 0f, 0f, -parts[i].l * 0.5f, parts[i].w, parts[i].w * 0.62f, parts[i].l, Fur);
            B(f, on, 0f, parts[i].w * 0.31f, -parts[i].l * 0.5f, parts[i].w * 0.42f, 0.04f, parts[i].l * 1.05f, Stripe);
        }
        LegSwing = 0.7f; Swing = 26f;
        Dies(-0.03f, 0.06f, 13f);
        K back = Rest with { R = V(-70f), Torso = V(-16f), At = V(0f, 0.02f, -0.04f), Head = V(10f) };
        K slap = Rest with { R = V(-20f), Torso = V(8f), At = V(0f, 0f, 0.14f), Snap = true };
        Define("Slap", new[] { Rest, back with { T = 0.35f }, slap with { T = 0.45f }, slap with { T = 0.6f }, Rest with { T = 0.9f } }, (0.44f, () => Strike()));
        // A: the tail up and shaking.
        K aim = Rest with { Yaw = 180f, Torso = V(18f), A = 1f, Head = V(-20f, 38f) };
        Define("Reek", new[]
        {
            Rest, Rest with { T = 0.35f, Yaw = 180f, At = V(0f, 0.1f) }, aim with { T = 0.6f }, aim with { T = 0.95f },
            aim with { T = 1.05f, At = V(0f, 0.04f, -0.06f), Torso = V(28f), B = 1f }, aim with { T = 1.75f, At = V(0f, 0.04f, -0.06f), Torso = V(28f), B = 1f },
            aim with { T = 2f }, Rest with { T = 2.5f, Yaw = 360f }, Rest with { T = 2.6f, Yaw = 360f },
        }, (1.4f, () => Strike()), (2.2f, () => Strike()));
    }

    protected override void Also(K now)
    {
        base.Also(now);
        float[] rest = { 50f, 34f, 22f, -26f }, up = { 66f, 16f, 8f, -8f };
        for (int i = 0; i < 4; i++)
            _tail[i].localRotation = Quaternion.Euler(Mathf.Lerp(rest[i] - Walking * (i == 0 ? 22f : 0f), up[i], now.A) + 3f * Beat(2.2f, i * 0.7f), 0f, 5f * Beat(1.7f, i * 0.6f) + now.A * 5f * Beat(48f));
        if (Dying)
        {
            float[] flat = { -14f, 6f, 8f, 0f };
            for (int i = 0; i < 4; i++) _tail[i].localRotation = Quaternion.Slerp(Quaternion.Euler(flat[i], 7f, 0f), _tail[i].localRotation, Alive);
        }
        if (now.B < 0.5f) { _puff = 0f; return; }
        _puff -= Time.deltaTime;
        if (_puff > 0f) return;
        _puff = 0.045f;
        Vector3 from = World(0f, 0.3f, -0.34f), to = Target + V(UnityEngine.Random.Range(-0.55f, 0.55f), UnityEngine.Random.Range(0.08f, 0.5f), UnityEngine.Random.Range(-0.5f, 0.5f));
        Cloud.Drift(from, to, UnityEngine.Random.Range(0.2f, 0.36f), UnityEngine.Random.value < 0.6f ? Reek : ReekDark);
    }

    // One lump of the stink: out to its place, where it hangs.
    sealed class Cloud : MonoBehaviour
    {
        Vector3 _from, _to;
        float _age, _size, _late;

        public static void Drift(Vector3 from, Vector3 to, float size, Color color)
        {
            var c = new GameObject("Cloud").AddComponent<Cloud>();
            c._from = from; c._to = to; c._size = size; c._late = UnityEngine.Random.value * 6f;
            c.transform.position = from;
            c.transform.localScale = Vector3.one * 0.01f;
            color.a = 0.6f;
            BlockFigure.Cube(c.transform, Vector3.zero, Vector3.one, color, default, false);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float k = 1f - Mathf.Exp(-4f * _age), gone = Mathf.Clamp01((_age - 1.7f) / 0.6f);
            transform.position = Vector3.Lerp(_from, _to, k) + V(0f, 0.03f * Mathf.Sin(_age * 2f + _late) + 0.15f * gone);
            transform.rotation = Quaternion.Euler(0f, _late * 60f + _age * 25f, 0f);
            transform.localScale = Vector3.one * (Mathf.Lerp(0.12f, _size, k) * (1f - gone));
            if (gone >= 1f) Destroy(gameObject);
        }
    }
}

// Curled tail, eyes that look two ways, and a tongue longer than he is; not there at all until it strikes.
sealed class Chameleon : Beast
{
    static readonly Color Skin = new Color(0.028f, 0.43f, 0.098f), Band = new Color(1f, 0.54f, 0.014f), Dark = new Color(0.014f, 0.19f, 0.091f), Lid = new Color(1f, 0.32f, 0.014f);
    readonly Transform[] _eyes = new Transform[2], _tail = new Transform[7];
    Transform _tongue, _tip, _jaw;

    protected override void Lay(BlockFigure f)
    {
        Quad(f, 0.24f, 0.17f, 0.2f, -0.2f, V(0.09f, 0f, 0.1f), Skin, Band);
        var t = f.Torso;
        B(f, t, 0f, 0.12f, -0.02f, 0.3f, 0.34f, 0.66f, Skin);
        B(f, t, 0f, 0.31f, -0.04f, 0.2f, 0.08f, 0.46f, Skin);
        foreach (float z in new[] { -0.22f, -0.02f }) B(f, t, 0f, 0.13f, z, 0.32f, 0.3f, 0.075f, Band);
        for (int i = 0; i < 4; i++) B(f, t, 0f, 0.37f, 0.12f - i * 0.115f, 0.045f, 0.09f, 0.06f, Dark, rx: 20f);
        B(f, t, 0f, 0.16f, 0.277f, 0.37f, 0.34f, 0.09f, Cloth);
        var head = f.Head = f.Pivot("Head", t, V(0f, 0.2f, 0.32f));
        B(f, head, 0f, 0.1f, 0.12f, 0.34f, 0.24f, 0.42f, Skin);
        B(f, head, 0f, 0.27f, -0.01f, 0.22f, 0.16f, 0.24f, Skin, rx: -24f);   // his crest, up and back
        B(f, head, 0f, 0.365f, -0.09f, 0.06f, 0.1f, 0.18f, Band, rx: -24f);
        B(f, head, 0f, 0.1f, 0.35f, 0.24f, 0.18f, 0.08f, Skin);
        _jaw = f.Pivot("Jaw", head, V(0f, -0.02f, -0.06f));
        B(f, _jaw, 0f, -0.03f, 0.2f, 0.285f, 0.06f, 0.46f, Dark);
        for (int i = 0; i < 2; i++)
        {
            int s = i * 2 - 1;
            _eyes[i] = f.Pivot("Eye" + i, head, V(s * 0.18f, 0.16f, 0.17f), V(0f, s * 50f));
            B(f, _eyes[i], 0f, 0f, 0f, 0.18f, 0.18f, 0.16f, Lid);
            B(f, _eyes[i], 0f, 0f, 0.08f, 0.12f, 0.12f, 0.05f, White);
            B(f, _eyes[i], 0f, 0f, 0.1f, 0.055f, 0.055f, 0.03f, Black);
        }
        Transform on = t;
        for (int i = 0; i < _tail.Length; i++)
        {
            float w = 0.13f - i * 0.011f;
            on = _tail[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.12f, -0.32f) : V(0f, 0f, -0.17f + i * 0.012f));
            B(f, on, 0f, 0f, -0.08f + i * 0.006f, w, w, 0.19f - i * 0.012f, i % 2 == 0 ? Skin : Band);
        }
        _tongue = f.Pivot("Tongue", head, V(0f, 0f, 0.3f));
        B(f, _tongue, 0f, 0f, 0.5f, 0.07f, 0.04f, 1f, Tongue);
        _tip = f.Pivot("Tip", head, V(0f, 0f, 0.3f));
        B(f, _tip, 0f, 0f, 0f, 0.15f, 0.12f, 0.15f, Tongue);
        LegSwing = 0.55f; Swing = 20f;
        Dies(-0.05f, 0.07f, 11f);

        const float reach = 1.08f / 0.6f;
        K back = Rest with { Torso = V(-6f), At = V(0f, 0f, -0.12f) };
        K shot = Rest with { A = reach, Torso = V(5f), At = V(0f, 0f, 0.05f), Snap = true };
        Define("Shot", new[] { Rest, back with { T = 0.45f }, shot with { T = 0.55f }, shot with { T = 0.62f }, Rest with { T = 0.8f }, Rest with { T = 1.2f } }, (0.55f, () => Strike()));
        // Gone from sight where it stands, then the whip. B: how far gone.
        K low = Rest with { B = 1f, Low = 0.06f, Torso = V(-4f), At = V(0f, 0f, -0.1f) };
        K down = Rest with { Torso = V(13f), At = V(0f, 0f, 0.12f) };
        Define("Vanish", new[]
        {
            Rest, Rest with { T = 0.55f }, Rest with { T = Gone, B = 1f }, low with { T = 1.5f }, low with { T = Lashes - 0.12f, Torso = V(-16f), At = V(0f, 0f, -0.2f) },
            Rest with { T = Lashes + 0.07f, Torso = V(-20f), At = V(0f, 0.16f) }, down with { T = Lands, Snap = true }, down with { T = Lands + 0.16f },
            Rest with { T = Lands + 0.45f }, Rest with { T = 3.6f },
        }, (Lands, Slam));

        _whip = f.Pivot("Whip", head, V(0f, 0.01f, 0.28f));
        Transform joint = _whip;
        for (int i = 0; i < _links.Length; i++)
        {
            joint = _links[i] = f.Pivot("Link" + i, joint, Vector3.zero);
            float w = 0.13f - i * 0.009f;
            _flesh[i] = f.Pivot("Flesh" + i, joint, Vector3.zero);
            B(f, _flesh[i], 0f, 0f, 0.5f, w, w * 0.7f, 1f, Tongue);
        }
        _club = f.Pivot("Club", joint, Vector3.zero);
        B(f, _club, 0f, 0f, 0f, 0.27f, 0.21f, 0.27f, Tongue);
    }

    const float Gone = 1f, Lashes = 2.1f, Lands = 2.28f;   // out of sight, back in sight, on its foe
    static readonly Color Grass = new Color(0.36f, 0.62f, 0.2f), Angry = new Color(0.95f, 0.1f, 0.03f), Glare = new Color(1f, 0.75f, 0.05f);
    readonly Transform[] _links = new Transform[7], _flesh = new Transform[7];
    Transform _whip, _club, _wonder;
    BlockFigure _foe;
    Vector3 _foeAt;
    Renderer[] _parts;
    Material[] _own;
    float[] _along;   // of each part from the tail's end, 0, to the snout, 1

    // Somebody who has it in his sights: only for show.
    public void Bait()
    {
        _foe = Foil(_foeAt = V(0f, 0f, 1.5f));
        _wonder = new GameObject("Wonder").transform;
        _wonder.SetParent(_foe.transform.parent, false);
        _wonder.localPosition = V(0f, 0.56f);
        var ink = new Color(1f, 0.8f, 0.1f);   // a question mark
        foreach (var (x, y, w, h) in new[] { (-0.06f, 0.2f, 0.045f, 0.05f), (0f, 0.24f, 0.165f, 0.045f), (0.06f, 0.185f, 0.045f, 0.07f), (0.02f, 0.13f, 0.09f, 0.045f), (0f, 0.09f, 0.045f, 0.04f), (0f, 0.02f, 0.05f, 0.05f) })
            BlockFigure.Cube(_wonder, V(x, y), V(w, h, 0.045f), ink, default, false);
        _wonder.localScale = Vector3.one * 0.001f;
    }

    void Slam()
    {
        _foe.Flash();
        Vector3 at = _foeAt + V(0f, 0.14f);
        HitSpark.Heavy(at);
        BossFx.Burst(at, 14, 0.09f, White, 2.6f, 0.35f, 4f);
        Dust(_foeAt + V(0f, 0.04f), 14, 0.1f);
    }

    // The foe strikes a guard at nothing, looks one way and the other, then is beaten flat and springs up again.
    void Puzzle()
    {
        if (_foe == null) return;
        var spot = _foe.transform.parent;
        float lost = Age - Gone, hit = Age - Lands, yaw = 0f, up = 0f, flat = 0f, back = 0f;
        if (lost > 0f && hit < 0f)
        {
            up = 0.09f * Mathf.Sin(Mathf.Clamp01(lost / 0.2f) * Mathf.PI);
            float Turned(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((lost - from) / (to - from)));
            yaw = 62f * Turned(0.18f, 0.32f) - 124f * Turned(0.55f, 0.73f) + 62f * Turned(0.96f, 1.1f);
        }
        if (hit >= 0f)
        {
            flat = hit < 0.18f ? 1f : Mathf.Exp(-(hit - 0.18f) * 7f) * Mathf.Cos((hit - 0.18f) * 20f);
            float k = Mathf.Clamp01((hit - 0.18f) / 0.3f);
            up = 0.5f * k * (1f - k);
            back = 0.16f * k;
        }
        spot.position = _foeAt + V(0f, up, back);
        spot.rotation = Quaternion.Euler(0f, 180f + yaw, 0f);
        spot.localScale = V(1f + 0.4f * flat, 1f - 0.62f * flat, 1f + 0.4f * flat);
        float asks = Mathf.Clamp01((lost - 0.12f) / 0.12f) * (hit < 0f ? 1f : 0f);
        _wonder.gameObject.SetActive(asks > 0f);
        _wonder.localScale = Vector3.one * Mathf.Max(0.001f, asks);
        _wonder.rotation = Quaternion.Euler(0f, 180f, 0f);
    }

    // Its colours run from the tail to the snout: into the grass's before it goes, and out of a fury as it comes back.
    void Colours()
    {
        if (_parts == null)
        {
            _parts = F.GetComponentsInChildren<Renderer>(true);
            _own = new Material[_parts.Length];
            _along = new float[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
            {
                _own[i] = _parts[i].sharedMaterial;
                _along[i] = Mathf.Clamp01((F.Body.InverseTransformPoint(_parts[i].transform.position).z + 1f) / 1.8f);
            }
        }
        const int Shades = 5;
        for (int i = 0; i < _parts.Length; i++)
        {
            Color own = BlockFigure.ColorOf(_own[i]);
            if (own == White || own == Black || own == Tongue) continue;
            bool back = Age >= Lashes;
            float k = back ? 1f - Mathf.Clamp01((Age - Lands - 0.2f - 0.35f * _along[i]) / 0.25f) : Mathf.Clamp01((Age - 0.1f - 0.45f * _along[i]) / 0.2f);
            k = Mathf.Round(k * Shades) / Shades;
            Color to = !back ? Grass : own == Band || own == Lid ? Glare : Angry;
            _parts[i].sharedMaterial = k <= 0f ? _own[i] : BlockFigure.Material(Color.Lerp(own, to, k), false);
        }
    }

    // The tongue as a whip: thrown up and back, then brought down over its foe, each link behind the one before.
    void Whip()
    {
        float swing = Mathf.Clamp01((Age - Lashes) / (Lands - Lashes)), home = Mathf.Clamp01((Age - Lands - 0.12f) / 0.22f);
        bool shown = Playing("Vanish") && Age >= Lashes && home < 1f;
        _whip.gameObject.SetActive(shown);
        if (!shown) return;
        swing *= swing;
        float length = Mathf.Lerp(0.9f, 1.92f, swing) * (1f - home) / _links.Length;
        float tipped = Mathf.DeltaAngle(0f, (F.Torso.localRotation * F.Head.localRotation).eulerAngles.x);
        _whip.localRotation = Quaternion.Euler(-tipped + Mathf.Lerp(-105f, 4f, swing), 0f, 0f);
        for (int i = 0; i < _links.Length; i++)
        {
            _links[i].localPosition = i == 0 ? Vector3.zero : V(0f, 0f, length);
            _links[i].localRotation = Quaternion.Euler(i == 0 ? 0f : -24f * Mathf.Sin(Mathf.Sqrt(1f - swing) * Mathf.PI * 0.5f), 0f, 0f);
            _flesh[i].localScale = V(1f, 1f, Mathf.Max(0.01f, length));
        }
        _club.localPosition = V(0f, 0f, length);
    }

    protected override void Also(K now)
    {
        base.Also(now);
        float t = Time.time;
        for (int i = 0; i < 2; i++)   // each eye looks about for itself, jumping from one thing to the next
        {
            float n = Dying ? i * 17f : Mathf.Floor(t * 1.3f + i * 0.5f) + i * 17f;
            _eyes[i].localRotation = Quaternion.Euler(Mathf.Sin(n * 12.9f) * 24f, (i * 2 - 1) * (46f + Mathf.Sin(n * 7.3f) * 30f), 0f);
            if (Playing("Vanish") && Age > 1.4f && Age < Lands + 0.4f) _eyes[i].localRotation = Quaternion.Euler(0f, (i * 2 - 1) * 24f, 0f);   // both on its foe
        }
        for (int i = 0; i < _tail.Length; i++)
            _tail[i].localRotation = Quaternion.Euler((i == 0 ? 16f : 30f + i * 5f) + 4f * Beat(1.6f, i * 0.5f) * Alive - (i == 0 ? 34f : 4f) * (1f - Alive), 0f, 0f);
        bool lick = now.A > 0.03f;
        _tongue.gameObject.SetActive(lick);
        _tip.gameObject.SetActive(lick);
        _jaw.localRotation = Quaternion.Euler(20f * Mathf.Clamp01(now.A * 2f), 0f, 0f);
        _tongue.localScale = V(1f, 1f, Mathf.Max(0.01f, now.A));
        _tip.localPosition = V(0f, 0f, 0.3f + now.A);
        Whip();
        if (!Playing("Vanish")) return;
        _jaw.localRotation = Quaternion.Euler(_whip.gameObject.activeSelf ? 34f : 0f, 0f, 0f);
        F.Fade = Age >= Lashes ? 1f : 1f - 0.8f * now.B;
        Colours();
        Puzzle();
    }
}
