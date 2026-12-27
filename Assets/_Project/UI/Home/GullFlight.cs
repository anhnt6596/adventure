using UnityEngine;

// The first sight of the island, in one take: behind the ship on her way home; a gull passes over her and the camera goes
// after the gull, the whole island in sight from above, down before the castle, round over the village and out to the
// pier, where she settles on the flagpole; from there the ship is seen coming in, and as she berths the gull
// is off, out of the story. All of it a matter of the second alone.
public static class GullFlight
{
    public const float Seconds = 24.7f;
    const float Perched = 20.8f;      // the second the gull is on her pole and the camera still
    const float Off = 23.3f;          // the second she leaves it: the ship is in
    const float Berthed = 23.3f;      // the second the ship is in: the last of her way is seen from the harbour
    const float Run = 150f;           // how far out she starts
    const float Behind = 7.5f, Above = 2.1f, Ahead = 6f;   // the camera, after the gull, looking along her way
    const float Wheeling = .34f;      // her pace over the island, against that over the sea

    // How far out the ship is: she loses way as she nears the pier.
    public static float Away(float s) => Run * Mathf.Pow(1f - Mathf.Clamp01(s / Berthed), 1.4f);
    static float Ship(float s) => 27.75f + Away(s);

    static readonly Way Gull = new(
        new(300f, 14f, -13f),   // far out, behind the ship
        new(262f, 13.5f, -12.5f),
        new(225f, 13f, -12f),
        new(188f, 13f, -11.5f),
        new(150f, 14f, -11.5f),
        new(118f, 16.5f, -12.5f),
        new(88f, 19f, -14.5f),
        new(62f, 20f, -17f),   // high, the whole island ahead
        new(40f, 19f, -19.2f),
        new(22f, 16.6f, -20.8f),
        new(7f, 14.2f, -21.4f),   // before the castle
        new(-4f, 12.5f, -20.7f),
        new(-13.7f, 11.5f, -17.5f),   // one even turn: the fields, the balloon, the orchard, the school
        new(-19.7f, 11.1f, -9.3f),
        new(-19.7f, 11f, 0.9f),
        new(-13.7f, 10.8f, 9.1f),
        new(-4f, 10.6f, 12f),
        new(5f, 10f, 9.8f),   // the market road
        new(12.5f, 9f, 6.4f),
        new(19.5f, 7.6f, 4.4f),
        new(25.5f, 5.6f, 4.3f),
        new(30f, 3.62f, 5f),   // the flagpole, and at rest there
        new(30f, 3.62f, 5f),
        new(30f, 3.62f, 5f));

    // From her pole out to sea, faster and faster.
    static readonly Way Leaving = new(
        new(30f, 3.62f, 5f), new(30f, 3.62f, 5f), new(30f, 3.62f, 5f), new(35f, 7.5f, 11f), new(46f, 13f, 24f),
        new(62f, 20f, 44f), new(80f, 27f, 66f));

    // Her pace at a second, against that over the sea: slower by degrees as she comes over the island, then down to rest.
    static float Pace(float s) => Mathf.Lerp(1f, Wheeling, Ease(4f, 11.4f, s)) * (1f - Ease(Perched - 4.2f, Perched, s));

    // The share of her way behind her at a second.
    static readonly float[] Gone = Sum(600);

    static float[] Sum(int steps)
    {
        var gone = new float[steps + 1];
        for (int i = 1; i <= steps; i++) gone[i] = gone[i - 1] + Pace((i - .5f) * Perched / steps);
        float whole = gone[steps];
        for (int i = 0; i <= steps; i++) gone[i] /= whole;
        return gone;
    }

    static float Far(float s)
    {
        float at = Mathf.Clamp01(s / Perched) * (Gone.Length - 1);
        int i = Mathf.Min((int)at, Gone.Length - 2);
        return Gull.Length * Mathf.Lerp(Gone[i], Gone[i + 1], at - i);
    }

    static Vector3 Bird(float s) => s < Off ? Gull.Along(Far(s)) : Leaving.Along(12f * (s - Off) * (s - Off));

    // Where it ends: over the harbour steps, the ship at her berth.
    public static readonly DogIsland.View Harbour =
        DogIsland.View.From(new Vector3(11.5f, 11f, 1.5f), new Vector3(27.5f, 2f, -1.2f), 40f);

    public static void Show(DogIsland island, float s)
    {
        island.Moor(Away(s));
        Fly(island, s);
        island.Cut(Camera(s));
    }

    static DogIsland.View Camera(float s)
    {
        // It keeps to her way and looks where she is heading, never aside: a glance off her way and back is felt as a sway.
        float gone = Far(s);
        var eye = Gull.Along(gone - Behind) + Vector3.up * Above;
        var look = Gull.Along(gone + Ahead);

        // From the ship to the gull, rising as they part, and from the gull to the harbour.
        float ship = Ship(s), rise = Ease(0f, 4.3f, s), after = Soft(2.2f, 5.2f, s), home = Soft(Perched - 6.2f, Perched, s);
        eye = Vector3.Lerp(new Vector3(ship + 17f + 7f * rise, 3.6f + 6f * rise, -11.5f + 1.5f * rise), eye, after);
        look = Vector3.Lerp(new Vector3(ship - 9f, 5.5f, -2.5f), look, after);
        return DogIsland.View.From(Vector3.Lerp(eye, Harbour.Eye, home), Vector3.Lerp(look, Harbour.Aim, home),
            Mathf.Lerp(50f, Harbour.Lens, home));
    }

    // Nose along her way, leaning into the turn; she beats her wings a while and glides a while.
    static void Fly(DogIsland island, float s)
    {
        if (s >= Seconds)
        {
            island.DismissScout();
            return;
        }
        Vector3 at = Bird(s), way = Bird(s + .05f) - Bird(s - .05f);
        Vector3 before = at - Bird(s - .3f), next = Bird(s + .3f) - at;
        float level = new Vector2(way.x, way.z).magnitude;
        if (level > .02f)
        {
            float lean = before.magnitude < .05f ? 0f : Mathf.Clamp(Mathf.DeltaAngle(Heading(before), Heading(next)) * 3f, -46f, 46f);
            var turn = Quaternion.Euler(Mathf.Atan2(way.y, level) * Mathf.Rad2Deg * .8f, Heading(way), lean);
            _turn = s < Perched ? turn : Quaternion.Slerp(_turn, turn, Ease(Off - .05f, Off + .5f, s));
        }
        float beat = s < Perched ? Ease(-.2f, .6f, Mathf.Sin(s * 1.1f + 1f)) * Mathf.Sin(s * 9f) : Mathf.Sin(s * 15f);
        island.Scout(at, _turn, beat, Ease(Perched - .5f, Perched, s) * (1f - Ease(Off - .15f, Off + .1f, s)));
    }

    static Quaternion _turn = Quaternion.identity;   // kept once she is still

    static float Heading(Vector3 way) => Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg;   // her nose is at -z

    static float Ease(float from, float to, float s)
    {
        float k = Mathf.InverseLerp(from, to, s);
        return k * k * (3f - 2f * k);
    }

    static float Soft(float from, float to, float s)
    {
        float k = Mathf.InverseLerp(from, to, s);
        return k * k * k * (k * (6f * k - 15f) + 10f);
    }

    // A way led by points, with no corner in its turning (a cubic B-spline: it runs close by them, not through them, but for
    // a point given three times), told by the distance along it.
    sealed class Way
    {
        const int Steps = 32;   // between two points
        readonly Vector3[] _points;
        readonly float[] _gone;

        public float Length => _gone[^1];

        public Way(params Vector3[] led)
        {
            int count = (led.Length - 3) * Steps;
            _points = new Vector3[count + 1];
            _gone = new float[count + 1];
            for (int n = 0; n <= count; n++)
            {
                int i = Mathf.Min(n / Steps, led.Length - 4);
                float k = n / (float)Steps - i, k2 = k * k, k3 = k2 * k, left = 1f - k;
                _points[n] = (led[i] * (left * left * left) + led[i + 1] * (3f * k3 - 6f * k2 + 4f)
                    + led[i + 2] * (-3f * k3 + 3f * k2 + 3f * k + 1f) + led[i + 3] * k3) / 6f;
                if (n > 0) _gone[n] = _gone[n - 1] + Vector3.Distance(_points[n - 1], _points[n]);
            }
        }

        public Vector3 Along(float gone)
        {
            int i = System.Array.BinarySearch(_gone, Mathf.Clamp(gone, 0f, Length));
            if (i >= 0) return _points[i];
            i = Mathf.Clamp(~i, 1, _gone.Length - 1);
            return Vector3.Lerp(_points[i - 1], _points[i], Mathf.InverseLerp(_gone[i - 1], _gone[i], gone));
        }
    }
}
