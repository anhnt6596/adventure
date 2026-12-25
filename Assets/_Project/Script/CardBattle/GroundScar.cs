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
        if (!BattleWorld.Walkable(at)) return;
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
        Draw(scar._mesh, at, radius);
        scar._t = 0f;
        scar.Set(0f);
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

    static void Draw(Mesh mesh, Vector3 at, float radius)
    {
        Points.Clear();
        Colors.Clear();
        Triangles.Clear();
        Lines.Clear();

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

        mesh.Clear();
        mesh.SetVertices(Points);
        mesh.SetColors(Colors);
        mesh.SetTriangles(Triangles, 0);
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
