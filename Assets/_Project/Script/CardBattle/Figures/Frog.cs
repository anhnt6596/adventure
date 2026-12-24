using System;
using UnityEngine;
using static DogParts;

// A mouth on legs. It gets about by hopping and fights with its tongue; for its skill the tongue is a great one, and brings
// back with it whoever is too weak to hold on.
sealed class Frog : KeyedMoves
{
    static readonly Color Skin = new Color(0.1f, 0.52f, 0.06f), Spot = new Color(0.03f, 0.26f, 0.03f), Belly = new Color(0.88f, 0.86f, 0.48f), Dirt = new Color(0.3f, 0.16f, 0.07f);
    const float Hits = 0.36f, Back = 0.41f, In = 0.54f;   // of the great tongue: on its foe, starting back, home
    const float Root = 0.24f;                             // the tongue's root ahead of its middle, in body heights
    const float Hip = 0.2f;
    const float LiesFor = 1.4f, Fades = 0.4f;

    Transform _jaw, _tongue, _tip, _belly;
    Move _gulp, _die;
    BlockFigure _prey;
    Action _fed;
    Vector3 _preyAt, _preySize, _headAt;
    float _hop, _pace;                                    // how far through a hop it is, 0 when standing; how fast it set off

    public static void Build(BlockFigure f) => new Frog().Bind(f);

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
        B(f, _jaw, 0f, -0.115f, 0.28f, 0.44f, 0.08f, 0.5f, AnimalParts.Cloth(f));
        _tongue = f.Pivot("Tongue", head, V(0f, 0.04f, 0.2f));
        B(f, _tongue, 0f, 0f, 0.5f, 0.12f, 0.045f, 1f, DogParts.Tongue);
        _tip = f.Pivot("Tip", head, V(0f, 0.04f, 0.2f));
        B(f, _tip, 0f, 0f, 0f, 0.2f, 0.1f, 0.18f, DogParts.Tongue);

        _headAt = head.localPosition;

        // A: how far the tongue is out, 1 all the way to its foe; B: how full the belly.
        Attack = new Move(1f, new[]
        {
            Rest with { T = 0.35f, Torso = V(-8f), Low = 0.04f }, Rest with { T = 0.45f, A = 1f, Torso = V(6f), Snap = true },
            Rest with { T = 0.52f, A = 1f, Torso = V(6f) }, Rest with { T = 0.66f },
        }, (0.45f, null));
        // A breath, out, and back, alone or with its foe. Gulped, that one swells it up for a blink and is life for it.
        var breath = Rest with { T = 0.27f, Torso = V(-15f), Low = 0.05f, At = V(0f, 0f, -0.06f), B = 0.4f };
        var lash = Rest with { A = 1f, Torso = V(9f), At = V(0f, 0f, 0.06f), Snap = true };
        Skill = new Move(0.7f, new[] { breath, lash with { T = Hits }, lash with { T = Back }, Rest with { T = 0.58f } },
            (Hits, () => Spray.Burst(_tip.position, 10, 0.07f, White, 2f, 0.3f, 3f)));
        _gulp = new Move(0.9f, new[]
        {
            breath, lash with { T = Hits }, lash with { T = Back }, Rest with { T = In, Torso = V(-10f), Snap = true },
            Rest with { T = In + 0.08f, B = 1.25f, Torso = V(-6f), Low = 0.02f }, Rest with { T = In + 0.26f },
        }, (In + 0.06f, () => { _fed?.Invoke(); _fed = null; }));
        f.Swallow = (prey, fed) =>
        {
            TurnInto(_gulp);
            (_prey, _fed) = (prey, fed);
            (_preyAt, _preySize) = (prey.transform.position, prey.transform.localScale);
        };

        // Dead, its legs slide out from under it, it drops on its belly, and the head sinks last.
        var down = Rest with { Low = Hip - 0.084f };
        _die = new Move(60f, new[]
        {
            Rest with { T = 0.12f, Torso = V(-6f), Head = V(-12f) }, down with { T = 0.42f, Snap = true }, down with { T = 0.5f, At = V(0f, 0.025f) },
            down with { T = 0.58f, Snap = true }, down with { T = 59f },
        }, (0.42f, () => Spray.Burst(F.transform.position + V(0f, 0.03f), 8, 0.06f, Dirt, 1.3f, 0.35f)));
        f.Ending = Die;
    }

    bool Die(float age)
    {
        if (_prey != null) UnityEngine.Object.Destroy(_prey.gameObject);
        PlayOut(_die);
        if (age > LiesFor) F.Fade = Mathf.Clamp01(1f - (age - LiesFor) / Fades);
        return age >= LiesFor + Fades;
    }

    // Squat, spring, land. Its feet stay put while it squats: all the ground is covered in the air.
    void Hop()
    {
        const float Period = 0.5f, Leaves = 0.32f, Lands = 0.86f, Hurry = 2.5f;   // Hurry: the end of one it has no more use for
        bool goes = F.Pace > 0.01f;
        if (!goes && _hop <= 0f) return;
        if (goes) _pace = F.Pace;
        _hop += Time.deltaTime / Period * (goes ? 1f : Hurry);
        if (_hop >= 1f) _hop = goes ? _hop - 1f : 0f;
        if (_hop <= 0f) return;
        float p = _hop, k = Mathf.Clamp01((p - Leaves) / (Lands - Leaves)), up = 4f * k * (1f - k);
        float squat = p < Leaves ? Mathf.Sin(p / Leaves * Mathf.PI) : p > Lands ? 0.6f * Mathf.Sin((p - Lands) / (1f - Lands) * Mathf.PI) : 0f;
        float low = 0.09f * squat, stretch = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.6f);
        F.Body.localPosition = V(0f, 0.3f * up, goes ? _pace * Period / Tall * (k - p + 0.09f) : 0f);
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

    void Sprawl()
    {
        float still = 1f - Mathf.Clamp01(1f - Age / 0.35f), sinks = Mathf.Clamp01((Age - 0.55f) / 0.3f), k = Mathf.Clamp01((Age - 0.1f) / 0.32f);
        F.Head.localRotation = Quaternion.Slerp(F.Head.localRotation, Quaternion.Euler(10f * sinks, 10f, 0f), still);
        F.Head.localPosition = _headAt - V(0f, 0.06f * sinks * sinks);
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

    protected override void Also(float lean)
    {
        bool gulps = Playing(_gulp), great = gulps || Playing(Skill);
        if (Playing(_die)) Sprawl();
        else Hop();
        float open = great && A > 0.02f || gulps && Age > Hits && Age < In + 0.03f ? 1.6f : Mathf.Clamp01(A * 3f);
        _jaw.localRotation = Quaternion.Euler(24f * open, 0f, 0f);
        F.Head.localRotation *= Quaternion.Euler(-14f * open, 0f, 0f);
        bool lick = A > 0.02f;
        _tongue.gameObject.SetActive(lick);
        _tip.gameObject.SetActive(lick);
        // Level, whichever way the head tips.
        Quaternion level = Quaternion.Euler(-Mathf.DeltaAngle(0f, (F.Torso.localRotation * F.Head.localRotation).eulerAngles.x) + (great ? 2.5f : 5f), 0f, 0f);
        float reach = A * Mathf.Max(0.4f, F.TargetOff / Tall - Root);
        _tongue.localRotation = _tip.localRotation = level;
        _tongue.localScale = V(great ? 3.2f : 1f, great ? 3.4f : 1f, Mathf.Max(0.01f, reach));
        _tip.localScale = Vector3.one * (great ? 2.7f : 1f);
        _tip.localPosition = _tongue.localPosition + level * V(0f, 0f, reach);
        float churn = B > 0.5f ? 0.05f * Mathf.Sin(Time.time * 17f) : 0f;
        _belly.localScale = V(1f + (0.55f + churn) * B, 1f + (0.12f - churn) * B, 1f + (0.42f + churn) * B);
        if (_prey != null) Reel(Mathf.Clamp01((Age - Back) / (In - Back)));
    }

    // Stuck to the tongue, and smaller the nearer it gets.
    void Reel(float k)
    {
        var t = _prey.transform;
        t.position = Vector3.Lerp(_preyAt, F.transform.position + F.transform.rotation * V(0f, 0.32f, 0.23f) * Tall, k * k);
        t.localScale = _preySize * Mathf.Lerp(1f, 0.35f, k * k);
        if (k < 1f) return;
        UnityEngine.Object.Destroy(_prey.gameObject);
        _prey = null;
    }
}
