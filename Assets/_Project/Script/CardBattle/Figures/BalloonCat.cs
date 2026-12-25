using UnityEngine;
using static CatParts;
using static DogParts;

// A cat hanging under a balloon made like a fish, throwing fish bones. Killed, it is the balloon that goes: a moment on
// nothing at all, then down on his face.
sealed class BalloonCat : KeyedMoves
{
    static readonly Color Fur = new Color(0.068f, 0.15f, 0.41f), Straps = new Color(0.32f, 0.13f, 0.04f), Lens = new Color(0.084f, 0.63f, 0.96f);
    static readonly Color Skin = new Color(0.92f, 0.2f, 0.03f), Fin = new Color(1f, 0.62f, 0.04f), Rope = new Color(0.95f, 0.92f, 0.8f);
    static readonly Color Dust = new Color(0.36f, 0.24f, 0.12f);
    const float Pops = 0.15f, Hangs = 0.42f;           // seconds after its death: the balloon bursts, he starts to drop
    const float Lies = 0.6f, FadeTime = 0.4f;
    Transform _balloon, _tail;
    Transform[] _links;
    float _landed = -1f;

    public static void Build(BlockFigure f) => new BalloonCat().Bind(f);

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Fur, sleeves: Fur, paws: White, paw: 1.3f);
        B(f, f.Torso, 0f, 0.13f, 0.03f, 0.22f, 0.22f, 0.23f, White);
        B(f, f.Torso, 0f, 0.27f, 0f, 0.38f, 0.07f, 0.28f, Straps);   // what he hangs by
        _links = LongTail(f, -0.11f, 0.075f, Fur, White);
        var head = CatHead(f, Fur, Fur, White);
        foreach (int s in Sides)
        {
            CatEye(f, head, s, Fin);
            B(f, head, s * 0.235f, 0.17f, -0.02f, 0.035f, 0.3f, 0.2f, Straps);
            B(f, head, s * 0.115f, 0.335f, 0.21f, 0.17f, 0.12f, 0.05f, Straps);
            B(f, head, s * 0.115f, 0.335f, 0.222f, 0.12f, 0.075f, 0.05f, Lens);
        }
        B(f, head, 0f, 0.345f, -0.01f, 0.5f, 0.07f, 0.42f, Straps);

        _balloon = f.Pivot("Balloon", f.Body, V(0f, 0.55f));
        foreach (int s in Sides) B(f, _balloon, s * 0.285f, 0.31f, 0f, 0.025f, 0.66f, 0.025f, Rope);
        var fish = f.Pivot("Fish", _balloon, V(0f, 0.92f));
        B(f, fish, 0f, 0f, 0f, 0.62f, 0.56f, 0.94f, Skin);
        B(f, fish, 0f, 0f, 0.02f, 0.78f, 0.44f, 0.7f, Skin);
        B(f, fish, 0f, 0f, 0f, 0.5f, 0.68f, 0.68f, Skin);
        B(f, fish, 0f, -0.06f, 0.48f, 0.24f, 0.13f, 0.06f, Fin);   // its lips
        B(f, fish, 0f, 0.38f, -0.08f, 0.06f, 0.14f, 0.36f, Fin);
        foreach (int s in Sides)
        {
            B(f, fish, s * 0.36f, 0.09f, 0.3f, 0.12f, 0.24f, 0.24f, White);
            B(f, fish, s * 0.37f, 0.09f, 0.345f, 0.125f, 0.13f, 0.17f, Black);
            B(f, fish, s * 0.45f, -0.1f, -0.08f, 0.2f, 0.05f, 0.22f, Fin, rz: s * -24f);
        }
        _tail = f.Pivot("FishTail", fish, V(0f, 0f, -0.45f));
        B(f, _tail, 0f, 0.1f, -0.15f, 0.07f, 0.17f, 0.34f, Fin, rx: 32f);
        B(f, _tail, 0f, -0.1f, -0.15f, 0.066f, 0.17f, 0.34f, Fin, rx: -32f);

        var bone = f.Pivot("Bone", f.Grip, V(0f, -0.03f));
        bone.localScale = Vector3.one * 1.5f;
        FishBone.Build(bone, Vector3.zero, (p, c, s, col) => f.Box(p, c, s, col));
        f.Thrown = root => FishBone.Build(root, Vector3.zero, (p, c, s, col) => BlockFigure.Cube(p, c, s, col));

        Rest = new Key { R = V(-42f, 0f, 24f), Held = V(-60f), L = V(-24f, 0f, -34f), Head = V(8f), LegL = 14f, LegR = 6f };
        Stride = Rest with { Torso = V(16f), Head = V(-8f), R = V(-60f, 0f, 24f), Held = V(-70f), L = V(-60f, 0f, -24f) };
        Attack = new Move(1f, new[]
        {
            Rest with { T = 0.28f, R = V(-190f, 0f, 24f), Held = V(-200f), L = V(-80f, 0f, -20f), Torso = V(-14f, 20f), Head = V(18f, -18f), LegL = 34f, LegR = 24f },
            Rest with { T = 0.41f, R = V(-58f, -10f), Held = V(-50f), L = V(20f, 0f, -34f), Torso = V(24f, -20f), Head = V(0f, 16f), LegL = -20f, LegR = -30f, Snap = true },
            Rest with { T = 0.55f, R = V(-52f, -10f), Held = V(-46f), L = V(20f, 0f, -34f), Torso = V(20f, -20f), Head = V(4f, 16f), LegL = -10f, LegR = -20f },
            Rest with { T = 0.95f },
        }, (0.38f, null));
        f.Hangs = Hangs;
        f.Ending = Die;
    }

    // The balloon rides the air and he swings below it, paddling when there is somewhere to go.
    protected override void Also(float lean)
    {
        Sway(_links, -4f);
        float t = Time.time;
        F.Body.localPosition += V(0f, 0.045f * Mathf.Sin(t * 2.3f));
        _balloon.localRotation = Quaternion.Euler(-9f * Walking + 2.5f * Mathf.Sin(t * 1.3f), 0f, 3.5f * Mathf.Sin(t * 1.7f));
        _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * (3f + 5f * Walking)) * 26f, 0f);
        float paddle = Mathf.Lerp(7f * Mathf.Sin(t * 2.1f), 30f * Mathf.Sin(t * 9f), Walking);
        F.LegL.localRotation *= Quaternion.Euler(paddle, 0f, -4f);
        F.LegR.localRotation *= Quaternion.Euler(-paddle, 0f, 4f);
    }

    bool Die(float age)
    {
        if (age < Pops)
        {
            _balloon.localScale = Vector3.one * (1f + 0.12f * age / Pops);
            return false;
        }
        if (_balloon.gameObject.activeSelf)
        {
            Vector3 at = _balloon.TransformPoint(V(0f, 0.92f));
            Spray.Burst(at, 22, 0.13f, Skin, 3f, 0.55f);
            Spray.Burst(at, 8, 0.1f, Fin, 2.4f, 0.55f);
            _balloon.gameObject.SetActive(false);
            F.Grip.gameObject.SetActive(false);
        }
        Sway(_links, -4f);
        float over = F.Dropped, flail = Mathf.SmoothStep(0f, 1f, (age - Pops) / 0.1f);
        if (over >= 1f && _landed < 0f)
        {
            _landed = age;
            Vector3 at = F.transform.position + Vector3.up * 0.04f;
            Spray.Burst(at, 12, 0.08f, Dust, 1.5f, 0.4f);
        }
        float since = _landed < 0f ? 0f : age - _landed;
        F.ArmR.localRotation = Quaternion.Slerp(F.ArmR.localRotation, Quaternion.Euler(-165f, 0f, 38f), flail);
        F.ArmL.localRotation = Quaternion.Slerp(F.ArmL.localRotation, Quaternion.Euler(-165f, 0f, -38f), flail);
        F.Torso.localRotation = Quaternion.Slerp(F.Torso.localRotation, Quaternion.identity, flail);
        F.Head.localRotation = Quaternion.Slerp(F.Head.localRotation, Quaternion.Euler(-16f, 0f, 0f), flail);
        float kick = _landed < 0f ? Mathf.Sin(age * 34f) * 42f : 0f;
        F.LegL.localRotation = Quaternion.Euler(kick, 0f, 0f);
        F.LegR.localRotation = Quaternion.Euler(-kick, 0f, 0f);
        F.Body.localRotation = Quaternion.Euler(88f * over, 0f, 0f);
        float bounce = since > 0f && since < 0.18f ? 0.09f * Mathf.Sin(since / 0.18f * Mathf.PI) : 0f;
        F.Body.localPosition = V(0f, 0.2f * over + bounce, -0.4f * over);
        if (since > Lies) F.Fade = Mathf.Clamp01(1f - (since - Lies) / FadeTime);
        return since >= Lies + FadeTime;
    }
}
