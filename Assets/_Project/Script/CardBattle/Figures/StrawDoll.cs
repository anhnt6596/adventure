using System;
using UnityEngine;

// The straw double a cat leaves standing in its place (BlackCat). It only stands there, shaking and shedding straw as it is hit.
sealed class StrawDoll
{
    static readonly Color Straw = new Color(0.89f, 0.42f, 0.025f), Dark = new Color(0.39f, 0.13f, 0.012f), Rope = new Color(0.73f, 0.025f, 0.016f), Ink = new Color(0.02f, 0.018f, 0.02f);
    const float Shakes = 0.5f, Tips = 0.35f, Lies = 0.5f, Fades = 0.4f;
    const float Fine = 0.055f;
    float _hit = Shakes;
    bool _fell;
    BlockFigure _figure;

    public static void Build(BlockFigure f) => new StrawDoll().Lay(f);

    // Its boxes, at one body height: where, how big, what colour, turned by. plain: without what is too fine to be seen on a small one.
    internal static void Boxes(Action<Vector3, Vector3, Color, float> box, bool plain = false)
    {
        void Box(float x, float y, float z, float w, float h, float d, Color c, float rz = 0f)
        {
            if (!plain || Mathf.Min(h, d) >= Fine) box(new Vector3(x, y, z), new Vector3(w, h, d), c, rz);
        }
        Box(0f, 0.3f, 0f, 0.28f, 0.5f, 0.2f, Straw);
        Box(0f, 0.3f, 0f, 0.3f, 0.05f, 0.22f, Rope);
        Box(0f, 0.45f, 0f, 0.66f, 0.11f, 0.11f, Straw);
        Box(0f, 0.72f, 0f, 0.36f, 0.32f, 0.3f, Straw);
        Box(0f, 0.57f, 0f, 0.26f, 0.04f, 0.23f, Dark);
        for (int s = -1; s <= 1; s += 2)
        {
            Box(s * 0.36f, 0.45f, 0f, 0.1f, 0.16f, 0.16f, Dark);
            Box(s * 0.085f, 0.75f, 0.152f, 0.09f, 0.025f, 0.014f, Ink, 45f);
            Box(s * 0.085f, 0.75f, 0.154f, 0.09f, 0.025f, 0.014f, Ink, -45f);
            Box(s * 0.1f, 0.91f, 0f, 0.07f, 0.1f, 0.05f, Dark, -s * 16f);
        }
    }

    void Lay(BlockFigure f)
    {
        _figure = f;
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, Vector3.zero);
        f.LegR = f.Pivot("LegR", f.Body, Vector3.zero);
        f.ArmL = f.Pivot("ArmL", f.Torso, Vector3.zero);
        f.ArmR = f.Pivot("ArmR", f.Torso, Vector3.zero);
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.zero);
        f.Head = f.Pivot("Head", f.Torso, Vector3.zero);
        f.Neck = 0.57f;
        Boxes((at, size, color, turn) => f.Box(f.Torso, at, size, color, new Vector3(0f, 0f, turn), shadow: Mathf.Min(size.x, Mathf.Min(size.y, size.z)) > 0.025f));
        f.Jolt = _ => { _hit = 0f; Shed(9, 1.6f); };
        f.Posing = _ =>
        {
            _hit += Time.deltaTime;
            f.Torso.localPosition = Vector3.zero;
            f.Torso.localRotation = Quaternion.Euler(0f, 0f, _hit < Shakes ? Mathf.Sin(_hit * 45f) * 8f * (1f - _hit / Shakes) : 0f);
        };
        f.Ending = Topple;
    }

    void Shed(int bits, float speed) => Spray.Burst(_figure.transform.position + Vector3.up * (0.5f * _figure.transform.lossyScale.y), bits, 0.055f, Straw, speed, 0.4f);

    bool Topple(float age)
    {
        if (!_fell)
        {
            _fell = true;
            Shed(16, 2f);
        }
        float k = Mathf.Clamp01(age / Tips);
        _figure.Body.localRotation = Quaternion.Euler(-88f * k * k, 0f, 0f);
        _figure.Body.localPosition = new Vector3(0f, 0.1f * k, 0f);
        float gone = (age - Tips - Lies) / Fades;
        if (gone > 0f) _figure.Fade = Mathf.Clamp01(1f - gone);
        return gone >= 1f;
    }
}
