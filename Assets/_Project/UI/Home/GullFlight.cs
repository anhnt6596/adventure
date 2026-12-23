using UnityEngine;

// The first sight of the island, in one take: behind the ship on her way home; a gull passes over her and the camera goes
// after the gull, the whole island in sight from above, down before the castle, round over the village and out to the
// pier, where she settles on the flagpole; from there the ship is seen coming in, and as she berths the gull
// is off, out of the story. All of it a matter of the second alone.
public static class GullFlight
{
    public const float Seconds = 28.4f;
    const float Perched = 24.5f;      // the second the gull is on her pole and the camera still
    const float Off = 27f;            // the second she leaves it: the ship is in
    const float Berthed = 27f;        // the second the ship is in: the last of her way is seen from the harbour
    const float Run = 150f;           // how far out she starts
    const float Behind = 7.5f, Above = 2.1f;   // the camera, after the gull
    static readonly Vector3 Castle = new(0f, 14f, 0f), Isle = new(4f, 5f, -3f);

    // How far out the ship is: she loses way as she nears the pier.
    public static float Away(float s) => Run * Mathf.Pow(1f - Mathf.Clamp01(s / Berthed), 1.4f);
    static float Ship(float s) => 27.75f + Away(s);

    static readonly Track Gull = new(
        (0f, new Vector3(Ship(0f) + 75f, 15f, -15f)),
        (2.2f, new Vector3(Ship(2.2f) + 24f, 12f, -11f)),
        (3.8f, new Vector3(Ship(3.8f) - 4f, 12f, -10f)),   // over the ship
        (6.2f, new Vector3(75f, 25f, -9f)),                // high, the whole island ahead
        (8.6f, new Vector3(45f, 24f, -15f)),
        (11f, new Vector3(17f, 13f, -21f)),                // past the lighthouse
        (13f, new Vector3(1f, 7.6f, -19f)),                // the pedestal, the castle's front
        (15f, new Vector3(-13f, 8.4f, -13f)),              // the practice yard
        (17f, new Vector3(-20.5f, 11f, -1f)),              // the balloon
        (19f, new Vector3(-13f, 12f, 10f)),                // the school
        (21f, new Vector3(3f, 8.6f, 10.5f)),               // the market road
        (22.7f, new Vector3(17f, 8.5f, 4.5f)),
        (Perched, new Vector3(30f, 3.62f, 5f)));           // the flagpole

    // From her pole out to sea, by the seconds since.
    static readonly Track Leaving = new(
        (0f, new Vector3(30f, 3.62f, 5f)),
        (.9f, new Vector3(35f, 7.5f, 11f)),
        (2.4f, new Vector3(62f, 20f, 44f)));

    static Vector3 Bird(float s) => s < Off ? Gull.At(s) : Leaving.At(s - Off);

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
        float along = Gull.Run(s);
        var eye = Gull.Along(along - Behind) + Vector3.up * Above;
        var look = Vector3.Lerp(Gull.Along(along + 3f), Gull.Along(along + 9f), .5f);
        look = Vector3.Lerp(look, Isle, .6f * Ease(4f, 6.5f, s) * (1f - Ease(8.6f, 11f, s)));
        look = Vector3.Lerp(look, Castle, .42f * Ease(9.5f, 12.5f, s) * (1f - Ease(14f, 16.5f, s)));

        // From the ship to the gull, rising as they part, and from the gull to the harbour.
        float ship = Ship(s), rise = Ease(0f, 4.5f, s), after = Soft(2.2f, 5.2f, s), home = Soft(19.6f, Perched, s);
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
        island.Scout(at, _turn, beat, Ease(24f, Perched, s) * (1f - Ease(Off - .15f, Off + .1f, s)));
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

    // A way through points, each at its second, with no corner in its pace (a cubic spline), at rest at its end; and the
    // same by the distance gone.
    sealed class Track
    {
        const int PerSecond = 30;
        readonly (float at, Vector3 point)[] _stops;
        readonly Vector3[] _pace;
        readonly Vector3[] _points;
        readonly float[] _gone;

        public Track(params (float at, Vector3 point)[] stops)
        {
            _stops = stops;
            int last = stops.Length - 1;
            _pace = new Vector3[last + 1];
            var carry = new float[last + 1];
            _pace[0] = (stops[1].point - stops[0].point) / (stops[1].at - stops[0].at);
            // The pace through each stop that keeps the acceleration unbroken, by elimination down the stops and back.
            for (int i = 1; i < last; i++)
            {
                float before = 1f / (stops[i].at - stops[i - 1].at), after = 1f / (stops[i + 1].at - stops[i].at);
                var pull = 3f * ((stops[i].point - stops[i - 1].point) * (before * before)
                    + (stops[i + 1].point - stops[i].point) * (after * after));
                float whole = 2f * (before + after) - before * carry[i - 1];
                carry[i] = after / whole;
                _pace[i] = (pull - before * _pace[i - 1]) / whole;
            }
            for (int i = last - 1; i > 0; i--) _pace[i] -= carry[i] * _pace[i + 1];

            int steps = Mathf.RoundToInt(stops[last].at * PerSecond);
            _points = new Vector3[steps + 1];
            _gone = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                _points[i] = At(stops[last].at * i / steps);
                if (i > 0) _gone[i] = _gone[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
            }
        }

        public Vector3 At(float s)
        {
            int last = _stops.Length - 1, i = 0;
            s = Mathf.Clamp(s, 0f, _stops[last].at);
            while (i < last - 1 && s >= _stops[i + 1].at) i++;
            float span = _stops[i + 1].at - _stops[i].at, k = (s - _stops[i].at) / span, k2 = k * k, k3 = k2 * k;
            return _stops[i].point * (2f * k3 - 3f * k2 + 1f) + _pace[i] * ((k3 - 2f * k2 + k) * span)
                + _stops[i + 1].point * (3f * k2 - 2f * k3) + _pace[i + 1] * ((k3 - k2) * span);
        }

        // The distance gone by a second, and the point after a distance.
        public float Run(float s)
        {
            float f = Mathf.Clamp01(s / _stops[^1].at) * (_gone.Length - 1);
            int i = Mathf.Min((int)f, _gone.Length - 2);
            return Mathf.Lerp(_gone[i], _gone[i + 1], f - i);
        }

        public Vector3 Along(float gone)
        {
            int i = System.Array.BinarySearch(_gone, Mathf.Clamp(gone, 0f, _gone[^1]));
            if (i >= 0) return _points[i];
            i = Mathf.Clamp(~i, 1, _gone.Length - 1);
            return Vector3.Lerp(_points[i - 1], _points[i], Mathf.InverseLerp(_gone[i - 1], _gone[i], gone));
        }
    }
}
