using UnityEngine;
using static DogParts;

// The gruff surgeon. He fights with his syringe as a club; for his skill he empties it into his own arm and is a brute for
// a while (Troop.Grow), then shrinks back.
sealed class MedicDog
{
    static readonly Color Scrubs = new Color(0.02f, 0.36f, 0.42f), ScrubsDark = new Color(0.01f, 0.2f, 0.25f);
    static readonly Color Tan = new Color(0.68f, 0.36f, 0.14f), TanDark = new Color(0.2f, 0.075f, 0.03f);
    static readonly Color Beard = new Color(0.98f, 0.9f, 0.76f);
    static readonly Color Potion = new Color(0.35f, 0.95f, 0.1f), Vial = new Color(0.8f, 0.9f, 0.92f), Steel = new Color(0.6f, 0.65f, 0.7f);
    static readonly Color Rage = new Color(1f, 0.12f, 0.04f);

    const float BigBody = 1.5f, BigArms = 1.45f, BigHead = 0.83f;   // how much of him grows: all of him, arms over that, head less
    // The moments of the skill, in seconds.
    const float AimAt = 0.25f, RaiseAt = 0.45f, StabAt = 0.58f, PressAt = 1f, OutAt = 1.12f, GrowAt = 1.3f, GrownAt = 2f, ReadyAt = 2.35f;
    const float ShrinkTime = 0.7f, RefillTime = 0.4f;

    readonly Transform[] _eyes = new Transform[2];   // calm, raging
    Transform _dose, _plunger;
    float _skill = -1f, _shrink = -1f, _grown, _full = 1f;
    System.Action<int, int> _beat;

    public static void Build(BlockFigure f) => new MedicDog().Lay(f);

    void Lay(BlockFigure f)
    {
        f.Frame(legs: Scrubs, feet: TanDark, torso: Scrubs, sleeves: Scrubs, paws: Tan, girth: 1.1f, paw: 1.3f);
        f.Holding = BlockFigure.Hold.Bat;
        B(f, f.Torso, 0f, f.Neck - 0.04f, 0.145f, 0.14f, 0.09f, 0.02f, Tan);   // the open neck
        B(f, f.Torso, 0f, 0f, 0f, 0.42f, 0.09f, 0.31f, ScrubsDark);
        Tail(f, Tan, Tan);

        var head = Head(f, Tan);
        // The cap with its cross, down over the brow; the ears hang out under it.
        B(f, head, 0f, 0.36f, 0f, 0.5f, 0.15f, 0.42f, Scrubs);
        B(f, head, 0f, 0.37f, 0.215f, 0.15f, 0.12f, 0.016f, Beard);
        B(f, head, 0f, 0.37f, 0.226f, 0.1f, 0.034f, 0.016f, Red);
        B(f, head, 0f, 0.37f, 0.228f, 0.034f, 0.1f, 0.016f, Red);
        foreach (int s in Sides) Floppy(f, head, s, TanDark, 0.2f);
        for (int i = 0; i < 2; i++)
        {
            _eyes[i] = f.Pivot(i == 0 ? "Calm" : "Raging", head, Vector3.zero);
            foreach (int s in Sides)
                B(f, _eyes[i], s * 0.115f, 0.19f, 0.206f, 0.085f, 0.085f, 0.02f, i == 0 ? Black : Rage);
        }
        _eyes[1].gameObject.SetActive(false);
        // Eyebrows and a beard like a broom.
        foreach (int s in Sides) B(f, head, s * 0.12f, 0.25f, 0.225f, 0.17f, 0.055f, 0.06f, Beard, rz: s * 16f);
        B(f, head, 0f, 0.085f, 0.25f, 0.28f, 0.13f, 0.12f, Beard);
        B(f, head, 0f, 0.0f, 0.24f, 0.2f, 0.07f, 0.09f, Beard);
        B(f, head, 0f, 0.15f, 0.315f, 0.1f, 0.06f, 0.04f, Black);

        // The syringe: the paw round its plunger's end, the needle away from him.
        _plunger = f.Pivot("Plunger", f.Grip, Vector3.zero);
        B(f, _plunger, 0f, 0.1f, 0f, 0.13f, 0.03f, 0.13f, Steel);
        B(f, _plunger, 0f, -0.02f, 0f, 0.045f, 0.22f, 0.045f, Steel);
        B(f, f.Grip, 0f, -0.1f, 0f, 0.19f, 0.03f, 0.19f, Steel);
        B(f, f.Grip, 0f, -0.29f, 0f, 0.13f, 0.36f, 0.13f, Vial);
        _dose = f.Pivot("Dose", f.Grip, new Vector3(0f, -0.455f, 0f));
        B(f, _dose, 0f, 0.15f, 0f, 0.146f, 0.3f, 0.146f, Potion);
        B(f, f.Grip, 0f, -0.485f, 0f, 0.07f, 0.04f, 0.07f, Steel);
        B(f, f.Grip, 0f, -0.6f, 0f, 0.024f, 0.2f, 0.024f, Steel);

        f.Posing = Pose;
        f.BigSize = BigBody;
        f.Busy = () => _skill >= 0f;
        f.Cast = beat => { _beat = beat; _skill = 0f; _shrink = -1f; };
        f.WearOff = () => _shrink = 0f;
    }

    static float Ease(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));

    void Pose(BlockFigure f)
    {
        float dt = Time.deltaTime, t = Time.time, aim = 0f, flex = 0f, puff = 0f;
        if (_skill >= 0f)
        {
            float before = _skill;
            _skill += dt;
            aim = Ease(_skill, 0f, AimAt) * (1f - Ease(_skill, GrowAt, GrowAt + 0.2f));
            _full = 1f - Mathf.Clamp01((_skill - StabAt) / (PressAt - StabAt));
            // Swelling in three heaves, each a little past where it settles.
            float k = Mathf.Clamp01((_skill - GrowAt) / (GrownAt - GrowAt));
            _grown = k <= 0f ? 0f : (Mathf.Floor(k * 2.999f) + Mathf.SmoothStep(0f, 1f, Mathf.Repeat(k * 2.999f, 1f) * 2f)) / 3f;
            puff = k > 0f && k < 1f ? Mathf.Sin(k * 3f * Mathf.PI) * Mathf.Sin(k * 3f * Mathf.PI) * 0.09f : 0f;
            flex = Ease(_skill, GrowAt, GrowAt + 0.25f) * (1f - Ease(_skill, GrownAt, ReadyAt));
            if (before < GrowAt && _skill >= GrowAt) _beat?.Invoke(0, 1);
            if (_skill >= ReadyAt) { _skill = -1f; _grown = 1f; }
        }
        if (_shrink >= 0f)
        {
            _shrink += dt;
            float k = Mathf.Clamp01(_shrink / ShrinkTime);
            _grown = (1f - k) * (1f + 0.25f * Mathf.Sin(k * 22f) * k);
            _full = Mathf.Clamp01((_shrink - ShrinkTime) / RefillTime);
            if (_full >= 1f) _shrink = -1f;
        }

        f.Body.localScale = Vector3.one * (Mathf.Lerp(1f, BigBody, _grown) + puff);
        float arms = Mathf.Lerp(1f, BigArms, _grown);
        f.ArmL.localScale = new Vector3(arms, Mathf.Lerp(1f, 1.15f, _grown), arms);
        f.ArmR.localScale = f.ArmL.localScale;
        f.Grip.localScale = new Vector3(1f / arms, 1f / f.ArmL.localScale.y, 1f / arms);   // the syringe does not grow with the arm
        f.Head.localScale = Vector3.one * Mathf.Lerp(1f, BigHead, _grown);
        _eyes[0].gameObject.SetActive(_grown < 0.3f);
        _eyes[1].gameObject.SetActive(_grown >= 0.3f);
        _dose.localScale = new Vector3(1f, Mathf.Max(0.001f, _full), 1f);
        _dose.gameObject.SetActive(_full > 0.01f);
        _plunger.localPosition = Vector3.up * (0.1f * _full);

        if (aim > 0f)
        {
            // The left arm held out ahead, the needle swung round into it in front of the chest: from pointing up to
            // pointing ahead to pointing across, and back the same way, so that it never passes through him.
            float across = Ease(_skill, AimAt - 0.1f, RaiseAt) * (1f - Ease(_skill, OutAt - 0.04f, GrowAt));
            float stab = Ease(_skill, RaiseAt, StabAt) * (1f - Ease(_skill, PressAt, OutAt));
            float shake = _skill > StabAt && _skill < PressAt ? Mathf.Sin(t * 70f) * 1.5f : 0f;
            var held = f.ArmR.localRotation * f.Grip.localRotation;
            f.ArmL.localRotation = Quaternion.Slerp(f.ArmL.localRotation, Quaternion.Euler(-73f + shake, -16f, 0f), aim);
            f.ArmR.localRotation = Quaternion.Slerp(f.ArmR.localRotation, Quaternion.Euler(-70f, Mathf.Lerp(50f, 27f, stab), 0f), aim);
            f.ArmL.localScale = Vector3.Scale(f.ArmL.localScale, new Vector3(1f, 1f + 0.3f * aim, 1f));
            f.ArmR.localScale = Vector3.Scale(f.ArmR.localScale, new Vector3(1f, 1f + 0.14f * aim, 1f));
            var needle = Quaternion.Euler(-90f, Mathf.Lerp(0f, Mathf.Lerp(-75f, -90f, stab), across), 0f);
            f.Grip.localRotation = Quaternion.Inverse(f.ArmR.localRotation) * Quaternion.Slerp(held, needle, aim);
            f.Head.localRotation = Quaternion.Euler(-6f * aim, -22f * aim, 0f);
        }
        if (flex > 0f)
        {
            // Both arms thrown wide, chest out, roaring.
            f.ArmL.localRotation = Quaternion.Slerp(f.ArmL.localRotation, Quaternion.Euler(0f, 0f, -115f), flex);
            f.ArmR.localRotation = Quaternion.Slerp(f.ArmR.localRotation, Quaternion.Euler(0f, 0f, 115f), flex);
            f.Torso.localRotation = Quaternion.Slerp(f.Torso.localRotation, Quaternion.Euler(-12f, 0f, 0f), flex);
            f.Head.localRotation = Quaternion.Euler(-14f * flex, 0f, Mathf.Sin(t * 60f) * 2f * flex);
        }
    }
}
