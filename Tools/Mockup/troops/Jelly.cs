using UnityEngine;

namespace Mockup;

// The jelly dogs, on show in Docs/ui-mockups/troops.html and not in the game yet. The big one is clear and holds two
// small ones, which are what is left when it bursts; a small one is darker and
// empty, so there is nothing left in it to come out. A colour with alpha
// is drawn see-through: one box a dog, so one blended draw each.
sealed class Jelly
{
    static readonly Color Clear = new Color(1f, 0.3f, 0.52f, 0.5f);
    static readonly Color Berry = new Color(0.72f, 0.035f, 0.14f);
    static readonly Color BerryClear = new Color(0.8f, 0.03f, 0.16f, 0.55f);
    static readonly Color EarBig = new Color(0.9f, 0.2f, 0.34f);
    static readonly Color EarSmall = new Color(0.4f, 0.01f, 0.07f);
    static readonly Color Muzzle = new Color(1f, 0.82f, 0.8f);
    static readonly Color Ink = new Color(0.04f, 0.015f, 0.03f);

    // The body as a spring: how tall it stands against its usual, broader as it gets lower.
    const float Stiff = 900f, Damping = 13f, Flat = 0.13f;
    const float Hop = 0.24f;             // how high it leaps at each step, in body heights
    float _tall = 1f, _speed;
    readonly Transform[] _pups = new Transform[2];

    public BlockFigure Figure { get; private set; }
    public bool Melted;                  // a small one's end: down into a puddle
    public float Swell;                  // a big one's end: about to burst

    public static void Big(BlockFigure f) => new Jelly().Build(f, true);
    public static void Small(BlockFigure f) => new Jelly().Build(f, false);

    public void Kick(float speed) => _speed += speed;

    public void Build(BlockFigure f, bool big)
    {
        Figure = f;
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, Vector3.zero);
        f.LegR = f.Pivot("LegR", f.Body, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, Vector3.zero);
        f.Neck = 0.5f;
        f.ArmL = f.Pivot("ArmL", f.Torso, Vector3.zero);
        f.ArmR = f.Pivot("ArmR", f.Torso, Vector3.zero);
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.zero);
        f.Head = f.Pivot("Head", f.Torso, Vector3.zero);
        f.Holding = BlockFigure.Hold.Butt;

        if (big)
        {
            Face(f, f.Torso, new Vector3(0.86f, 0.92f, 0.66f), Clear, EarBig, eyes: 0.7f, true);
            for (int i = 0; i < 2; i++)
            {
                var pup = _pups[i] = f.Pivot("Pup", f.Torso, new Vector3((i * 2 - 1) * 0.205f, 0.05f, 0.1f));
                pup.localScale = Vector3.one * 0.42f;
                Face(f, pup, new Vector3(0.8f, 0.86f, 0.66f), Berry, EarSmall, eyes: 0.52f, false);
            }
        }
        else Face(f, f.Torso, new Vector3(0.8f, 0.86f, 0.66f), BerryClear, EarSmall, eyes: 0.62f, true);
        f.Posing = Pose;
    }

    static void Face(BlockFigure f, Transform on, Vector3 size, Color body, Color ear, float eyes, bool blinks)
    {
        f.Box(on, new Vector3(0f, size.y * 0.5f, 0f), size, body);
        float front = size.z * 0.5f;
        var open = f.Pivot("EyesOpen", on, new Vector3(0f, eyes, front));
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(open, new Vector3(side * 0.18f, 0f, 0.012f), new Vector3(0.085f, 0.13f, 0.04f), Ink, shadow: false);
            f.Box(on, new Vector3(side * (size.x * 0.5f + 0.055f), size.y - 0.17f, 0f), new Vector3(0.11f, 0.38f, 0.29f), ear,
                new Vector3(0f, 0f, side * 12f));
        }
        f.Box(on, new Vector3(0f, eyes - 0.12f, front + 0.03f), new Vector3(0.24f, 0.13f, 0.09f), Muzzle, shadow: false);
        f.Box(on, new Vector3(0f, eyes - 0.07f, front + 0.08f), new Vector3(0.09f, 0.055f, 0.03f), Ink, shadow: false);
        if (!blinks) return;
        var shut = f.Pivot("EyesShut", on, new Vector3(0f, eyes, front));
        for (int side = -1; side <= 1; side += 2)
            f.Box(shut, new Vector3(side * 0.18f, 0f, 0.012f), new Vector3(0.14f, 0.035f, 0.04f), Ink, new Vector3(0f, 0f, side * 16f), shadow: false);
        shut.gameObject.SetActive(false);
        f.EyesOpen = open;
        f.EyesShut = shut;
    }

    void Pose(BlockFigure f)
    {
        float dt = Time.deltaTime, t = Time.time;
        // One leap to a full step cycle: crouched for its first half, in the air for the other.
        float step = Mathf.DeltaAngle(0f, f.LegL.localEulerAngles.x) / 40f;
        float lean = Mathf.DeltaAngle(0f, f.Torso.localEulerAngles.x);
        float want = Melted ? Flat : 1f + step * 0.16f + lean * 0.007f + Mathf.Sin(t * 3f) * 0.02f + Swell;
        for (int i = 0; i < 4; i++)
        {
            _speed += ((want - _tall) * Stiff - _speed * Damping) * dt * 0.25f;
            _tall += _speed * dt * 0.25f;
        }
        _tall = Mathf.Max(Flat * 0.6f, _tall);
        float broad = Melted ? Mathf.Lerp(1.45f, 1f, _tall) : Swell > 0f ? _tall : 1f / Mathf.Sqrt(_tall);
        f.Torso.localScale = new Vector3(broad, _tall, broad);
        f.Body.localPosition += Vector3.up * (Hop * Mathf.Max(0f, step));

        for (int i = 0; i < 2 && _pups[i] != null; i++)
        {
            float side = i * 2 - 1;   // they float: late on every jolt, and turning a little, each in its own time
            _pups[i].localPosition = new Vector3(side * (0.205f + Swell * 0.12f), 0.06f - Mathf.Clamp(_speed * 0.012f, -0.05f, 0.07f), 0.1f);
            _pups[i].localRotation = Quaternion.Euler(0f, 0f, side * 3f + Mathf.Sin(t * 2.1f + i * 2f) * 5f);
        }
        if (!Melted) return;
        f.EyesOpen.gameObject.SetActive(false);
        f.EyesShut.gameObject.SetActive(true);
    }

    // Drops of it thrown about, from at.
    static void Splat(Vector3 at, float tall, int drops, Color color)
    {
        var spray = Spray.Create(0.55f, 9f);
        for (int i = 0; i < drops; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 360f * i / drops, 0f) * Vector3.forward;
            spray.Add(at + way * (0.25f * tall), way * Random.Range(0.6f, 1.5f) + Vector3.up * Random.Range(1f, 2.4f),
                Random.Range(0.1f, 0.2f) * tall, color);
        }
    }

    // A big one's end, by the time since it died: it swells, bursts, and the two inside spring out to either side.
    public static System.Action<float> Burst(Jelly big, float smallSize)
    {
        const float swell = 0.28f, fly = 0.42f, apart = 0.36f;
        var small = new Jelly[2];
        var spots = new Transform[2];
        bool landed = false;
        return since =>
        {
            if (since < 0f) return;
            if (since < swell) { big.Swell = since / swell * 0.18f; return; }
            if (small[0] == null)
            {
                var root = big.Figure.transform;
                Splat(root.position + Vector3.up * (0.4f * root.lossyScale.y), root.lossyScale.y, 9, EarBig);
                for (int i = 0; i < 2; i++)
                {
                    spots[i] = new GameObject("Spot").transform;
                    var jelly = small[i] = new Jelly();
                    BlockFigure.Create(f => jelly.Build(f, false), spots[i], smallSize, "Draft");
                    jelly.Kick(6f);
                }
                root.gameObject.SetActive(false);
            }
            float k = Mathf.Clamp01((since - swell) / fly);
            for (int i = 0; i < 2; i++)
            {
                spots[i].position = new Vector3((i * 2 - 1) * Mathf.Lerp(0.14f, apart, k), 4f * k * (1f - k) * 0.4f + 0.04f * (1f - k), 0f);
                spots[i].localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k * 2f);
                if (k >= 1f && !landed) small[i].Kick(-9f);
            }
            landed |= k >= 1f;
        };
    }

    // A small one's end: down into a puddle, which then fades.
    public static System.Action<float> Melt(Jelly small)
    {
        bool begun = false;
        return since =>
        {
            if (since < 0f) return;
            if (!begun)
            {
                begun = small.Melted = true;
                var root = small.Figure.transform;
                Splat(root.position + Vector3.up * (0.3f * root.lossyScale.y), root.lossyScale.y, 5, Berry);
            }
            if (since > 1.3f) small.Figure.Fade = Mathf.Clamp01(1f - (since - 1.3f) / 0.4f);
        };
    }
}
