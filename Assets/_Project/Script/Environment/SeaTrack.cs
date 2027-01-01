using System.Collections.Generic;
using UnityEngine;

// A smooth way over the water through a few places (x, z), told by how far one has gone along it. What swims looks toward -z at no turn.
public sealed class SeaTrack
{
    const int Steps = 12;   // from one place to the next

    readonly Vector2[] _spots;
    readonly float[] _gone;

    public float Long => _gone[^1];

    public SeaTrack(IReadOnlyList<Vector2> places)
    {
        Vector2 P(int i) => places[Mathf.Clamp(i, 0, places.Count - 1)];
        _spots = new Vector2[(places.Count - 1) * Steps + 1];
        for (int i = 0; i < _spots.Length; i++)
        {
            int n = i / Steps;
            float t = i % Steps / (float)Steps;
            Vector2 a = P(n - 1), b = P(n), c = P(n + 1), d = P(n + 2);
            _spots[i] = .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }
        _gone = new float[_spots.Length];
        for (int i = 1; i < _gone.Length; i++) _gone[i] = _gone[i - 1] + Vector2.Distance(_spots[i - 1], _spots[i]);
    }

    // turn: in radians.
    public (Vector2 at, float turn) At(float gone)
    {
        gone = Mathf.Clamp(gone, 0f, Long - .001f);
        int i = System.Array.BinarySearch(_gone, gone);
        i = Mathf.Clamp(i < 0 ? ~i : i + 1, 1, _gone.Length - 1);
        Vector2 a = _spots[i - 1], b = _spots[i];
        float step = _gone[i] - _gone[i - 1];
        return (Vector2.Lerp(a, b, step > 0f ? (gone - _gone[i - 1]) / step : 0f), Mathf.Atan2(a.x - b.x, a.y - b.y));
    }
}
