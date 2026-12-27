using UnityEngine;

// The jelly dogs: a glossy block with its corners taken off, that wobbles at everything it does. The big one bursts into
// two small ones, the same but for their size; a small one melts into a puddle. For its skill the big one leaps up and
// comes down flat with its whole body.
sealed class JellyDog
{
    static readonly Color Pink = new Color(1f, 0.13f, 0.36f), PinkLight = new Color(1f, 0.25f, 0.46f), PinkEar = new Color(0.68f, 0.02f, 0.17f);
    static readonly Color Gloss = new Color(1f, 0.93f, 0.95f);
    static readonly Color Muzzle = new Color(1f, 0.82f, 0.8f);
    static readonly Color Ink = new Color(0.04f, 0.015f, 0.03f);

    // The body as a spring: how tall it stands against its usual, broader as it gets lower.
    const float Stiff = 900f, Damping = 13f, Flat = 0.13f;
    const float Hop = 0.24f;                          // how high it leaps at each step, in body heights
    const float Sway = 2.2f;                          // from side to side, in degrees
    const float PuddleTime = 1.3f, SoakTime = 0.4f;   // lies melted, then fades
    float _tall = 1f, _speed;
    BlockFigure _figure;

    // The leap, in seconds into it: at its top, starting down, on the ground, over. And how high, in body heights.
    const float TopAt = 0.27f, DropAt = 0.37f, LandAt = 0.6f, LeapEnds = 1.35f, LeapHigh = 1.25f;
    const float Rising = 0.3f, Dropping = 0.2f;       // drawn out by, on the way up and down
    const float LeapJolt = 7f;
    // Come down it is pressed flat, against its usual height, so fast, and stays so till it springs back.
    const float Pressed = 0.25f, PressSpeed = 20f, PressTime = 0.13f;
    float _leap = -1f;
    System.Action<int, int> _beat;

    public static void BuildBig(BlockFigure f) => new JellyDog().Build(f, true);
    public static void BuildSmall(BlockFigure f) => new JellyDog().Build(f, false);

    void Build(BlockFigure f, bool big)
    {
        _figure = f;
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
            Block(f, f.Torso, new Vector3(0.94f, 0.88f, 0.74f), eyes: 0.54f);
            f.Swelling = Burst;
            f.Busy = () => _leap >= 0f;
            f.CallOff = () => _leap = -1f;
            f.Cast = beat =>
            {
                (_beat, _leap) = (beat, 0f);
                _speed += LeapJolt;
            };
        }
        else
        {
            Block(f, f.Torso, new Vector3(0.88f, 0.86f, 0.74f), eyes: 0.54f);
            f.Ending = Melt;
        }
        f.Posing = Pose;
        f.Jolt = speed => _speed += speed;
    }

    static void Block(BlockFigure f, Transform on, Vector3 size, float eyes)
    {
        const float corner = 0.17f, low = 0.2f;   // the corners taken off; the light gathered along its foot
        float side = size.x * 0.5f, front = size.z * 0.5f, x = size.x, y = size.y, z = size.z;
        void Part(float cx, float cy, float cz, float w, float h, float d, Color c, bool shadow = false) =>
            f.Box(on, new Vector3(cx, cy, cz), new Vector3(w, h, d), c, shadow: shadow);
        Part(0f, (y + low - corner * 0.5f) * 0.5f, 0f, x, y - low - corner * 0.5f, z - corner, Pink, true);
        Part(0f, (y + low - corner * 0.5f) * 0.5f, 0f, x - corner, y - low - corner * 0.5f - 0.006f, z, Pink, true);
        Part(0f, (y + low) * 0.5f, 0f, x - corner, y - low, z - corner, Pink, true);
        Part(0f, low * 0.5f + 0.01f, 0f, x + 0.06f, low, z - corner + 0.06f, PinkLight, true);
        Part(0f, low * 0.5f + 0.007f, 0f, x - corner + 0.06f, low, z + 0.06f, PinkLight, true);

        // The light on it: a corner's worth on top, bars down the front and behind, one along each side.
        Part(-side + 0.22f, y, front - 0.15f, 0.2f, 0.024f, 0.06f, Gloss);
        Part(-side + 0.15f, y, front - 0.24f, 0.06f, 0.024f, 0.14f, Gloss);
        Part(-side + 0.15f, y, front - 0.38f, 0.06f, 0.024f, 0.06f, Gloss);
        Part(-side + 0.125f, y - 0.19f, front, 0.06f, 0.18f, 0.024f, Gloss);
        Part(-side + 0.125f, y - 0.34f, front, 0.06f, 0.06f, 0.024f, Gloss);
        Part(side - 0.2f, y - 0.14f, -front, 0.2f, 0.065f, 0.024f, Gloss);
        Part(side - 0.36f, y - 0.14f, -front, 0.06f, 0.065f, 0.024f, Gloss);
        for (int s = -1; s <= 1; s += 2) Part(s * side, y - 0.2f, -front + 0.14f, 0.024f, 0.2f, 0.065f, Gloss);

        var open = f.Pivot("EyesOpen", on, new Vector3(0f, eyes, front));
        for (int s = -1; s <= 1; s += 2)
        {
            f.Box(open, new Vector3(s * 0.19f, 0f, 0.012f), new Vector3(0.11f, 0.16f, 0.04f), Ink, shadow: false);
            f.Box(open, new Vector3(s * 0.19f - 0.022f, 0.04f, 0.034f), new Vector3(0.04f, 0.045f, 0.012f), Gloss, shadow: false);
            f.Box(on, new Vector3(s * (side + 0.045f), y - 0.17f, 0.06f), new Vector3(0.11f, 0.36f, 0.26f), PinkEar, new Vector3(0f, 0f, s * 14f));
        }
        f.Box(on, new Vector3(0f, eyes - 0.13f, front + 0.03f), new Vector3(0.26f, 0.14f, 0.09f), Muzzle, shadow: false);
        f.Box(on, new Vector3(0f, eyes - 0.075f, front + 0.08f), new Vector3(0.1f, 0.06f, 0.03f), Ink, shadow: false);
        var shut = f.Pivot("EyesShut", on, new Vector3(0f, eyes, front));
        for (int s = -1; s <= 1; s += 2)
            f.Box(shut, new Vector3(s * 0.19f, 0f, 0.012f), new Vector3(0.15f, 0.04f, 0.04f), Ink, new Vector3(0f, 0f, s * 16f), shadow: false);
        shut.gameObject.SetActive(false);
        f.EyesOpen = open;
        f.EyesShut = shut;
    }

    void Pose(BlockFigure f)
    {
        // One leap to a full step cycle: crouched for its first half, in the air for the other.
        float step = Mathf.DeltaAngle(0f, f.LegL.localEulerAngles.x) / BlockFigure.LegSwing;
        float lean = Mathf.DeltaAngle(0f, f.Torso.localEulerAngles.x);
        float want = 1f + step * 0.16f + lean * 0.007f + Mathf.Sin(Time.time * 3f) * 0.045f, up = Hop * Mathf.Max(0f, step);
        if (_leap >= 0f) Leap(ref want, ref up);
        if (_leap >= LandAt && _leap < LandAt + PressTime) (_tall, _speed) = (Mathf.MoveTowards(_tall, Pressed, PressSpeed * Time.deltaTime), 0f);
        else Spring(want);
        Stand(1f / Mathf.Sqrt(_tall));
        f.Torso.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * Mathf.PI) * Sway);
        f.Body.localPosition += Vector3.up * up;
    }

    void Leap(ref float want, ref float up)
    {
        float before = _leap;
        _leap += Time.deltaTime;
        // Laid over the hop it may be in the middle of. Up fast and slowing, a moment at the top, down faster and faster.
        float rise = Mathf.Clamp01(_leap / TopAt), drop = Mathf.InverseLerp(DropAt, LandAt, _leap);
        if (_leap < LandAt)
        {
            want += Rising * (1f - rise) + Dropping * drop;
            up += LeapHigh * (1f - (1f - rise) * (1f - rise)) * (1f - drop * drop);
        }
        bool shut = drop > 0.3f && _leap < LandAt + 0.25f;
        _figure.EyesOpen.gameObject.SetActive(!shut);
        _figure.EyesShut.gameObject.SetActive(shut);
        if (before < LandAt && _leap >= LandAt)
        {
            Splat(0.15f, 8, Pink);
            _beat?.Invoke(0, 1);
        }
        if (_leap >= LeapEnds) _leap = -1f;
    }

    void Spring(float want)
    {
        const int steps = 4;
        float dt = Time.deltaTime / steps;
        for (int i = 0; i < steps; i++)
        {
            _speed += ((want - _tall) * Stiff - _speed * Damping) * dt;
            _tall += _speed * dt;
        }
        _tall = Mathf.Max(Flat * 0.6f, _tall);
    }

    void Stand(float broad) => _figure.Torso.localScale = new Vector3(broad, _tall, broad);

    // Drops of it thrown about.
    void Splat(float up, int drops, Color color)
    {
        var root = _figure.transform;
        float tall = root.lossyScale.y;
        Vector3 at = root.position + Vector3.up * (up * tall);
        var spray = Spray.Create(0.55f, 9f);
        for (int i = 0; i < drops; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 360f * i / drops, 0f) * Vector3.forward;
            spray.Add(at + way * (0.25f * tall), way * Random.Range(0.6f, 1.5f) + Vector3.up * Random.Range(1f, 2.4f),
                Random.Range(0.1f, 0.2f) * tall, color);
        }
    }

    // A big one's end.
    void Burst(float k)
    {
        if (k >= 1f) Splat(0.4f, 9, Pink);
    }

    // A small one's end: down into a puddle, which then fades.
    bool _melted;
    bool Melt(float since)
    {
        if (!_melted)
        {
            _melted = true;
            Splat(0.3f, 5, Pink);
            _figure.EyesOpen.gameObject.SetActive(false);
            _figure.EyesShut.gameObject.SetActive(true);
        }
        Spring(Flat);
        Stand(Mathf.Lerp(1.45f, 1f, _tall));
        _figure.Body.localPosition = Vector3.Lerp(_figure.Body.localPosition, Vector3.zero, Time.deltaTime * 12f);
        if (since > PuddleTime) _figure.Fade = Mathf.Clamp01(1f - (since - PuddleTime) / SoakTime);
        return since >= PuddleTime + SoakTime;
    }
}
