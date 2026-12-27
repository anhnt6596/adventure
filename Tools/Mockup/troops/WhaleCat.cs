using System;
using UnityEngine;
using static DogParts;

namespace Mockup;

// The whale hunter: a grey cat in a thick jersey and a woollen cap, with a harpoon gun near as big as himself. He strikes with
// its butt. His skill shoots the harpoon into the nearest foe and hauls it in on the rope, helpless, to the square before him.
sealed class WhaleCat : DraftCat
{
    static readonly Color Fur = new Color(0.3f, 0.33f, 0.38f), Wool = new Color(0.02f, 0.085f, 0.27f), Cap = new Color(0.85f, 0.36f, 0.02f);
    static readonly Color Boot = new Color(0.035f, 0.03f, 0.035f), Iron = new Color(0.1f, 0.115f, 0.14f), Steel = new Color(0.62f, 0.69f, 0.78f);
    static readonly Color Stock = new Color(0.4f, 0.16f, 0.045f), Rope = new Color(0.72f, 0.52f, 0.27f), Smoke = new Color(0.85f, 0.85f, 0.83f);
    const float Fires = 0.5f, Bites = 0.72f, Hauls = 0.95f, Home = 1.75f, Length = 2.6f;   // the skill's moments
    const float Big = 1.35f;     // the gun, against one his size
    const float Near = 0.72f;     // where the one hauled in ends: a square before him
    public bool Ready;            // full of mana: only then is there a harpoon in the gun
    Transform _harpoon, _rope, _coil, _muzzle;
    Vector3 _seat;
    BlockFigure _caught;
    Vector3 _from;

    protected override void Lay(BlockFigure f)
    {
        f.Frame(legs: Wool, feet: Boot, torso: Wool, sleeves: Wool, paws: Fur, girth: 1.12f, paw: 1.3f);
        foreach (var leg in new[] { f.LegL, f.LegR }) B(f, leg, 0f, -0.15f, 0.005f, 0.175f, 0.14f, 0.2f, Boot);   // sea boots
        f.AtlasBox(f.Torso, V(0f, 0.165f), V(0.45f, 0.36f, 0.34f), Around("whalerKnit", "whalerKnit", "whalerKnit", "whalerWool", "whalerWool"));
        B(f, f.Torso, 0f, 0.35f, 0f, 0.36f, 0.09f, 0.31f, Wool);   // its collar, rolled over
        Transform on = f.Torso;
        for (int i = 0; i < Tails.Length; i++)
        {
            on = Tails[i] = f.Pivot("Tail" + i, on, i == 0 ? V(0f, 0.05f, -0.17f) : V(0f, 0f, -0.125f));
            B(f, on, 0f, 0f, -0.065f, 0.11f - i * 0.015f, 0.11f - i * 0.015f, 0.145f, Fur);
        }

        var head = CatHead(f, Fur, Fur, Bone, Bone, 0.5f, 0.18f);
        head.localPosition += V(0f, 0.035f);
        foreach (int s in Sides) CatEye(f, head, s, new Color(0.35f, 0.85f, 0.95f));
        B(f, head, 0f, 0.31f, 0.01f, 0.55f, 0.13f, 0.46f, Cap);   // the cap's turned-up edge, then the cap
        B(f, head, 0f, 0.425f, -0.005f, 0.42f, 0.12f, 0.37f, Cap);
        foreach (Transform ear in head) if (ear.name == "Ear") ear.localPosition += V((ear.localPosition.x < 0f ? -0.055f : 0.055f), 0f);

        // The gun lies along the grip, its muzzle the way the paw points.
        var gun = f.Pivot("Gun", f.Grip, Vector3.zero);
        gun.localScale = Vector3.one * Big;
        B(f, gun, 0f, 0.18f, 0.02f, 0.085f, 0.22f, 0.13f, Stock);
        B(f, gun, 0f, 0.03f, 0f, 0.07f, 0.12f, 0.08f, Stock);
        B(f, gun, 0f, -0.1f, 0f, 0.11f, 0.17f, 0.11f, Iron);
        f.Octagon(gun, V(0f, -0.28f), 0.088f, 0.24f, Iron);
        f.Octagon(gun, V(0f, -0.39f), 0.135f, 0.05f, Iron);
        _coil = f.Pivot("Coil", gun, V(0f, -0.1f, 0.095f), V(90f));   // the rope, wound on top
        f.Octagon(_coil, V(0f, 0f), 0.15f, 0.07f, Rope);
        _muzzle = f.Pivot("Muzzle", gun, V(0f, -0.42f));
        _seat = V(0f, -0.4f);
        _harpoon = f.Pivot("Harpoon", gun, _seat);
        B(f, _harpoon, 0f, -0.05f, 0f, 0.042f, 0.18f, 0.042f, Steel);
        B(f, _harpoon, 0f, -0.12f, 0f, 0.12f, 0.05f, 0.05f, Steel);
        B(f, _harpoon, 0f, -0.17f, 0f, 0.075f, 0.055f, 0.036f, Steel);
        B(f, _harpoon, 0f, -0.22f, 0f, 0.034f, 0.05f, 0.034f, Steel);
        _rope = f.Pivot("Rope", f.Body, Vector3.zero);
        B(f, _rope, 0f, 0f, 0f, 0.026f, 0.026f, 1f, Rope);
        _rope.gameObject.SetActive(false);

        Rest = Rest with { R = V(-24f, -14f, 8f), HR = V(-80f, -6f), L = V(-66f, 34f), Torso = V(0f, -8f), Head = V(0f, 8f) };
        Stride = Rest with { HR = V(-72f, -10f), Torso = V(5f, -8f) };
        Swing = 6f;
        // The butt: brought round to the front over his shoulder and down.
        K turned = Rest with { R = V(-128f, -8f, 20f), HR = V(20f, 0f, 14f), L = V(-120f, 30f), Torso = V(-12f, 14f), Head = V(6f, -12f), LegL = -8f, LegR = 16f };
        K knock = Rest with { R = V(-62f, -14f), HR = V(98f, -10f), L = V(-60f, 30f), Torso = V(20f, -12f), Head = V(-12f, 10f), At = V(0f, 0f, 0.08f), LegL = 18f, LegR = -28f, Snap = true };
        Define("Butt", new[] { Rest, turned with { T = 0.38f }, turned with { T = 0.45f }, knock with { T = 0.55f }, knock with { T = 0.74f }, Rest with { T = 1.15f }, Rest with { T = 1.4f } }, (0.54f, () => Strike()));

        K aim = Rest with { R = V(-62f, -10f), HR = V(-90f), L = V(-84f, 30f), Torso = V(4f, -10f), Head = V(0f, 10f), LegL = -20f, LegR = 18f, Low = 0.02f };
        K kick = aim with { HR = V(-104f), Torso = V(-16f, -10f), Head = V(8f, 10f), At = V(0f, 0f, -0.1f) };
        K brace = aim with { HR = V(-86f), Torso = V(-6f, -10f), Low = 0.05f, LegL = -30f, LegR = 24f };
        K heave = brace with { R = V(-30f, -12f), L = V(-44f, 30f), HR = V(-88f), Torso = V(-26f, -10f), Head = V(18f, 10f), At = V(0f, 0f, -0.06f) };
        const float pull = (Home - Hauls) / 4f;
        Define("Harpoon", new[]
        {
            Rest, aim with { T = 0.3f }, aim with { T = Fires }, kick with { T = Fires + 0.06f }, brace with { T = Bites + 0.08f }, brace with { T = Hauls },
            heave with { T = Hauls + pull }, brace with { T = Hauls + 2f * pull }, heave with { T = Hauls + 3f * pull }, brace with { T = Home }, Rest with { T = 2.2f }, Rest with { T = Length },
        }, (Fires, () => { BossFx.Burst(_muzzle.position, 10, 0.07f, Smoke, 1.4f, 0.45f); }), (Bites, () => { if (_caught != null) BossFx.Burst(Hold(_from), 9, 0.05f, Bone, 1.8f, 0.3f, 4f); }));
    }

    // The foes to show it on: the nearest is the one that gets it.
    public void Line()
    {
        float dog = ModelScales.Of(TroopFigure.BoneDog);
        _from = V(0f, 0f, 2.2f);
        _caught = Foil(_from, TroopFigure.BoneDog, dog);
        Foil(V(0.72f, 0f, 2.92f), TroopFigure.BoneDog, dog);
        Foil(V(-0.72f, 0f, 2.92f), TroopFigure.BoneDog, dog);
    }

    static Vector3 Hold(Vector3 at) => at + V(0f, 0.27f, -0.1f);   // where it is hooked: its chest

    protected override void Also(K now)
    {
        base.Also(now);
        bool out_ = Playing("Harpoon") && _caught != null && Age >= Fires && Age < Home;
        _rope.gameObject.SetActive(out_);
        _harpoon.gameObject.SetActive(Ready || Playing("Harpoon") && Age < Home);
        if (!out_)
        {
            _harpoon.localPosition = _seat;
            _harpoon.localRotation = Quaternion.identity;
            if (_caught != null && Playing("Harpoon") && Age >= Home) Stand(V(0f, 0f, Near), 1f - Mathf.Clamp01((Age - Home) / 0.25f));
            return;
        }
        // Out, a moment tight, then in by two heaves; whoever is on it does nothing but come along.
        float k = Mathf.Clamp01((Age - Hauls) / (Home - Hauls)), in_ = k < 0.5f ? Mathf.SmoothStep(0f, 0.5f, k * 2f) : Mathf.SmoothStep(0.5f, 1f, k * 2f - 1f);
        Vector3 at = Vector3.Lerp(_from, V(0f, 0f, Near), in_), muzzle = _muzzle.position;
        if (Age >= Bites) Stand(at, Mathf.Clamp01((Age - Bites) / 0.12f));
        Vector3 head = Vector3.Lerp(muzzle, Hold(at), Mathf.Clamp01((Age - Fires) / (Bites - Fires)));
        Vector3 along = (Hold(at) - muzzle).normalized;
        _harpoon.rotation = Quaternion.LookRotation(along) * Quaternion.Euler(-90f, 0f, 0f);
        _harpoon.position = head - along * (0.14f * Big * Tall);
        Vector3 end = _harpoon.position;
        _rope.position = (muzzle + end) / 2f;
        _rope.rotation = Quaternion.LookRotation(along);
        _rope.localScale = V(1f, 1f, Mathf.Max(0.01f, (end - muzzle).magnitude / Tall));
        _coil.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, Age * 900f, 0f);
    }

    // Dragged on its heels: leaning away from the pull by lean.
    void Stand(Vector3 at, float lean)
    {
        var spot = _caught.transform.parent;
        spot.position = at;
        spot.rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-20f * lean, 0f, 0f);
    }
}
