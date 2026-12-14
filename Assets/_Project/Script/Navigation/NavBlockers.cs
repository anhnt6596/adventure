using System.Collections.Generic;
using UnityEngine;

// Things standing on walkable ground that bodies cannot pass: a player's walls and buildings. The terrain query knows ground
// and decks; this adds axis-aligned rectangles on top, so the flow fields and point paths route round them and
// can tell when they close a way off completely.
//
// Every field re-sweeps when the set changes. A sweep is tens of thousands of queries, so the re-sweeps are
// spread out: one field per frame takes the budget.
public static class NavBlockers
{
    const float Inflate = 0.2f;   // grows each rect so a gap a body cannot fit through also reads as shut

    static readonly List<Rect> Rects = new List<Rect>();
    static int _budgetFrame = -1;

    public static int Version { get; private set; }

    public static int Add(Vector3 centre, Vector2 size)
    {
        Vector2 half = size * 0.5f + Vector2.one * Inflate;
        Rects.Add(new Rect(centre.x - half.x, centre.z - half.y, half.x * 2f, half.y * 2f));
        Version++;
        return Rects.Count - 1;
    }

    public static void Remove(Vector3 centre)
    {
        for (int i = 0; i < Rects.Count; i++)
            if (Rects[i].center == new Vector2(centre.x, centre.z)) { Rects.RemoveAt(i); Version++; return; }
    }

    public static void Clear()
    {
        Rects.Clear();
        Version++;
    }

    public static bool Contains(Vector3 world)
    {
        var p = new Vector2(world.x, world.z);
        foreach (var r in Rects) if (r.Contains(p)) return true;
        return false;
    }

    // The rect a point stands in, if any: a building is walked up to, so the one holding a goal is not in the way.
    public static bool RectAt(Vector3 world, out Rect rect)
    {
        var p = new Vector2(world.x, world.z);
        foreach (var r in Rects) if (r.Contains(p)) { rect = r; return true; }
        rect = default;
        return false;
    }

    // Does a body of this radius, walking straight from a to b, touch any rect other than one b stands in?
    public static bool Crosses(Vector3 a, Vector3 b, float radius)
    {
        if (Rects.Count == 0) return false;
        var p0 = new Vector2(a.x, a.z);
        var p1 = new Vector2(b.x, b.z);
        foreach (var r in Rects)
        {
            if (r.Contains(p1)) continue;
            var grown = new Rect(r.xMin - radius, r.yMin - radius, r.width + radius * 2f, r.height + radius * 2f);
            if (SegmentHitsRect(p0, p1, grown)) return true;
        }
        return false;
    }

    // One full re-sweep per frame across every field that wants one.
    public static bool TakeRebuildBudget()
    {
        if (_budgetFrame == Time.frameCount) return false;
        _budgetFrame = Time.frameCount;
        return true;
    }

    static bool SegmentHitsRect(Vector2 p0, Vector2 p1, Rect r)
    {
        // Slab test on the segment's parameter range [0, 1].
        float t0 = 0f, t1 = 1f;
        Vector2 d = p1 - p0;
        for (int axis = 0; axis < 2; axis++)
        {
            float o = axis == 0 ? p0.x : p0.y, dir = axis == 0 ? d.x : d.y;
            float min = axis == 0 ? r.xMin : r.yMin, max = axis == 0 ? r.xMax : r.yMax;
            if (Mathf.Abs(dir) < 1e-6f) { if (o < min || o > max) return false; continue; }
            float a = (min - o) / dir, b = (max - o) / dir;
            if (a > b) (a, b) = (b, a);
            t0 = Mathf.Max(t0, a);
            t1 = Mathf.Min(t1, b);
            if (t0 > t1) return false;
        }
        return true;
    }
}
