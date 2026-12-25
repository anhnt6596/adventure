using System.Collections.Generic;
using UnityEngine;

// What a blow heavy enough to shake the ground leaves on it: the paving broken where it lies, cracks running through it and
// its pieces a little out of level, the stones themselves still seen between. No two alike. It opens in a blink, lies there
// a moment, then fades. For any such skill: Show it where the blow lands. It stops where the ground does, so none of it
// hangs over the water beside a bridge.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GroundScar : MonoBehaviour
{
    const float OpenTime = 0.09f, HoldTime = 1.6f, FadeTime = 2.6f;
    const float Lift = 0.05f;                    // clear of the paving's highest stones
    const int Sides = 28;                        // of the bruise
    // Warm, as the stone and earth of the islands are.
    static readonly Color Dark = new Color(0.25f, 0.13f, 0.09f, 0.92f), Burnt = new Color(0.36f, 0.19f, 0.11f, 0.34f);
    static readonly Color Lit = new Color(1f, 0.93f, 0.78f, 0.6f);         // the edge of a crack the sun falls on
    static readonly Color Pale = new Color(0.9f, 0.76f, 0.57f), Stone = new Color(0.7f, 0.5f, 0.34f);   // a chip, its top and its side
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

    // Under something long brought down flat, from one end of it to the other: the ground broken as long and as wide as it,
    // cracks running out all round that, so far to each side.
    public static void Show(Vector3 from, Vector3 to, float wide, float cracks)
    {
        from.y = to.y = 0f;
        Vector3 at = (from + to) * 0.5f;
        if (Open(at) is GroundScar scar) DrawLong(scar._mesh, at, (to - from) * 0.5f, wide * 0.5f, cracks);
    }

    // Under a blow that breaks the ground all round it, out to the edge of what it hurts. radius: that edge.
    public static void Shatter(Vector3 at, float radius)
    {
        at.y = 0f;
        if (Open(at) is GroundScar scar) DrawShatter(scar._mesh, at, radius);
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

    static float Sign => Random.value < 0.5f ? -1f : 1f;
    static Vector3 Aside(Vector3 way) => new Vector3(way.z, 0f, -way.x);

    // One small and hard.
    static void Draw(Mesh mesh, Vector3 at, float radius)
    {
        Clear();
        float wide = radius * 0.022f;
        radius *= 0.8f;                              // its arms run on from there
        var swell = Swell();
        Stain(at, angle => Way(angle) * (radius * swell(angle) * Random.Range(1.05f, 1.2f)));
        Shatter(at, (angle, share) => Way(angle) * (radius * swell(angle) * share), 7, wide, new Vector2(0.3f, 0.5f), new Vector2(0.34f, 0.5f), radius);
        Fill(mesh);
    }

    // The ground pressed in under it, the stones still there, and broken all along the line it came down on, not from one
    // spot: a crooked break the length of it, and others from that out to its sides. Those lean, some stop short, and the
    // two sides do not match: set evenly across from each other they look like tiles.
    static void DrawLong(Mesh mesh, Vector3 at, Vector3 half, float wide, float cracks)
    {
        const int parts = 6;
        Clear();
        float length = half.magnitude, line = cracks * 0.066f;
        Vector3 ahead = half / length, right = Aside(ahead);
        Stain(at, angle =>
        {
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle), square = Mathf.Lerp(1f, 1f / Mathf.Max(Mathf.Abs(s), Mathf.Abs(c)), 0.7f);
            float more = cracks * Random.Range(0.7f, 0.95f);
            return right * (s * square * (wide + more)) + ahead * (c * square * (length + more));
        });

        Vector3 Spot(float across, float along) => Ground(at, right * (wide * across) + ahead * (length * Mathf.Clamp(along, -1f, 1f)));
        var bumps = new float[24];
        for (int i = 0; i < bumps.Length; i++) bumps[i] = Random.Range(-0.05f, 0.05f);
        Vector3 Edge(float angle)
        {
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle), on = Mathf.Repeat(angle / (Mathf.PI * 2f), 1f) * bumps.Length;
            int k = (int)on % bumps.Length;
            float far = (1f + Mathf.Lerp(bumps[k], bumps[(k + 1) % bumps.Length], on - (int)on)) * Mathf.Lerp(1f, 1f / Mathf.Max(Mathf.Abs(s), Mathf.Abs(c)), 0.8f);
            return Ground(at, right * (s * far * wide) + ahead * (c * far * length));
        }
        Dent(Edge, right / (wide * wide), ahead / (length * length), wide * 0.36f);

        // A few short ones along its edge: it is the light on it that shows it pressed in.
        const int strokes = 3;
        const float bit = Mathf.PI * 2f / 26f;
        float from = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < strokes; i++)
        {
            float angle = from + Mathf.PI * 2f / strokes * (i + Random.Range(-0.25f, 0.25f));
            Nodes.Clear();
            for (int k = Random.Range(2, 5); k >= 0; k--) Nodes.Add(Edge(angle + k * bit));
            Lay(line * Random.Range(0.5f, 0.8f), 0f);
        }

        var spine = new Vector3[parts + 1];
        float turn = Sign;
        for (int i = 0; i <= parts; i++, turn = -turn)
            spine[i] = Spot(turn * Random.Range(0.06f, 0.3f), -1f + 2f * (i + (i % parts == 0 ? 0f : Random.Range(-0.3f, 0.3f))) / parts);

        float fuller = Sign;
        for (int side = -1; side <= 1; side += 2)
        {
            int count = side == fuller ? 4 : 3;
            float lean = Random.Range(-0.25f, 0.25f);
            Vector3 foot0 = default, bend0 = default, end0 = default;
            for (int i = 0; i < count; i++)
            {
                float step = Mathf.Clamp01((i + 0.5f + Random.Range(-0.3f, 0.3f)) / count) * parts, thick = line * Random.Range(0.6f, 1.1f);
                int k = Mathf.Min((int)step, parts - 1);
                bool whole = Random.value < 0.75f;
                Vector3 foot = Vector3.Lerp(spine[k], spine[k + 1], step - k);
                Vector3 end = Spot(side * (whole ? Random.Range(0.95f, 1.04f) : Random.Range(0.5f, 0.7f)), Vector3.Dot(foot, ahead) / length + lean + Random.Range(-0.17f, 0.17f));
                Break(foot, end, 0.22f, thick, thick * 0.65f);
                Vector3 bend = Nodes[1], way = end - foot;
                if (Random.value < 0.5f) Crack(at, end, Mathf.Atan2(way.x, way.z) + Random.Range(-0.35f, 0.35f), cracks * (whole ? Random.Range(0.35f, 0.85f) : Random.Range(0.3f, 0.5f)), thick * 0.65f, 4);
                if (i > 0)
                {
                    Piece(foot0, foot, end0, end);
                    bool outward = Random.value < 0.5f;
                    if (Random.value < 0.85f) Break(outward ? bend0 : end0, outward ? end : bend, 0.18f, line * Random.Range(0.4f, 0.7f), line * Random.Range(0.35f, 0.6f));
                }
                (foot0, bend0, end0) = (foot, bend, end);
            }
        }
        Nodes.Clear();
        Nodes.AddRange(spine);
        Lay(line * 1.2f, line * 1.2f);
        for (int i = 0; i <= parts; i += parts)
        {
            float on = Mathf.Atan2(ahead.x, ahead.z) + (i == 0 ? Mathf.PI : 0f);
            Crack(at, spine[i], on + Random.Range(-0.2f, 0.2f), cracks * Random.Range(0.8f, 1.15f), line * 1.2f, 4);
            Crack(at, spine[i], on + Sign * Random.Range(0.6f, 1.1f), cracks * Random.Range(0.5f, 0.8f), line * 0.75f, 4);
        }
        Seams(line);
        Fill(mesh);
    }

    static void DrawShatter(Mesh mesh, Vector3 at, float radius)
    {
        Clear();
        var swell = Swell();
        Stain(at, angle => Way(angle) * (radius * swell(angle) * Random.Range(1.1f, 1.24f)));
        Shatter(at, (angle, share) => Way(angle) * (radius * swell(angle) * share), 10, radius * 0.02f, new Vector2(0.14f, 0.3f), new Vector2(0.17f, 0.34f), radius);
        Chips(at, radius);
        Fill(mesh);
    }

    // How far the edge swells out or draws in on its way round, so that it is no circle.
    static System.Func<float, float> Swell()
    {
        float a = Random.value * 6.28f, b = Random.value * 6.28f, c = Random.value * 6.28f;
        return angle => 1f + 0.055f * Mathf.Sin(2f * angle + a) + 0.045f * Mathf.Sin(3f * angle + b) + 0.03f * Mathf.Sin(7f * angle + c);
    }

    // Crooked arms from the middle out past the edge, and the ground between each two of them broken across, in pieces that
    // grow outward; nowhere at the same distance, or it looks like a web.
    // spot: the place that way, at that share of the way to the edge. first, step: how far out the first break across lies
    // and how far on the next ones, in such shares. reach: a radius, a share of which its arms run on past the edge.
    static void Shatter(Vector3 at, System.Func<float, float, Vector3> spot, int arms, float wide, Vector2 first, Vector2 step, float reach)
    {
        const int bends = 6;
        var arm = new Vector3[arms, bends + 1];
        float turn = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < arms; i++)
        {
            float straight = turn + Mathf.PI * 2f / arms * (i + Random.Range(-0.3f, 0.3f)), side = Sign;
            for (int k = 1; k <= bends; k++, side = -side)
            {
                float angle = straight + side * Random.Range(0.04f, 0.15f);
                arm[i, k] = Ground(at, spot(angle, (float)k / bends));
            }
        }
        Vector3 On(int i, float share)
        {
            float on = Mathf.Min(share, 0.9999f) * bends;
            int k = (int)on;
            return Vector3.Lerp(arm[i % arms, k], arm[i % arms, k + 1], on - k);
        }

        for (int i = 0; i < arms; i++)
        {
            float from0 = 0f, from1 = 0f, far = Random.Range(first.x, first.y);
            for (bool last = false; !last; far += Random.Range(step.x, step.y))
            {
                last = far > 0.86f;
                float to0 = last ? Random.Range(0.88f, 1f) : far + Random.Range(-0.07f, 0.07f), to1 = last ? Random.Range(0.88f, 1f) : far + Random.Range(-0.07f, 0.07f);
                Vector3 a = On(i, to0), b = On(i + 1, to1);
                Piece(On(i, from0), On(i + 1, from1), a, b);
                if (!last || Random.value < 0.6f)
                {
                    Break(a, b, 0.2f, wide * Random.Range(0.45f, 0.95f), wide * Random.Range(0.45f, 0.95f));
                    Vector3 bend = Nodes[1];
                    if (!last && far > 0.35f && Random.value < 0.6f)
                        Crack(at, bend, Mathf.Atan2(bend.x, bend.z) + Random.Range(-0.4f, 0.4f), bend.magnitude * Random.Range(0.18f, 0.32f), wide * 0.7f, 3);
                }
                from0 = to0;
                from1 = to1;
            }
            Nodes.Clear();
            for (int k = 0; k <= bends; k++) Nodes.Add(arm[i, k]);
            Lay(wide * 0.75f, wide * 1.05f);
            Vector3 tip = arm[i, bends];
            Crack(at, tip, Mathf.Atan2(tip.x, tip.z), reach * (i % 2 == 0 ? Random.Range(0.2f, 0.36f) : Random.Range(0.06f, 0.14f)), wide * 1.05f, 4);
        }
        Seams(wide);
    }

    // Bits broken off, lying about.
    static void Chips(Vector3 at, float radius)
    {
        const int chips = 14;
        var rim = new Vector3[5];
        for (int i = 0; i < chips; i++)
        {
            float size = radius * Random.Range(0.02f, 0.045f);
            Vector3 spot = Way(Random.value * Mathf.PI * 2f) * (radius * Random.Range(0.1f, 1.12f));
            if (!BattleWorld.Walkable(at + spot)) continue;
            for (int k = 0; k < rim.Length; k++) rim[k] = spot + Way(Mathf.PI * 2f * k / rim.Length + i) * (size * Random.Range(0.75f, 1.15f));
            Slab(rim, spot, Sunward * (size * -0.5f), new Color(Dark.r, Dark.g, Dark.b, 0.5f));
            Slab(rim, spot, Vector3.zero, Stone);
            for (int k = 0; k < rim.Length; k++) rim[k] = Vector3.Lerp(spot, rim[k], 0.62f);
            Slab(rim, spot, Sunward * (size * 0.2f), Pale);
        }
    }

    // As far that way as there is ground.
    static Vector3 Ground(Vector3 at, Vector3 off)
    {
        for (int i = 0; i < 20 && !BattleWorld.Walkable(at + off); i++) off *= 0.9f;
        return off;
    }

    // The ground darker round the middle, fading out to that edge.
    static void Stain(Vector3 at, System.Func<float, Vector3> edge)
    {
        int middle = Point(Vector3.zero, Burnt);
        for (int i = 0; i < Sides; i++)
        {
            Point(Ground(at, edge(Mathf.PI * 2f * i / Sides)), new Color(Burnt.r, Burnt.g, Burnt.b, 0f));
            Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % Sides);
        }
    }

    // Ground pressed in as far as that edge: a little darker all over, the wall toward the sun in the dark and the one across
    // from it lit. across, along: how the edge lies, each its way over the square of its half length.
    static void Dent(System.Func<float, Vector3> edge, Vector3 across, Vector3 along, float wall)
    {
        const int parts = 48;
        const float floor = 0.2f, dark = 0.55f, shine = 0.6f;
        Color Shade(Color of, float much) => new Color(of.r, of.g, of.b, much);
        Vector3 wide = across.normalized, ahead = along.normalized;
        int middle = Point(Vector3.zero, Shade(Dark, floor));
        for (int i = 0; i < parts; i++)
        {
            Vector3 rim = edge(Mathf.PI * 2f * i / parts);
            Vector3 way = (across * Vector3.Dot(rim, wide) + along * Vector3.Dot(rim, ahead)).normalized, foot = rim - way * wall;
            float sun = Vector3.Dot(way, Sunward);
            Color side = sun > 0f ? Shade(Dark, floor + dark * sun) : Shade(Lit, -shine * sun);
            Point(foot, Shade(Dark, floor));
            Point(foot, Shade(side, sun > 0f ? floor : 0f));
            Point(rim, side);
            int a = middle + 1 + i * 3, b = middle + 1 + (i + 1) % parts * 3;
            Triangle(middle, a, b);
            Quad(a + 1, a + 2, b + 1, b + 2);
        }
    }

    // A piece of broken ground, its near side from a to b, its far one from c to d. It lies a little askew: its far side has
    // more of the sun, or less.
    static void Piece(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float light = Vector3.Dot((c + d).normalized, Sunward) * 0.3f + Random.Range(-0.7f, 0.7f);
        Color tint = light > 0f ? new Color(Lit.r, Lit.g, Lit.b, 0.36f * light) : new Color(Dark.r, Dark.g, Dark.b, -0.42f * light);
        Color faint = new Color(tint.r, tint.g, tint.b, tint.a * 0.3f);
        Quad(Point(a, faint), Point(c, tint), Point(b, faint), Point(d, tint));
    }

    // A break from there to there with one bend in it, off the straight by up to that share of its length.
    static void Break(Vector3 from, Vector3 to, float bent, float wide, float thenWide)
    {
        Vector3 way = to - from;
        Nodes.Clear();
        Nodes.Add(from);
        Nodes.Add(from + way * Random.Range(0.35f, 0.65f) + Aside(way) * Random.Range(-bent, bent));
        Nodes.Add(to);
        Lay(wide, thenWide);
    }

    // A crooked line from there out to a point, as far as there is ground. Leaves its bends in Nodes.
    static void Crack(Vector3 at, Vector3 from, float angle, float length, float wide, int bends)
    {
        Nodes.Clear();
        Nodes.Add(from);
        float side = Sign;
        for (int i = 0; i < bends; i++, side = -side)
        {
            Vector3 next = Nodes[i] + Way(angle + side * Random.Range(0.2f, 0.55f)) * (length / bends * Random.Range(0.8f, 1.2f));
            if (!BattleWorld.Walkable(at + next)) break;
            Nodes.Add(next);
        }
        Lay(wide, 0f);
    }

    // A line along the Nodes, half as wide as that to each side at its start and at its end.
    static void Lay(float wide, float thenWide)
    {
        int last = Nodes.Count - 1;
        if (last <= 0) return;
        Path.Clear();
        for (int i = 0; i <= last; i++)
        {
            Vector3 aside = Aside((Nodes[Mathf.Min(i + 1, last)] - Nodes[Mathf.Max(i - 1, 0)]).normalized) * Mathf.Lerp(wide, thenWide, (float)i / last);
            Path.Add((Nodes[i] - aside, Nodes[i] + aside));
        }
        Lines.Add(Path.ToArray());
    }

    // All the lines laid: the edges the sun falls on, then the dark in them.
    static void Seams(float wide)
    {
        foreach (var line in Lines) Strip(line, Sunward * (wide * 0.8f), Lit);
        foreach (var line in Lines) Strip(line, Vector3.zero, Dark);
    }

    static void Slab(Vector3[] rim, Vector3 middle, Vector3 off, Color color)
    {
        for (int i = 0; i < rim.Length; i++) Triangle(Point(middle + off, color), Point(rim[i] + off, color), Point(rim[(i + 1) % rim.Length] + off, color));
    }

    static void Strip((Vector3 left, Vector3 right)[] line, Vector3 off, Color color)
    {
        int first = Points.Count;
        foreach (var (left, right) in line)
        {
            Point(left + off, color);
            Point(right + off, color);
        }
        for (int i = first; i + 3 < Points.Count; i += 2) Quad(i, i + 2, i + 1, i + 3);
    }

    static int Point(Vector3 at, Color color)
    {
        Points.Add(at);
        Colors.Add(color.linear);
        return Points.Count - 1;
    }

    static void Quad(int a, int b, int c, int d)
    {
        Triangle(a, b, c);
        Triangle(c, b, d);
    }

    static void Triangle(int a, int b, int c)
    {
        Triangles.Add(a);
        Triangles.Add(b);
        Triangles.Add(c);
    }
}
