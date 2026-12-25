using System.Collections.Generic;
using UnityEngine;

// What a blow heavy enough to shake the ground leaves on it: a dark pit, cracks running out of it and a bruise around, no
// two alike. It opens in a blink, lies there a moment, then fades. For any such skill: Show it where the blow lands.
// It stops where the ground does, so none of it hangs over the water beside a bridge.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GroundScar : MonoBehaviour
{
    const float OpenTime = 0.09f, HoldTime = 1.6f, FadeTime = 2.6f;
    const float Lift = 0.05f;                    // clear of the paving's highest stones
    const int Cracks = 9, Bends = 5, Sides = 28;
    // Shares of the radius.
    const float Pit = 0.17f, Wide = 0.036f, Bruise = 0.82f, Shortest = 0.62f, Step = 0.05f;
    static readonly Color Dark = new Color(0.10f, 0.085f, 0.09f, 0.9f), Burnt = new Color(0.12f, 0.09f, 0.08f, 0.5f);
    static readonly Color Bed = new Color(0.27f, 0.19f, 0.14f, 0.92f);     // the floor of a long pit, its near wall in the dark
    static readonly Color Lit = new Color(1f, 0.97f, 0.9f, 0.5f);          // the edge of a crack the sun falls on
    static readonly Vector3 Sunward = new Vector3(0.54f, 0f, 0.84f);       // the side that edge is on

    static readonly LoosePool<GroundScar> Pool = new LoosePool<GroundScar>("GroundScar");
    static readonly int Tint = Shader.PropertyToID("_Color");
    static MaterialPropertyBlock _look;

    static readonly List<Vector3> Points = new List<Vector3>();
    static readonly List<Color> Colors = new List<Color>();
    static readonly List<int> Triangles = new List<int>();
    static readonly List<(Vector3 left, Vector3 right)> Path = new List<(Vector3, Vector3)>();
    static readonly List<(Vector3 left, Vector3 right)[]> Lines = new List<(Vector3, Vector3)[]>();
    static readonly List<Vector3> Nodes = new List<Vector3>();

    Mesh _mesh;
    MeshRenderer _renderer;
    float _t;

    // radius: how far the longest cracks run.
    public static void Show(Vector3 at, float radius)
    {
        at.y = 0f;
        if (Open(at) is GroundScar scar) Draw(scar._mesh, at, radius);
    }

    // Under something long brought down flat, from one end of it to the other: a pit as long and as wide as it, the cracks
    // running out all round that, so far to each side.
    public static void Show(Vector3 from, Vector3 to, float wide, float cracks)
    {
        from.y = to.y = 0f;
        Vector3 at = (from + to) * 0.5f;
        if (Open(at) is GroundScar scar) DrawLong(scar._mesh, at, (to - from) * 0.5f, wide * 0.5f, cracks);
    }

    // Under a blow that caves the ground in: a round hollow in the middle, slabs of ground heaved up all round it, and the
    // ground broken along the edge of what the blow hurts. radius: that edge.
    public static void Crater(Vector3 at, float radius)
    {
        at.y = 0f;
        if (Open(at) is GroundScar scar) DrawCrater(scar._mesh, at, radius);
    }

    static GroundScar Open(Vector3 at)
    {
        if (!BattleWorld.Walkable(at)) return null;
        var scar = Pool.Take(out bool fresh);
        if (fresh)
        {
            scar._mesh = new Mesh { name = "Ground scar" };
            scar.GetComponent<MeshFilter>().sharedMesh = scar._mesh;
            scar._renderer = scar.GetComponent<MeshRenderer>();
            scar._renderer.sharedMaterial = BattleVisual.LineMaterial;   // flat vertex colours, drawn in the order they are added
            scar._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scar._renderer.receiveShadows = false;
            scar._renderer.sortingOrder = -1;                            // under every other effect
        }
        scar.transform.position = at + Vector3.up * Lift;
        scar._t = 0f;
        scar.Set(0f);
        return scar;
    }

    void OnDestroy() => Destroy(_mesh);

    void Update()
    {
        _t += Time.deltaTime;
        if (_t >= OpenTime + HoldTime + FadeTime) Pool.Rest(this);
        else Set(_t);
    }

    void Set(float t)
    {
        float left = 1f - Mathf.Clamp01(t / OpenTime), open = 1f - 0.7f * left * left;
        transform.localScale = new Vector3(open, 1f, open);
        _look ??= new MaterialPropertyBlock();
        _look.SetColor(Tint, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (t - OpenTime - HoldTime) / FadeTime)));
        _renderer.SetPropertyBlock(_look);
    }

    static Vector3 Way(float angle) => new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));

    static void Clear()
    {
        Points.Clear();
        Colors.Clear();
        Triangles.Clear();
        Lines.Clear();
    }

    static void Fill(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(Points);
        mesh.SetColors(Colors);
        mesh.SetTriangles(Triangles, 0);
    }

    const int LongRim = 26, LongSide = 4;         // corners of the pit, and cracks out of each long side
    static void DrawLong(Mesh mesh, Vector3 at, Vector3 half, float wide, float cracks)
    {
        Clear();
        float length = half.magnitude;
        Vector3 ahead = half / length, right = new Vector3(ahead.z, 0f, -ahead.x);
        // A box with its corners rounded off, that much larger all round; a full turn begins straight ahead.
        Vector3 Edge(float angle, float more)
        {
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            return right * (Mathf.Sign(s) * Mathf.Sqrt(Mathf.Abs(s)) * (wide + more)) + ahead * (Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c)) * (length + more));
        }

        int middle = Point(Vector3.zero, Burnt);
        for (int i = 0; i < Sides; i++)
        {
            Vector3 whole = Edge(Mathf.PI * 2f * i / Sides, cracks * Random.Range(0.7f, 0.9f));
            float share = 0f;
            while (share < 1f && BattleWorld.Walkable(at + whole * Mathf.Min(1f, share + Step))) share += Step;
            Point(whole * Mathf.Min(1f, share), new Color(Burnt.r, Burnt.g, Burnt.b, 0f));
            Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % Sides);
        }

        var rim = new Vector3[LongRim];
        for (int i = 0; i < LongRim; i++)
        {
            rim[i] = Ground(at, Edge(Mathf.PI * 2f * i / LongRim, 0f) + right * (wide * Random.Range(-0.12f, 0.12f)) + ahead * (wide * Random.Range(-0.12f, 0.12f)));
        }

        float line = cracks * 0.085f;
        void Out(Vector3 foot, Vector3 way, float far)
        {
            float angle = Mathf.Atan2(way.x, way.z) + Random.Range(-0.3f, 0.3f);
            Crack(at, foot, angle, far, line, 4);
            if (Nodes.Count <= 3) return;
            Crack(at, Nodes[Random.Range(1, 3)], angle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.6f, 0.95f), far * Random.Range(0.4f, 0.55f), line * 0.6f, 3);
        }
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < LongSide; i++)
        {
            float along = Mathf.Lerp(-0.85f, 0.85f, (i + Random.Range(0.2f, 0.8f)) / LongSide);
            Out(ahead * (length * along) + right * (side * wide * 0.8f), right * side + ahead * (along * 0.7f), cracks * (i % 2 == (side > 0 ? 0 : 1) ? Random.Range(0.95f, 1.15f) : Random.Range(0.6f, 0.8f)));
        }
        for (int i = -1; i <= 1; i++)
            Out(ahead * (length * 0.93f) + right * (wide * 0.5f * i), ahead + right * (0.8f * i), cracks * (i == 0 ? 1.05f : 0.8f));
        Out(ahead * (-length * 0.93f), -ahead, cracks * 0.6f);

        Vector3 lip = Sunward * (line * 0.7f);
        foreach (var crack in Lines) Strip(crack, lip, Lit);
        Fan(rim, lip * 1.4f, Lit);
        foreach (var crack in Lines) Strip(crack, Vector3.zero, Dark);
        Fan(rim, Vector3.zero, Dark);
        for (int i = 0; i < LongRim; i++) rim[i] *= 0.84f;
        Fan(rim, Sunward * (wide * 0.12f), Bed);
        Fill(mesh);
    }

    // Shares of the radius.
    const float Hollow = 0.5f, SlabGap = 0.035f;
    const int Slabs = 11, Facets = 22, Stones = 16;
    static readonly float[] Down = { 1f, 0.8f, 0.52f, 0f };                 // the hollow's steps, in shares of it
    static readonly Color Shaded = new Color(0.085f, 0.06f, 0.055f, 0.95f), Sunlit = new Color(0.56f, 0.4f, 0.27f, 0.95f), Deep = new Color(0.19f, 0.13f, 0.1f, 0.95f);
    static readonly Color Pale = new Color(0.78f, 0.7f, 0.58f), Stone = new Color(0.5f, 0.4f, 0.31f);

    static void DrawCrater(Mesh mesh, Vector3 at, float radius)
    {
        Clear();
        float a1 = Random.value * 6.28f, a2 = Random.value * 6.28f, a3 = Random.value * 6.28f;
        // No circle: it swells and draws in on its way round.
        float Round(float angle) => radius * (1f + 0.055f * Mathf.Sin(2f * angle + a1) + 0.045f * Mathf.Sin(3f * angle + a2) + 0.03f * Mathf.Sin(7f * angle + a3));
        Vector3 Spot(float angle, float share) => Ground(at, Way(angle) * (Round(angle) * share));
        float Sun(float angle) => Vector3.Dot(Way(angle), Sunward);          // 1 where what faces the middle has the sun on it

        int middle = Point(Vector3.zero, Burnt);
        for (int i = 0; i < Sides; i++)
        {
            float angle = Mathf.PI * 2f * i / Sides;
            Point(Spot(angle, 0.7f), new Color(Burnt.r, Burnt.g, Burnt.b, 0.34f));
            Point(Spot(angle, Random.Range(1.1f, 1.24f)), new Color(Burnt.r, Burnt.g, Burnt.b, 0f));
            int a = middle + 1 + i * 2, b = middle + 1 + (i + 1) % Sides * 2;
            Triangle(middle, a, b);
            Quad(a, a + 1, b, b + 1);
        }

        var cut = new float[Slabs + 1];
        float turn = Random.value * Mathf.PI * 2f, slice = Mathf.PI * 2f / Slabs, wide = radius * 0.03f;
        for (int i = 0; i < Slabs; i++) cut[i] = turn + slice * (i + Random.Range(-0.27f, 0.27f));
        cut[Slabs] = cut[0] + Mathf.PI * 2f;
        for (int i = 0; i < Slabs; i++)
        {
            // A slab stands up at its far edge: it takes the light or loses it whole, and leaves a gap behind it.
            float from = cut[i] + SlabGap, to = cut[i + 1] - SlabGap, mid = (from + to) * 0.5f, far = Random.Range(0.86f, 1.02f);
            float light = Sun(mid) * 0.75f + Random.Range(-0.35f, 0.35f);
            Color tint = light > 0f ? new Color(Lit.r, Lit.g, Lit.b, 0.3f * light) : new Color(Dark.r, Dark.g, Dark.b, -0.34f * light);
            const int parts = 4;
            int first = Points.Count;
            Path.Clear();
            for (int k = 0; k <= parts; k++)
            {
                float u = (float)k / parts, angle = Mathf.Lerp(from, to, u), edge = far + (k % 2 == 0 ? 0.02f : -0.02f) * Random.Range(0.4f, 1.6f);
                Vector3 rim = Spot(angle, edge);
                Point(Spot(angle, Hollow * 0.95f), new Color(tint.r, tint.g, tint.b, tint.a * 0.35f));
                Point(rim, tint);
                float open = wide * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.06f, 0.94f, u)) * Random.Range(0.8f, 1.3f);
                Path.Add((rim, Ground(at, rim + Way(angle) * (open * 1.7f))));
            }
            for (int k = 0; k < parts; k++) Quad(first + k * 2, first + k * 2 + 1, first + k * 2 + 2, first + k * 2 + 3);
            Lines.Add(Path.ToArray());

            bool runs = i % 2 == 0;                                         // right out past the edge
            float start = Hollow * 0.92f, length = Round(cut[i]) * ((runs ? Random.Range(1.2f, 1.42f) : Random.Range(0.95f, 1.08f)) - start);
            Crack(at, Spot(cut[i], start), cut[i], length, wide * (runs ? 1.15f : 0.8f), 6);
            if (Nodes.Count > 4)
            {
                Vector3 fork = Nodes[Random.Range(3, 5)];
                Crack(at, fork, cut[i] + (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.6f, 1f), length * Random.Range(0.28f, 0.42f), wide * 0.55f, 3);
            }
            // Splits in the slab itself, from its broken edge outward.
            if (Random.value < 0.7f) Crack(at, Spot(Mathf.Lerp(from, to, Random.Range(0.3f, 0.7f)), far), mid, radius * Random.Range(0.14f, 0.28f), wide * 0.6f, 3);
        }
        Vector3 lip = Sunward * (wide * 0.7f);
        foreach (var line in Lines) Strip(line, lip, Lit);
        foreach (var line in Lines) Strip(line, Vector3.zero, Dark);

        // The hollow, in facets going down in steps, each with its own share of the light.
        var ring = new Vector3[Down.Length, Facets];
        for (int s = 0; s < Down.Length; s++)
            for (int i = 0; i < Facets; i++)
                ring[s, i] = Spot(Mathf.PI * 2f * (i + (s % 2) * 0.5f + Random.Range(-0.2f, 0.2f)) / Facets, Hollow * Down[s] * Random.Range(0.94f, 1.06f));
        var brim = new Vector3[Facets];
        for (int i = 0; i < Facets; i++) brim[i] = Ground(at, ring[0, i] * Random.Range(1.02f, 1.15f));
        Fan(brim, Vector3.zero, new Color(Pale.r, Pale.g, Pale.b, 0.92f));
        for (int s = 0; s + 1 < Down.Length; s++)
            for (int i = 0; i < Facets; i++)
            {
                int next = (i + 1) % Facets;
                float sun = Sun(Mathf.PI * 2f * (i + 0.5f) / Facets), steep = s == 0 ? 1f : s == 1 ? 0.7f : 0.2f;
                Color Face() => Color.Lerp(Deep, sun > 0f ? Sunlit : Shaded, Mathf.Clamp01(Mathf.Abs(sun) * steep + Random.Range(-0.1f, 0.1f)));
                bool shifted = s % 2 == 1;
                Vector3 a = ring[s, i], b = ring[s, next], c = ring[s + 1, i], d = ring[s + 1, next];
                if (shifted) { Facet(a, b, d, Face()); Facet(a, d, c, Face()); }
                else { Facet(a, b, c, Face()); Facet(b, d, c, Face()); }
            }

        for (int i = 0; i < Stones; i++)
        {
            float angle = Random.value * Mathf.PI * 2f, size = radius * Random.Range(0.022f, 0.055f);
            Vector3 spot = Way(angle) * (Round(angle) * Random.Range(0.56f, 1.15f));
            if (!BattleWorld.Walkable(at + spot)) continue;
            var side = new Vector3[5];
            for (int k = 0; k < side.Length; k++) side[k] = spot + Way(angle + Mathf.PI * 2f * k / side.Length) * (size * Random.Range(0.75f, 1.15f));
            Slab(side, spot, Sunward * (size * 0.55f), new Color(Dark.r, Dark.g, Dark.b, 0.55f));
            Slab(side, spot, Vector3.zero, Stone);
            for (int k = 0; k < side.Length; k++) side[k] = Vector3.Lerp(spot, side[k], 0.62f);
            Slab(side, spot, Sunward * (size * -0.2f), Pale);
        }
        Fill(mesh);
    }

    // As far that way as there is ground.
    static Vector3 Ground(Vector3 at, Vector3 off)
    {
        for (int i = 0; i < 20 && !BattleWorld.Walkable(at + off); i++) off *= 0.9f;
        return off;
    }

    static void Slab(Vector3[] rim, Vector3 middle, Vector3 off, Color color)
    {
        for (int i = 0; i < rim.Length; i++) Facet(middle + off, rim[i] + off, rim[(i + 1) % rim.Length] + off, color);
    }

    static void Facet(Vector3 a, Vector3 b, Vector3 c, Color color) => Triangle(Point(a, color), Point(b, color), Point(c, color));

    static void Quad(int a, int b, int c, int d)
    {
        Triangle(a, b, c);
        Triangle(c, b, d);
    }

    static void Draw(Mesh mesh, Vector3 at, float radius)
    {
        Clear();
        int middle = Point(Vector3.zero, Burnt);
        for (int i = 0; i < Sides; i++)
        {
            Vector3 way = Way(Mathf.PI * 2f * i / Sides);
            float whole = radius * Bruise * Random.Range(0.85f, 1f), far = 0f;
            while (far < whole && BattleWorld.Walkable(at + way * Mathf.Min(whole, far + radius * Step))) far += radius * Step;
            far = Mathf.Min(far, whole);
            Point(way * far, new Color(Burnt.r, Burnt.g, Burnt.b, Burnt.a * (1f - far / whole)));
            Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % Sides);
        }

        float turn = Random.value * Mathf.PI * 2f, slice = Mathf.PI * 2f / Cracks, wide = radius * Wide;
        var rim = new Vector3[Cracks * 3];
        for (int i = 0; i < Cracks; i++)
        {
            float angle = turn + slice * (i + Random.Range(-0.28f, 0.28f));
            Vector3 way = Way(angle), aside = new Vector3(way.z, 0f, -way.x), foot = way * (radius * Pit * Random.Range(0.85f, 1.2f));
            rim[i * 3] = foot - aside * wide;
            rim[i * 3 + 1] = foot + aside * wide;
            rim[i * 3 + 2] = Way(turn + slice * (i + 0.5f)) * (radius * Pit * Random.Range(0.6f, 0.8f));
            // Every other one is long.
            float length = radius * (i % 2 == 0 ? Random.Range(0.85f, 1f) : Random.Range(Shortest, 0.75f)) - foot.magnitude;
            Crack(at, foot, angle, length, wide, Bends);
            if (Nodes.Count > 3)
            {
                int from = Random.Range(1, 3), side = Random.value < 0.5f ? -1 : 1;
                Crack(at, Nodes[from], angle + side * Random.Range(0.6f, 0.95f), length * Random.Range(0.3f, 0.45f), wide * 0.55f, 3);
            }
        }

        Vector3 lip = Sunward * (wide * 0.7f);
        foreach (var line in Lines) Strip(line, lip, Lit);
        Fan(rim, lip, Lit);
        foreach (var line in Lines) Strip(line, Vector3.zero, Dark);
        Fan(rim, Vector3.zero, Dark);
        Fill(mesh);
    }

    // A crooked line from there out to a point, as far as there is ground. Leaves its bends in Nodes.
    static void Crack(Vector3 at, Vector3 from, float angle, float length, float wide, int bends)
    {
        Nodes.Clear();
        Path.Clear();
        Nodes.Add(from);
        int side = Random.value < 0.5f ? -1 : 1;
        for (int i = 0; i < bends; i++, side = -side)
        {
            Vector3 next = Nodes[i] + Way(angle + side * Random.Range(0.2f, 0.55f)) * (length / bends * Random.Range(0.8f, 1.2f));
            if (!BattleWorld.Walkable(at + next)) break;
            Nodes.Add(next);
        }
        int last = Nodes.Count - 1;
        if (last == 0) return;
        for (int i = 0; i <= last; i++)
        {
            Vector3 way = (Nodes[Mathf.Min(i + 1, last)] - Nodes[Mathf.Max(i - 1, 0)]).normalized;
            if (i == 0) way = Way(angle);
            Vector3 aside = new Vector3(way.z, 0f, -way.x) * (wide * (1f - (float)i / last));
            Path.Add((Nodes[i] - aside, Nodes[i] + aside));
        }
        Lines.Add(Path.ToArray());
    }

    static int Point(Vector3 at, Color color)
    {
        Points.Add(at);
        Colors.Add(color.linear);
        return Points.Count - 1;
    }

    static void Triangle(int a, int b, int c)
    {
        Triangles.Add(a);
        Triangles.Add(b);
        Triangles.Add(c);
    }

    static void Strip((Vector3 left, Vector3 right)[] line, Vector3 off, Color color)
    {
        int first = Points.Count;
        foreach (var (left, right) in line)
        {
            Point(left + off, color);
            Point(right + off, color);
        }
        for (int i = first; i + 3 < Points.Count; i += 2)
        {
            Triangle(i, i + 2, i + 1);
            Triangle(i + 1, i + 2, i + 3);
        }
    }

    static void Fan(Vector3[] rim, Vector3 off, Color color)
    {
        int middle = Point(off, color);
        foreach (var p in rim) Point(p + off, color);
        for (int i = 0; i < rim.Length; i++) Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % rim.Length);
    }
}
