using System.Collections.Generic;
using UnityEngine;

// The cats' first island (levels 1-20) as its mockup builds it (Docs/ui-mockups/cat-island.html), for the Gallery, to
// judge it under the game's own light, shaders and fog. Ported block for block, with the same seeds, so it is the same
// island. Unity units, 1 tile = 2: cell (x, y) covers x*2..x*2+2 by y*2..y*2+2 of CardBattle_L1's 40x40-cell map,
// which starts at the island's origin.
//
// The combat strip, flat at 0, runs from the bridge's foot to the cat base: a cobbled path worn into the grass from the
// bridge to the fort's gate and brick round the fort. Everything else is dressing: terraces climbing toward the sides and the back, a
// village of cats' cottages, a lighthouse, a fishing jetty, the beach, a seabed shallow by the shore and deep at sea.
// The dogs' ship lies at the bridge's foot and can sail in from the fog at the map's edge (Arrive).
public class CatIsland : MonoBehaviour
{
    const float Tile = 2f;
    const float WaterY = -0.72f;        // the ship's waterline (0.2 hold widths below its deck)
    const float TierH = 0.9f;           // one terrace step
    const float ShipWidth = 3.6f;       // the dogs' base, 1.8 tiles
    public const float MapSize = 80f;   // 40 cells
    public const float SeaMargin = 48f; // how far past the map the depth field reaches (past it the sea is open depth)
    public const float ShadowStrength = 0.4f;   // how dark the sun's shadows are on the island (1: the full ambient-only dark)
    public const float EdgeFogMargin = 0f;   // the map's edge fog lies right on the map's border
    public static readonly Vector3 BridgeMiddle = new Vector3(40f, 0f, 41f);
    // Where the battle camera looks: back from the bridge's middle toward the ship (the battle's player base plus its
    // camera lead, as the match works it out).
    public static readonly Vector3 BattleFocus = new Vector3(40f, 0f, 38f);
    // How far inside the map's border the battle camera's view is kept on the island, per side: left (-x), right (+x),
    // behind the ship's stern (-z), toward the cats' house (+z). The camera then pans about 6 either way and back from
    // BattleFocus, as far as before toward the cats.
    public const float CameraInsetLeft = 14f, CameraInsetRight = 23f, CameraInsetStern = 21f, CameraInsetCats = 8f;

    // CardBattle_L1's cells from the bridge's foot to the base, rows 22..26, x 17..22: B brick (build cells), C the
    // base's 2x2, R the road from the bridge to the base's gate, g grass.
    const int CX0 = 17, CX1 = 22, CY0 = 22, CY1 = 26;
    static readonly string[] CombatRows = { "ggRRgg", "BBRRBB", "BBCCBB", "BBCCBB", "BBBBBB" };

    static readonly Color Grass = C(0.49f, 0.76f, 0.35f), Brick = C(0.78f, 0.5f, 0.38f), Road = C(0.72f, 0.7f, 0.66f),
        PathCol = C(0.8f, 0.68f, 0.48f), Dirt = C(0.55f, 0.38f, 0.24f), Cliff = C(0.62f, 0.5f, 0.38f),
        Rock = C(0.58f, 0.56f, 0.54f), RockDark = C(0.44f, 0.43f, 0.43f), Sand = C(0.93f, 0.84f, 0.6f),
        Trunk = C(0.55f, 0.4f, 0.25f), Leaf = C(0.3f, 0.65f, 0.28f),
        LeafDark = C(0.22f, 0.52f, 0.22f), Wood = C(0.52f, 0.34f, 0.2f), WoodDark = C(0.32f, 0.2f, 0.12f),
        CatRed = C(0.86f, 0.27f, 0.24f), CatDark = C(0.6f, 0.16f, 0.15f), Stone = C(0.82f, 0.79f, 0.73f),
        StoneDark = C(0.6f, 0.58f, 0.55f), Fish = C(0.7f, 0.78f, 0.86f), Wall = C(0.95f, 0.88f, 0.74f),
        White = C(0.97f, 0.95f, 0.9f), Glass = C(0.6f, 0.82f, 0.95f), Lamp = C(1f, 0.88f, 0.45f),
        Gold = C(1f, 0.8f, 0.2f), Cream = C(0.98f, 0.93f, 0.85f), Coconut = C(0.45f, 0.32f, 0.18f);
    static readonly Color[] Yarn = { C(0.93f, 0.4f, 0.55f), C(0.45f, 0.6f, 0.95f), C(0.98f, 0.78f, 0.3f) };
    static readonly Color Mortar = C(0.52f, 0.36f, 0.3f);
    static Color C(float r, float g, float b) => new Color(r, g, b);
    // A colour scaled, kept within 0..1 (the mockup's tint).
    static Color Tint(Color c, float k) => new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k));

    static readonly Vector2Int[] Sides = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

    readonly List<Vector2Int> _land = new List<Vector2Int>();
    readonly HashSet<Vector2Int> _landSet = new HashSet<Vector2Int>();
    readonly Dictionary<Vector2Int, int> _tiers = new Dictionary<Vector2Int, int>();
    readonly HashSet<Vector2Int> _onPath = new HashSet<Vector2Int>();
    readonly HashSet<Vector2Int> _used = new HashSet<Vector2Int>();
    readonly List<(int x, int y, int near)> _beach = new List<(int, int, int)>();
    List<Vector2Int> _pathLeft, _pathRight, _pathBack;
    Transform _top, _dressing;
    readonly List<Transform> _flags = new List<Transform>();
    Transform _lampShade, _boat;
    uint _seed = 7;

    // The seabed's depth field: samples every half unit over the sea round the island, only as far as the map's edge
    // field (SeaMargin past the map): beyond it the sea is at its open depth.
    const float SeaX0 = -SeaMargin - 0.5f, SeaZ0 = -SeaMargin - 0.5f, SeaSize = MapSize + 2f * SeaMargin + 1f, SeaStep = 0.5f;
    const int SeaN = (int)(SeaSize / SeaStep);
    // At the land's foot the sand stands BeachTop over the water, sloping under it within BeachWidth; then the shelf.
    const float ChannelDepth = 2.4f, BeachTop = 0.3f, BeachWidth = 4f, OpenDepth = 4.4f, ShelfWidth = 14f;
    // The island's back, which the battle camera never sees: no sand past here (it thins out over the 12 units before),
    // no rocks.
    // Behind the island, which no camera ever sees (it turns, but never round to the back): past the island's back
    // coast, column by column, so each island's own shape decides where that is. No beach and no rocks there.
    // Its back half, past the middle of its land (_backLine), and anything past its back coast.
    Dictionary<int, int> _backRows;
    float _backLine;
    // pastCoast only: just what lies past the back coast, column by column (the seabed: its sides show from the front).
    bool Behind(float x, float z, bool pastCoast = false)
    {
        if (_backRows == null)
        {
            _backRows = new Dictionary<int, int>();
            float sum = 0f;
            foreach (var c in _land)
            {
                _backRows[c.x] = _backRows.TryGetValue(c.x, out int r) ? Mathf.Max(r, c.y) : c.y;
                sum += (c.y + 0.5f) * Tile;
            }
            _backLine = sum / _land.Count;
        }
        if (!pastCoast && z > _backLine) return true;
        // Overlapping the land's edges (its back, and the steps between columns): no strip of seabed left along them.
        foreach (float dx in new[] { 0f, -0.7f, 0.7f })
            if (_backRows.TryGetValue(Mathf.FloorToInt((x + dx) / Tile), out int row) && z >= (row + 1) * Tile - 0.7f) return true;
        return false;
    }
    const float BackDepth = 4.4f;   // behind the island the seabed drops to the open depth right at the land: no sand shows
    const float BackDepthLeft = 3f;  // ...but less on its -x side
    float[] _seaDepth;
    static readonly (float x, float z, float s)[] Islets = { (2f, 56f, 4f), (80f, 72f, 3f) };


    public DogShip Ship { get; private set; }
    // Only the combat strip, the bridge and the base: the dressing hidden.
    public bool CombatOnly { get => !_dressing.gameObject.activeSelf; set => _dressing.gameObject.SetActive(!value); }

    // With art, the island and its sea are that mixed island's (CatIslandMix, as cat-island.html builds it), in the same
    // frame; this class then only docks the ship and plays its arrival. Without, the island is built here as before.
    public static CatIsland Create(Transform parent, IslandRecipe? art = null)
    {
        var go = new GameObject("CatIsland") { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        var island = go.AddComponent<CatIsland>();
        if (art.HasValue) island.Mixed(art.Value);
        else island.Build();
        return island;
    }

    void Mixed(IslandRecipe art)
    {
        _top = Group("Combat");
        _dressing = Group("Dressing");
        CatIslandMix.Create(_dressing, art, fort: false, ship: false);
        DockShip();
    }

    // ---------- the build, in the mockup's order so the seeds lay it out the same ----------

    void Build()
    {
        _top = Group("Combat");
        _dressing = Group("Dressing");
        Shape();
        _pathLeft = Walk(CX0 - 1, 24, -1, 0);
        _pathRight = Walk(CX1 + 1, 24, 1, 0);
        _pathBack = Walk(20, CY1 + 1, 0, 1);
        foreach (var p in new[] { _pathLeft, _pathRight, _pathBack }) foreach (var c in p) _onPath.Add(c);
        Seabed();   // first: the earth under the island goes down to it (no random draws in it)
        Ground();
        foreach (var p in new[] { _pathLeft, _pathRight, _pathBack }) PathStairs(p);
        RockyLip();
        Beach();
        Bridge();
        GatePath();
        BrickFloor();   // the courtyard as a texture; Courtyard() (the bricks as boxes) is kept, unused
        Base();
        Lighthouse();
        Village();
        Jetty();
        Trees();
        BeachDressing();
        SeaRocks();
        IsletsBuild();
        Water();
        Bake();
        DockShip();
    }

    Transform Group(string name)
    {
        var t = new GameObject(name) { layer = gameObject.layer }.transform;
        t.SetParent(transform, false);
        return t;
    }

    // ---------- seeded numbers, as the mockup's ----------

    float Rnd()
    {
        unchecked
        {
            _seed += 0x6D2B79F5u;
            uint t = _seed;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (float)((t ^ (t >> 14)) / 4294967296.0);
        }
    }

    float Range(float a, float b) => a + (b - a) * Rnd();

    static float Hash(int a, int b)
    {
        unchecked
        {
            uint t = (uint)a * 374761393u + (uint)b * 668265263u;
            t = (t ^ (t >> 13)) * 1274126177u;
            t ^= t >> 16;
            return (float)(t / 4294967296.0);
        }
    }

    static float Smooth(float f) => f * f * (3f - 2f * f);

    static float Noise1(float k, int s)
    {
        int i = Mathf.FloorToInt(k);
        float f = Smooth(k - i);
        return Hash(i, s) * (1f - f) + Hash(i + 1, s) * f;
    }

    static float Noise2(float x, float y, int s)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float fx = Smooth(x - i), fy = Smooth(y - j);
        float a = Hash(i * 31 + s, j), b = Hash((i + 1) * 31 + s, j), c = Hash(i * 31 + s, j + 1), d = Hash((i + 1) * 31 + s, j + 1);
        return (a * (1f - fx) + b * fx) * (1f - fy) + (c * (1f - fx) + d * fx) * fy;
    }

    // ---------- boxes ----------

    // A box under parent; takes: a large static surface that takes shadows (Docs/art/RENDER.md, Nhận bóng).
    // A box under parent; takes: a large static surface that takes shadows (Docs/art/RENDER.md, Nhận bóng). casts: off for
    // the flat pieces a centimetre or two thick (path, paving, flagstones); off too for anything small or flat, whose
    // shadow would not show. A box under a pivot that moves is built at once; every other is kept for Bake.
    void Box(Transform parent, Vector3 center, Vector3 size, Color color, bool takes, Vector3 euler = default, bool casts = true)
    {
        if (size.y < 0.05f || Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 0.25f) casts = false;
        foreach (var m in _moving)
            if (parent == m || parent.IsChildOf(m))
            {
                BlockFigure.Cube(parent, center, size, color, euler, shadow: casts, solo: true, takesShadows: takes);
                return;
            }
        _blocks.Add(new Block { Parent = parent, Center = center, Size = size, Euler = euler, Color = color, Casts = casts, Takes = takes });
    }

    // ---------- the static boxes, merged ----------

    // Every static box is merged into one mesh per 16x16-unit square, per group (combat strip, dressing), per whether it
    // casts and takes shadows, and per size: the small ones (cobbles, crates, yarn, stones) on a layer of their own the
    // camera stops drawing past DetailCullDistance, deep in the fog by then. So a square off screen is culled whole,
    // and a few dozen draws stand for thousands of boxes.
    struct Block { public Transform Parent; public Vector3 Center, Size, Euler; public Color Color; public bool Casts, Takes; }
    readonly List<Block> _blocks = new List<Block>();
    readonly List<Transform> _moving = new List<Transform>();   // pivots that move: their boxes are kept apart
    const float ChunkSize = 16f, DetailEdge = 0.6f;
    public const int DetailLayer = 9;                   // an unnamed layer (TagManager), for the small details
    public const float DetailCullDistance = 60f;

    void Bake()
    {
        var buckets = new Dictionary<(Transform, int, int, bool, bool, bool), List<(Matrix4x4, Color)>>();
        var order = new List<(Transform, int, int, bool, bool, bool)>();
        Matrix4x4 toLocal = transform.worldToLocalMatrix;
        foreach (var b in _blocks)
        {
            var m = toLocal * b.Parent.localToWorldMatrix * Matrix4x4.TRS(b.Center, Quaternion.Euler(b.Euler), b.Size);
            Vector3 c = m.GetColumn(3);
            bool detail = Mathf.Max(b.Size.x, Mathf.Max(b.Size.y, b.Size.z)) < DetailEdge;
            // Under the water whole: its shadow would fall on nothing anyone sees.
            bool casts = b.Casts && c.y + m.MultiplyVector(Vector3.up).y * 0.5f > WaterY + 0.05f;
            var key = (b.Parent == _top || b.Parent.IsChildOf(_top) ? _top : _dressing,
                Mathf.FloorToInt(c.x / ChunkSize), Mathf.FloorToInt(c.z / ChunkSize), detail, casts, b.Takes);
            if (!buckets.TryGetValue(key, out var list)) { buckets[key] = list = new List<(Matrix4x4, Color)>(); order.Add(key); }
            list.Add((m, b.Color));
        }
        var shadows = AssetService.Get<Material>("Look/Figure");
        var noShadows = AssetService.Get<Material>("Look/FigureNoShadows");
        foreach (var key in order)
        {
            var (group, cx, cz, detail, casts, takes) = key;
            var mesh = Boxes(buckets[key]);
            mesh.name = $"{group.name} {cx},{cz}{(detail ? " detail" : "")}";
            var go = new GameObject(mesh.name) { layer = detail ? DetailLayer : gameObject.layer };
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = takes ? shadows : noShadows;
            r.shadowCastingMode = casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = takes;
        }
        _blocks.Clear();
    }

    // A unit cube's faces: for each, its normal and two edges across it.
    static readonly (Vector3 n, Vector3 u, Vector3 v)[] Faces =
    {
        (Vector3.right, Vector3.up, Vector3.forward), (Vector3.left, Vector3.up, Vector3.forward),
        (Vector3.up, Vector3.forward, Vector3.right), (Vector3.down, Vector3.forward, Vector3.right),
        (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.right, Vector3.up),
    };

    // The boxes as one mesh: each a unit cube through its matrix, flat-shaded, in its own colour (Game/Figure takes a
    // vertex colour with alpha 1 as the colour itself). Left out, as nothing ever sees it: a face looking (near enough)
    // straight down, as the camera never looks up from under the island. Every other face stays, the back (+z) ones
    // too: a tree, a house or a rock shows its back as the camera turns.
    static Mesh Boxes(List<(Matrix4x4 m, Color color)> boxes)
    {
        int count = boxes.Count;
        var verts = new Vector3[count * 24];
        var normals = new Vector3[count * 24];
        var cols = new Color[count * 24];
        var tris = new int[count * 36];
        int v = 0, t = 0;
        for (int k = 0; k < count; k++)
        {
            Matrix4x4 m = boxes[k].m, nm = m.inverse.transpose;
            Color col = boxes[k].color;
            col.a = 1f;
            foreach (var (n, u0, v0) in Faces)
            {
                Vector3 facing = nm.MultiplyVector(n).normalized;
                if (facing.y < -0.9f) continue;
                // Corners wound so the face looks out along n (Unity: front faces clockwise, normal = (b-a) x (c-a)).
                Vector3 u = u0, w = v0;
                // The corners below run a, a + w, a + u + w, so the face's normal is w x u: make that n.
                if (Vector3.Dot(Vector3.Cross(w, u), n) < 0f) { var s = u; u = w; w = s; }
                Vector3 c = n * 0.5f;
                Vector3 normal = nm.MultiplyVector(n).normalized;
                verts[v] = m.MultiplyPoint3x4(c - u * 0.5f - w * 0.5f);
                verts[v + 1] = m.MultiplyPoint3x4(c - u * 0.5f + w * 0.5f);
                verts[v + 2] = m.MultiplyPoint3x4(c + u * 0.5f + w * 0.5f);
                verts[v + 3] = m.MultiplyPoint3x4(c + u * 0.5f - w * 0.5f);
                for (int i = 0; i < 4; i++) { normals[v + i] = normal; cols[v + i] = col; }
                tris[t++] = v; tris[t++] = v + 1; tris[t++] = v + 2;
                tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 3;
                v += 4;
            }
        }
        System.Array.Resize(ref verts, v);
        System.Array.Resize(ref normals, v);
        System.Array.Resize(ref cols, v);
        System.Array.Resize(ref tris, t);
        var mesh = new Mesh { indexFormat = v > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        FlatMesh.Weld(mesh);
        return mesh;
    }

    static Transform Pivot(Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject("Pivot") { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    // ---------- the island's shape and terraces ----------

    static bool InCombat(int x, int y) => x >= CX0 && x <= CX1 && y >= CY0 && y <= CY1;
    static char CombatCell(int x, int y) => CombatRows[y - CY0][x - CX0];
    static bool IsBridge(int x, int y) => x >= 19 && x <= 20 && y >= 19 && y <= 21;
    bool Land(int x, int y) => _landSet.Contains(new Vector2Int(x, y));

    // Wider than the combat strip, ragged at the coast. u: across, from the base's centre line; v: rows back from the
    // bridge's foot.
    void Shape()
    {
        for (int y = CY0; y <= 44; y++)
            for (int x = 0; x <= 40; x++)
            {
                float u = x + 0.5f - 20f, v = y - CY0;
                float half = v <= 6 ? 7f + v * 0.8f : 11.8f - (v - 6f) * 0.45f;
                float side = u < 0 ? -u - (Noise1(v / 2.5f, 11) - 0.5f) * 3f : u - (Noise1(v / 2.5f, 12) - 0.5f) * 3f;
                float back = 13f + (Noise1((u + 30f) / 3f, 7) - 0.5f) * 4f - Mathf.Pow(Mathf.Abs(u) / 12f, 2f) * 5f;
                if (InCombat(x, y) || (side <= half && v <= back))
                {
                    _land.Add(new Vector2Int(x, y));
                    _landSet.Add(new Vector2Int(x, y));
                }
            }
    }

    // Flat round the combat strip and along the front shore, climbing toward the sides and the back, so the strip sits
    // in a bowl the battle camera looks into.
    int Tier(int x, int y)
    {
        if (!Land(x, y)) return -1;
        var k = new Vector2Int(x, y);
        if (_tiers.TryGetValue(k, out int h)) return h;
        int d = Mathf.Max(Mathf.Max(CX0 - x, 0), Mathf.Max(x - CX1, Mathf.Max(CY0 - y, y - CY1)));
        h = 0;
        if (d > 1 && y - CY0 > 1)
        {
            float score = (d - 1) * 0.45f + Mathf.Max(0, y - CY1) * 0.25f + (Noise2(x / 3.5f, y / 3.5f, 5) - 0.5f) * 1.6f;
            h = Mathf.Clamp(Mathf.FloorToInt(score), 0, 3);
        }
        _tiers[k] = h;
        return h;
    }

    float TopY(int x, int y) => Tier(x, y) * TierH;

    List<Vector2Int> Walk(int x, int y, int dx, int dy)
    {
        var cells = new List<Vector2Int>();
        while (Land(x, y)) { cells.Add(new Vector2Int(x, y)); x += dx; y += dy; }
        return cells;
    }

    // ---------- the land: combat cells under Combat, everything else under Dressing ----------

    // Neighbouring cells of one kind merged into one box (largest rectangles first), so the ground shows no seams.
    static void Merged(List<(Vector2Int c, string kind)> cells, System.Action<Vector2Int, string, int, int> emit)
    {
        var order = new List<string>();
        var groups = new Dictionary<string, HashSet<Vector2Int>>();
        foreach (var (c, kind) in cells)
        {
            if (!groups.TryGetValue(kind, out var g)) { groups[kind] = g = new HashSet<Vector2Int>(); order.Add(kind); }
            g.Add(c);
        }
        foreach (var kind in order)
        {
            var g = groups[kind];
            var done = new HashSet<Vector2Int>();
            bool Free(int x, int y) => g.Contains(new Vector2Int(x, y)) && !done.Contains(new Vector2Int(x, y));
            var sorted = new List<Vector2Int>(g);
            sorted.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            foreach (var c in sorted)
            {
                if (!Free(c.x, c.y)) continue;
                int w = 1;
                while (Free(c.x + w, c.y)) w++;
                int h = 1;
                for (;;)
                {
                    bool ok = true;
                    for (int i = 0; i < w; i++) if (!Free(c.x + i, c.y + h)) { ok = false; break; }
                    if (!ok) break;
                    h++;
                }
                for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) done.Add(new Vector2Int(c.x + i, c.y + j));
                emit(c, kind, w, h);
            }
        }
    }

    void Ground()
    {
        var ground = new List<(Vector2Int, string)>();
        foreach (var c in _land)
        {
            if (InCombat(c.x, c.y))
            {
                char k = CombatCell(c.x, c.y);
                ground.Add((c, "top|0|" + (k == 'B' || k == 'C' ? "brick" : "grass")));
                continue;
            }
            int t = Tier(c.x, c.y);
            ground.Add((c, "dress|" + t + "|" + (_onPath.Contains(c) ? "path" : "grass")));
        }
        Merged(ground, (c, kind, w, h) =>
        {
            var parts = kind.Split('|');
            float y = int.Parse(parts[1]) * TierH;
            Color col = parts[2] == "brick" ? Mortar : parts[2] == "path" ? PathCol : Grass;
            Box(parts[0] == "top" ? _top : _dressing, new Vector3((c.x + w * 0.5f) * Tile, y - 0.05f, (c.y + h * 0.5f) * Tile),
                new Vector3(w * Tile, 0.1f, h * Tile), col, true);
        });
        EarthWalls();
    }

    // The earth under the ground. A cell's wall on each of its four sides (the island's earth walls stand all round it,
    // the back ones too: the user wanted them) goes up from the neighbour's top, or from just under the seabed where
    // the neighbour is water, to its own; none where the neighbour stands as high. No tops
    // (the ground covers them), no bottoms, so nothing inside the island. Two meshes: Cliff (terraces), Dirt (level 0).
    void EarthWalls()
    {
        float EarthTop(int x, int z) => (InCombat(x, z) ? 0 : Tier(x, z)) * TierH - 0.1f;
        var walls = new[] { (new List<Vector3>(), new List<Vector3>(), Cliff, "Cliff"), (new List<Vector3>(), new List<Vector3>(), Dirt, "Dirt") };
        foreach (var c in _land)
        {
            float top = EarthTop(c.x, c.y);
            var (verts, normals, _, _) = walls[top > 0f ? 0 : 1];
            float x0 = c.x * Tile, x1 = x0 + Tile, z0 = c.y * Tile, z1 = z0 + Tile;
            // +x side
            float low = Land(c.x + 1, c.y) ? EarthTop(c.x + 1, c.y) : BedUnder(x1, z0, x1 + 0.5f, z1) - 0.2f;
            if (low < top - 1e-3f)
                Quad(verts, normals, Vector3.right, new Vector3(x1, low, z0), new Vector3(x1, low, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0));
            // -x side (seen when the camera turns)
            low = Land(c.x - 1, c.y) ? EarthTop(c.x - 1, c.y) : BedUnder(x0 - 0.5f, z0, x0, z1) - 0.2f;
            if (low < top - 1e-3f)
                Quad(verts, normals, Vector3.left, new Vector3(x0, low, z1), new Vector3(x0, low, z0), new Vector3(x0, top, z0), new Vector3(x0, top, z1));
            // -z side
            low = Land(c.x, c.y - 1) ? EarthTop(c.x, c.y - 1) : BedUnder(x0, z0 - 0.5f, x1, z0) - 0.2f;
            if (low < top - 1e-3f)
                Quad(verts, normals, Vector3.back, new Vector3(x0, low, z0), new Vector3(x1, low, z0), new Vector3(x1, top, z0), new Vector3(x0, top, z0));
            // +z side (the back)
            low = Land(c.x, c.y + 1) ? EarthTop(c.x, c.y + 1) : BedUnder(x0, z1, x1, z1 + 0.5f) - 0.2f;
            if (low < top - 1e-3f)
                Quad(verts, normals, Vector3.forward, new Vector3(x1, low, z1), new Vector3(x0, low, z1), new Vector3(x0, top, z1), new Vector3(x1, top, z1));
        }
        var mat = AssetService.Get<Material>("Look/Figure");
        foreach (var (verts, normals, color, name) in walls)
        {
            if (verts.Count == 0) continue;
            var tris = new int[verts.Count / 4 * 6];
            for (int q = 0, t = 0; q < verts.Count; q += 4)
            {
                tris[t++] = q; tris[t++] = q + 1; tris[t++] = q + 2;
                tris[t++] = q; tris[t++] = q + 2; tris[t++] = q + 3;
            }
            var col = color; col.a = 1f;
            var cols = new Color[verts.Count];
            for (int i = 0; i < cols.Length; i++) cols[i] = col;
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            FlatMesh.Weld(mesh);
            var go = new GameObject(name) { layer = gameObject.layer };
            go.transform.SetParent(_dressing, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.receiveShadows = true;
        }
    }

    // A wall quad, its corners given so it faces n (Unity: front faces clockwise seen from the front).
    static void Quad(List<Vector3> verts, List<Vector3> normals, Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { var s = b; b = d; d = s; }
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        for (int i = 0; i < 4; i++) normals.Add(n);
    }

    // Steps: n boxes from the low side's floor up toward the high side's top, against the high side's face, disjoint so
    // no two share a face that shows.
    void Stairs(Vector2 face, Vector2Int dir, float lowY, float highY, float width)
    {
        float rise = highY - lowY;
        int n = Mathf.Max(2, Mathf.RoundToInt(rise / 0.3f));
        float depth = Mathf.Min(0.4f, 1.8f / n);
        for (int i = 0; i < n; i++)
        {
            float h = rise * (n - i) / (n + 1), along = (i + 0.5f) * depth;
            Box(_dressing, new Vector3(face.x + dir.x * along, lowY + h / 2f, face.y + dir.y * along),
                new Vector3(dir.x != 0 ? depth : width, h, dir.y != 0 ? depth : width), Stone, true);
        }
    }

    void PathStairs(List<Vector2Int> p)
    {
        for (int i = 1; i < p.Count; i++)
        {
            Vector2Int a = p[i - 1], b = p[i];
            float ha = TopY(a.x, a.y), hb = TopY(b.x, b.y);
            if (Mathf.Approximately(ha, hb)) continue;
            Vector2Int lo = ha < hb ? a : b, hi = ha < hb ? b : a;
            var face = new Vector2((lo.x + hi.x) / 2f * Tile + 1f, (lo.y + hi.y) / 2f * Tile + 1f);
            Stairs(face, lo - hi, Mathf.Min(ha, hb), Mathf.Max(ha, hb), 1.4f);
        }
    }

    // ---------- below the outline: the beach shelf ----------

    // A rocky lip under each water-facing edge; none behind the island (Behind), which is never seen (the random draws
    // still made there).
    void RockyLip()
    {
        var je = _pathRight[_pathRight.Count - 1];
        foreach (var c in _land)
            foreach (var s in Sides)
            {
                if (Land(c.x + s.x, c.y + s.y) || IsBridge(c.x + s.x, c.y + s.y)) continue;
                if (s.x == 1 && c == je) continue;   // none under the jetty's landing
                for (int i = 0; i < 3; i++)
                {
                    float along = (i + 0.5f) / 3f * Tile - 1f + Range(-0.2f, 0.2f);
                    float outward = Range(0.15f, 0.55f), h = Range(0.6f, 1.2f), w = Range(0.5f, 0.9f);
                    float cx = c.x * Tile + 1f + s.x * (1f + outward / 2f - 0.1f) + (s.y != 0 ? along : 0f);
                    float cz = c.y * Tile + 1f + s.y * (1f + outward / 2f - 0.1f) + (s.x != 0 ? along : 0f);
                    float ty = Range(-0.16f, -0.3f);
                    Color col = Rnd() < 0.5f ? Rock : RockDark;
                    float yaw = Range(-12f, 12f);
                    if (Behind(cx, cz)) continue;
                    Box(_dressing, new Vector3(cx, ty - h / 2f, cz), new Vector3(s.x != 0 ? outward : w, h, s.y != 0 ? outward : w), col, true,
                        new Vector3(0f, yaw, 0f));
                }
            }
    }

    void Beach()
    {
        for (int y = CY0 - 3; y <= 47; y++)
            for (int x = -3; x <= 43; x++)
            {
                if (Land(x, y) || IsBridge(x, y)) continue;
                int near = 9;
                for (int j = -2; j <= 2; j++)
                    for (int i = -2; i <= 2; i++)
                        if (Land(x + i, y + j)) near = Mathf.Min(near, Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)));
                if (near > 2 || (near == 2 && Rnd() < 0.45f)) continue;
                if (x >= 17 && x <= 22 && y <= CY0 - 1) continue;   // none on the strait: the ship comes in there
                _beach.Add((x, y, near));
            }
    }

    // ---------- the seabed: shallow by the shore, deep out at sea ----------

    // How deep the water is everywhere (below 0: dry sand above it), from how far a point is from the land or an islet,
    // by a two-pass chamfer, so the sand meets the water along a free, ragged line rather than the cells; the ship's
    // channel from the open sea to the bridge's foot kept deep enough for its hull.
    void Seabed()
    {
        int n = SeaN;
        float st = SeaStep;
        var dist = new float[n * n];
        for (int i = 0; i < dist.Length; i++) dist[i] = 1e9f;
        void Mark(float x0, float z0, float x1, float z1)
        {
            int i0 = Mathf.Max(0, Mathf.CeilToInt((x0 - SeaX0) / st - 0.5f)), i1 = Mathf.Min(n - 1, Mathf.FloorToInt((x1 - SeaX0) / st - 0.5f));
            int j0 = Mathf.Max(0, Mathf.CeilToInt((z0 - SeaZ0) / st - 0.5f)), j1 = Mathf.Min(n - 1, Mathf.FloorToInt((z1 - SeaZ0) / st - 0.5f));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) dist[j * n + i] = 0f;
        }
        foreach (var c in _land) Mark(c.x * Tile, c.y * Tile, c.x * Tile + Tile, c.y * Tile + Tile);
        foreach (var (x, z, s) in Islets) Mark(x - s, z - s * 0.8f, x + s, z + s * 0.8f);
        float a = st, d2 = st * Mathf.Sqrt(2f);
        float At(int i, int j) => (i < 0 || j < 0 || i >= n || j >= n) ? 1e9f : dist[j * n + i];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                dist[j * n + i] = Mathf.Min(dist[j * n + i], Mathf.Min(Mathf.Min(At(i - 1, j) + a, At(i, j - 1) + a), Mathf.Min(At(i - 1, j - 1) + d2, At(i + 1, j - 1) + d2)));
        for (int j = n - 1; j >= 0; j--)
            for (int i = n - 1; i >= 0; i--)
                dist[j * n + i] = Mathf.Min(dist[j * n + i], Mathf.Min(Mathf.Min(At(i + 1, j) + a, At(i, j + 1) + a), Mathf.Min(At(i + 1, j + 1) + d2, At(i - 1, j + 1) + d2)));
        float Sm(float v) => v <= 0f ? 0f : v >= 1f ? 1f : v * v * (3f - 2f * v);
        // How far behind the island each point is, 0..1: the Behind field, blurred over a few units so the beach fades
        // out round the back corners instead of stopping dead.
        var backness = new float[n * n];
        {
            int R = Mathf.RoundToInt(4f / st);
            var tmp = new float[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    backness[j * n + i] = Behind(SeaX0 + (i + 0.5f) * st, SeaZ0 + (j + 0.5f) * st) ? 1f : 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                float[] src = pass == 0 ? backness : tmp, dst = pass == 0 ? tmp : backness;
                for (int j = 0; j < n; j++)
                {
                    float Get(int k) => pass == 0 ? src[j * n + k] : src[k * n + j];
                    float sum = 0f; int cnt = 0;
                    for (int k = -R; k <= R; k++) if (k >= 0 && k < n) { sum += Get(k); cnt++; }
                    for (int k = 0; k < n; k++)
                    {
                        if (pass == 0) dst[j * n + k] = sum / cnt; else dst[k * n + j] = sum / cnt;
                        int outK = k - R, inK = k + R + 1;
                        if (outK >= 0) { sum -= Get(outK); cnt--; }
                        if (inK < n) { sum += Get(inK); cnt++; }
                    }
                }
            }
        }
        _seaDepth = new float[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float d = dist[j * n + i];
                float x = SeaX0 + (i + 0.5f) * st, z = SeaZ0 + (j + 0.5f) * st;
                // No sand behind the island: the land meets the water there.
                float bt = BeachTop * (1f - backness[j * n + i]);
                // Behind the island the seabed stays under the water right to the land's foot, so no sand shows there
                // (the islets keep their beaches).
                float islet = float.MaxValue;
                foreach (var (ix, iz, isz) in Islets) islet = Mathf.Min(islet, new Vector2(x - ix, z - iz).magnitude - isz * 1.5f);
                float back = (1f - bt / BeachTop) * Sm(islet / 8f);
                // Shallower along the island's -x side (the left islet's side), so the seabed there stands a little higher.
                // Raised on its -x side, near the island only: out from it, back to the open depth, so no shallow corner
                // reaches the edge of the depth field.
                float flatDepth = BackDepth - (BackDepth - BackDepthLeft) * Sm((24f - x) / 10f) * (1f - Sm((d - 8f) / 12f));
                if (d == 0f) { _seaDepth[j * n + i] = Mathf.Max(-bt, back * flatDepth); continue; }
                // The shelf only starts past the beach, so the sand runs out a few units before it dips under the water.
                float depth = -bt + (bt + 0.25f) * Sm(d / BeachWidth) + OpenDepth * Sm((d - BeachWidth * 0.6f) / ShelfWidth)
                    + (Noise2(x * 0.15f, z * 0.15f, 5) - 0.5f) * 0.8f * Sm(d / 5f)
                    + (Noise2(x * 0.3f, z * 0.3f, 9) - 0.5f) * 0.5f * (1f - Sm(d / 6f));   // a ragged waterline
                depth = Mathf.Lerp(Mathf.Max(depth, back * flatDepth), flatDepth, back);   // flat behind the island
                float channel = (1f - Sm((Mathf.Abs(x - 40f) - 9f) / 5f)) * (1f - Sm((z - (CY0 * Tile - 1.5f)) / 1.5f));
                _seaDepth[j * n + i] = Mathf.Max(depth, ChannelDepth * channel);
            }

        // The mesh: dry sand above the water, wet sand at its edge, weed green further out, dark at depth. As few
        // triangles as it can be (as the mockup's): one quadtree over a 512-unit square round the island. Full detail
        // (0.5 units) only where it comes near the surface: the beaches, the waterline, the shallows. 1 unit where it
        // still shows through the clear water (down to BedSeen). Everywhere else the squares stay as big as they can: a
        // plain square is 2 triangles, so the far seabed is a handful of big rectangles. Behind the island, where it lies
        // flat, too. None under the land, cut by whole squares so the cut runs straight. A square with a neighbour's corners on its sides is
        // a fan through them, so no crack opens between sizes. Past the square, to the horizon, a few huge triangles.
        Color sandC = C(0.86f, 0.78f, 0.55f), weedC = C(0.42f, 0.55f, 0.42f), deepC = C(0.16f, 0.3f, 0.4f);
        Color Tint(float d)
        {
            float k0 = Mathf.Clamp01((d + 0.1f) / 0.2f), k1 = Mathf.Clamp01(d / 2f), k2 = Mathf.Clamp01((d - 2f) / 2.5f);
            Color col = Color.Lerp(Color.Lerp(Sand, Color.Lerp(sandC, weedC, k1), k0), deepC, k2);
            col.a = 1f;
            return col;
        }
        const float Size = 176f, Root = 16f, Fine = 0.5f, NearLo = -0.4f, NearHi = 1.5f, BedSeen = 3f, Far = 2600f;   // x -48..128, z -24..152 the size the user marked; past it, huge triangles to the horizon
        const int N = (int)(Size / Fine), W = N + 1;
        float X0 = -48f, Z0 = -24f;
        var dep = new float[W * W];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++) dep[j * W + i] = DepthAt(X0 + i * Fine, Z0 + j * Fine);
        var nearSum = new int[W * W];
        var seenSum = new int[W * W];
        var goneSum = new int[W * W];
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float e0 = dep[j * W + i], e1 = dep[j * W + i + 1], e2 = dep[(j + 1) * W + i], e3 = dep[(j + 1) * W + i + 1];
                float lo = Mathf.Min(Mathf.Min(e0, e1), Mathf.Min(e2, e3)), hi = Mathf.Max(Mathf.Max(e0, e1), Mathf.Max(e2, e3));
                float cx = X0 + (i + 0.5f) * Fine, cz = Z0 + (j + 0.5f) * Fine;
                int near = hi > NearLo && lo < NearHi ? 1 : 0, seen = hi > NearLo && lo < BedSeen ? 1 : 0;
                int gone = Land(Mathf.FloorToInt(cx / Tile), Mathf.FloorToInt(cz / Tile)) ? 1 : 0;
                int k = (j + 1) * W + i + 1, l = (j + 1) * W + i, u = j * W + i + 1, ul = j * W + i;
                nearSum[k] = near + nearSum[l] + nearSum[u] - nearSum[ul];
                seenSum[k] = seen + seenSum[l] + seenSum[u] - seenSum[ul];
                goneSum[k] = gone + goneSum[l] + goneSum[u] - goneSum[ul];
            }
        int Sum(int[] S, int i, int j, int n) => S[(j + n) * W + i + n] - S[j * W + i + n] - S[(j + n) * W + i] + S[j * W + i];
        var leaves = new List<(float x, float z, float size)>();
        void Split(int i, int j, int n)
        {
            int gone = Sum(goneSum, i, j, n);
            if (gone == n * n) return;   // wholly under the land
            // Split where it comes near the surface, where it shows through the water, and where it is part gone (down
            // to 8 units: the cut need not be fine, as nobody sees it).
            if ((n > 1 && Sum(nearSum, i, j, n) > 0) || (n > 2 && Sum(seenSum, i, j, n) > 0) || (n > 16 && gone > 0))
            {
                int h = n / 2;
                Split(i, j, h); Split(i + h, j, h); Split(i, j + h, h); Split(i + h, j + h, h);
                return;
            }
            if (gone * 2 > n * n) return;   // mostly gone
            leaves.Add((X0 + i * Fine, Z0 + j * Fine, n * Fine));
        }
        const int RootN = (int)(Root / Fine);
        for (int j = 0; j < N; j += RootN) for (int i = 0; i < N; i += RootN) Split(i, j, RootN);
        (int, int) Key(float x, float z) => (Mathf.RoundToInt(x / Fine), Mathf.RoundToInt(z / Fine));
        var corners = new HashSet<(int, int)>();
        foreach (var (x, z, sz) in leaves)
        {
            corners.Add(Key(x, z)); corners.Add(Key(x + sz, z)); corners.Add(Key(x, z + sz)); corners.Add(Key(x + sz, z + sz));
        }
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        var tris = new List<int>();
        var index = new Dictionary<(int, int), int>();
        int Extra(float x, float z)
        {
            float d = DepthAt(x, z);
            verts.Add(new Vector3(x, WaterY - d, z));
            cols.Add(Tint(d));
            return verts.Count - 1;
        }
        int Vert(float x, float z)
        {
            var key = Key(x, z);
            if (!index.TryGetValue(key, out int v)) index[key] = v = Extra(x, z);
            return v;
        }
        void Tri(int a, int b, int c)   // wound to face up
        {
            Vector3 u = verts[b] - verts[a], v = verts[c] - verts[a];
            if (u.z * v.x - u.x * v.z > 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }
        var ring = new List<int>();
        foreach (var (x, z, sz) in leaves)
        {
            ring.Clear();
            void Side(float x0, float z0, float dx, float dz)
            {
                ring.Add(Vert(x0, z0));
                for (float t = Fine; t < sz - 1e-3f; t += Fine)
                    if (corners.Contains(Key(x0 + dx * t, z0 + dz * t))) ring.Add(Vert(x0 + dx * t, z0 + dz * t));
            }
            Side(x, z, 1f, 0f); Side(x + sz, z, 0f, 1f); Side(x + sz, z + sz, -1f, 0f); Side(x, z + sz, 0f, -1f);
            if (ring.Count == 4) { Tri(ring[0], ring[1], ring[2]); Tri(ring[0], ring[2], ring[3]); continue; }   // a plain square: 2
            int c = Extra(x + sz / 2f, z + sz / 2f);
            for (int i = 0; i < ring.Count; i++) Tri(c, ring[i], ring[(i + 1) % ring.Count]);
        }
        // To the horizon: each side a fan from the far corners to the square's edge points.
        {
            float X1 = X0 + Size, Z1 = Z0 + Size;
            List<int> Edge(System.Func<Vector2, bool> onEdge, System.Func<Vector2, float> along)
            {
                var pts = new List<Vector2>();
                foreach (var k in index.Keys)
                {
                    var p = new Vector2(k.Item1 * Fine, k.Item2 * Fine);
                    if (onEdge(p)) pts.Add(p);
                }
                pts.Sort((p, q) => along(p).CompareTo(along(q)));
                var list = new List<int>();
                foreach (var p in pts) list.Add(Vert(p.x, p.y));
                return list;
            }
            bool Near(float a, float b) => Mathf.Abs(a - b) < 1e-3f;
            var sides = new (List<int> pts, int o0, int o1)[]
            {
                (Edge(p => Near(p.y, Z0), p => p.x), Extra(X0 - Far, Z0 - Far), Extra(X1 + Far, Z0 - Far)),
                (Edge(p => Near(p.x, X1), p => p.y), Extra(X1 + Far, Z0 - Far), Extra(X1 + Far, Z1 + Far)),
                (Edge(p => Near(p.y, Z1), p => -p.x), Extra(X1 + Far, Z1 + Far), Extra(X0 - Far, Z1 + Far)),
                (Edge(p => Near(p.x, X0), p => -p.y), Extra(X0 - Far, Z1 + Far), Extra(X0 - Far, Z0 - Far)),
            };
            if (Far > 0f) foreach (var (pts, o0, o1) in sides)
            {
                if (pts.Count < 2) continue;
                int mid = (pts.Count - 1) / 2;
                for (int i = 0; i < pts.Count - 1; i++) Tri(i < mid ? o0 : o1, pts[i], pts[i + 1]);
                Tri(o0, o1, pts[mid]);
            }
        }
        var mesh = new Mesh { name = "Seabed", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        var bed = new GameObject("Seabed") { layer = gameObject.layer };
        bed.transform.SetParent(_dressing, false);
        bed.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = bed.AddComponent<MeshRenderer>();
        // Lit as the figures, with the mockup's light rippling over the shallows (Game/Seabed); its depth is measured
        // from the water level in the mesh's own space. Look/Figure if the seabed material is missing.
        var seabed = AssetService.Get<Material>("Look/Seabed");
        if (seabed != null)
        {
            seabed = new Material(seabed);
            seabed.SetFloat("_WaterY", WaterY);
        }
        r.sharedMaterial = seabed != null ? seabed : AssetService.Get<Material>("Look/Figure");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Water depth at a point (bilinear); the open depth outside the field.
    float DepthAt(float x, float z)
    {
        int n = SeaN;
        float fi = (x - SeaX0) / SeaStep - 0.5f, fj = (z - SeaZ0) / SeaStep - 0.5f;
        if (fi < 0f || fj < 0f || fi >= n - 1 || fj >= n - 1) return OpenDepth;
        int i = Mathf.FloorToInt(fi), j = Mathf.FloorToInt(fj);
        float u = fi - i, v = fj - j;
        float G(int a, int b) => _seaDepth[b * n + a];
        return (G(i, j) * (1f - u) + G(i + 1, j) * u) * (1f - v) + (G(i, j + 1) * (1f - u) + G(i + 1, j + 1) * u) * v;
    }

    float SeabedAt(float x, float z) => WaterY - DepthAt(x, z);

    // The lowest the seabed goes over a rectangle, sampled every unit.
    float BedUnder(float x0, float z0, float x1, float z1)
    {
        float low = float.MaxValue;
        for (float z = z0; z <= z1 + 1e-3f; z += 1f)
            for (float x = x0; x <= x1 + 1e-3f; x += 1f)
                low = Mathf.Min(low, SeabedAt(x, z));
        return low;
    }

    // ---------- the bridge: stone deck two tiles wide from the ship's ramp to the island's edge ----------

    void Bridge()
    {
        float z0 = 19 * Tile, z1 = CY0 * Tile, x = 20 * Tile, len = z1 - z0;
        // The deck is the mortar; flagstones on it in staggered rows, two or three across, each a slightly different
        // stone, a thin gap between them. Its own hash, not Rnd().
        Box(_top, new Vector3(x, -0.06f, (z0 + z1) / 2f), new Vector3(4f, 0.12f, len), StoneDark, true);
        Color[] flags = { Stone, Tint(Stone, 0.95f), Tint(Stone, 1.03f), Tint(Stone, 0.9f) };
        const float Gap = 0.05f, Half = 1.85f;
        int row = 0;
        for (float z = z0 + Gap / 2f; z < z1 - 0.1f; row++)
        {
            float rowLen = Mathf.Min(0.85f + Hash(row, 91) * 0.4f, z1 - Gap / 2f - z);
            int n = 2 + (Hash(row, 92) < 0.5f ? 1 : 0);
            // Joints across the row, kept off the previous row's by a random shift.
            var cuts = new List<float> { -Half };
            for (int k = 1; k < n; k++) cuts.Add(-Half + 2f * Half * (k + (Hash(row * 5 + k, 93) - 0.5f) * 0.5f) / n);
            cuts.Add(Half);
            for (int k = 0; k < n; k++)
            {
                float a = cuts[k] + Gap / 2f, b = cuts[k + 1] - Gap / 2f;
                Box(_top, new Vector3(x + (a + b) / 2f, 0.006f, z + rowLen / 2f), new Vector3(b - a, 0.012f, rowLen),
                    flags[Mathf.Min(flags.Length - 1, Mathf.FloorToInt(Hash(row * 5 + k, 94) * flags.Length))], true, casts: false);
            }
            z += rowLen + Gap;
        }
        int caps = Mathf.RoundToInt(len / 1.2f) + 1;
        foreach (int s in new[] { -1, 1 })
        {
            Box(_dressing, new Vector3(x + s * 2.1f, 0.12f, (z0 + z1) / 2f), new Vector3(0.2f, 0.36f, len), StoneDark, true);
            for (int i = 0; i < caps; i++)
                Box(_dressing, new Vector3(x + s * 2.1f, 0.34f, z0 + 0.15f + i * (len - 0.3f) / (caps - 1)), new Vector3(0.3f, 0.1f, 0.3f), Stone, true);
        }
        // Piers spread evenly over the whole span, one under each end: the ship's end too, the island's against the shore.
        const float PierD = 0.9f, MaxSpan = 3f;
        int piers = Mathf.Max(2, Mathf.CeilToInt(len / MaxSpan) + 1);
        for (int i = 0; i < piers; i++)
        {
            float z = z0 + PierD / 2f + i * (len - PierD) / (piers - 1);
            Box(_dressing, new Vector3(x, -0.43f, z), new Vector3(3.6f, 0.6f, PierD), StoneDark, true);
            foreach (int s in new[] { -1, 1 })
            {
                float foot = SeabedAt(x + s * 1.4f, z) - 0.3f, cap = -0.73f;
                Box(_dressing, new Vector3(x + s * 1.4f, (cap + foot) / 2f, z), new Vector3(0.8f, cap - foot, 0.8f), StoneDark, true);
            }
        }
        foreach (int s in new[] { -1, 1 }) Flag(_dressing, new Vector3(x + s * 2.1f, 0.39f, z1 - 0.15f), 2f);
    }

    // The path from the bridge's end to the base's gate, worn into the grass rather than a flat slab: a band of trodden
    // earth with a ragged edge, cobbles of mixed sizes and greys set in it, a few missing, sitting a little proud and
    // tilted, the band wavering and narrowing from the bridge's width to the gate's. Only looks: the cells stay flat at 0
    // for the battle. Its own hash, not Rnd(), so the rest of the island's dressing is unchanged.
    void GatePath()
    {
        float z0 = CY0 * Tile + 0.05f, z1 = 48.2f - 0.05f;
        const float Wide = 3.7f, Narrow = 2f, Step = 0.48f;
        Color[] cobbles = { Stone, StoneDark, Road, Road * 0.9f, Stone * 0.94f };
        float Centre(float z) => 40f + Mathf.Sin(z * 0.9f + 1.3f) * 0.18f;
        float Width(float z) => Wide + (Narrow - Wide) * Smooth(Mathf.Clamp01((z - z0) / (z1 - z0)));
        // Trodden earth: overlapping patches along the band, a little wider than the cobbles, at one height.
        int k = 0;
        for (float z = z0 + 0.3f; z < z1; z += 0.55f, k++)
        {
            float w = Width(z) + 0.5f + (Hash(k, 71) - 0.5f) * 0.5f;
            Box(_top, new Vector3(Centre(z) + (Hash(k, 72) - 0.5f) * 0.3f, 0.004f, z), new Vector3(w, 0.008f, 0.8f + Hash(k, 73) * 0.3f), PathCol, true,
                new Vector3(0f, (Hash(k, 74) - 0.5f) * 16f, 0f), casts: false);
        }
        // Cobbles in loose rows; fewer toward the ragged edges.
        int j = 0;
        for (float z = z0 + Step / 2f; z < z1 - 0.1f; z += Step, j++)
        {
            float w = Width(z), off = (j % 2) * 0.5f;
            int n = Mathf.Max(3, Mathf.RoundToInt(w / Step));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f + off) / n - 0.5f, edge = Mathf.Abs(u) * 2f;
                if (Hash(i * 13 + j, 81) < 0.08f + 0.35f * Mathf.Max(0f, edge - 0.6f)) continue;
                float sx = Step * (0.7f + Hash(i, j * 7 + 82) * 0.35f), sz = Step * (0.7f + Hash(i, j * 7 + 83) * 0.35f);
                float h = 0.016f + Hash(i, j * 7 + 84) * 0.01f;   // just proud of the earth (0.008), so feet do not sink in them
                float x = Centre(z) + u * w + (Hash(i, j * 7 + 85) - 0.5f) * 0.12f, zz = z + (Hash(i, j * 7 + 86) - 0.5f) * 0.12f;
                Color col = cobbles[Mathf.Min(cobbles.Length - 1, Mathf.FloorToInt(Hash(i, j * 7 + 87) * cobbles.Length))];
                col.a = 1f;
                Box(_top, new Vector3(x, h / 2f, zz), new Vector3(sx, h, sz), col, true,
                    new Vector3((Hash(i, j * 7 + 88) - 0.5f) * 2f, (Hash(i, j * 7 + 89) - 0.5f) * 30f, (Hash(i, j * 7 + 90) - 0.5f) * 2f), casts: false);
            }
        }
    }

    // The courtyard round the base: small bricks in running bond on the mortar, in four tones, a thin joint between them.
    // Rows run along x, seven to a cell, each row's bricks within the stretches of courtyard cells it crosses, so the
    // edge is clean on the cells' edges and no row hangs over the grass. Only looks; its own hash, not Rnd().
    void Courtyard()
    {
        bool Paved(int x, int y) => InCombat(x, y) && (CombatCell(x, y) == 'B' || CombatCell(x, y) == 'C');
        const int Rows = 7;
        const float Pitch = Tile / Rows, Long = Tile / 4f, Joint = 0.04f, H = 0.012f;
        Color[] tones = { Brick, Tint(Brick, 0.9f), Tint(Brick, 1.06f), C(0.72f, 0.42f, 0.33f) };
        for (int cy = CY0; cy <= CY1; cy++)
            for (int r = 0; r < Rows; r++)
            {
                float z = cy * Tile + (r + 0.5f) * Pitch;
                int row = cy * Rows + r;
                // The stretches of paved cells along this row.
                for (int cx = CX0; cx <= CX1; cx++)
                {
                    if (!Paved(cx, cy) || Paved(cx - 1, cy)) continue;
                    int end = cx;
                    while (Paved(end + 1, cy)) end++;
                    float a = cx * Tile, b = (end + 1) * Tile;
                    int k = 0;
                    for (float x = a - (row % 2) * Long / 2f; x < b; x += Long, k++)
                    {
                        float x0 = Mathf.Max(a, x) + Joint / 2f, x1 = Mathf.Min(b, x + Long) - Joint / 2f;
                        if (x1 - x0 < 0.08f) continue;
                        Box(_top, new Vector3((x0 + x1) / 2f, H / 2f, z), new Vector3(x1 - x0, H, Pitch - Joint),
                            tones[Mathf.Min(tones.Length - 1, Mathf.FloorToInt(Hash(row * 17 + k, 95) * tones.Length))], true, casts: false);
                    }
                }
            }
    }

    // The courtyard bricks as a texture (in use, as the mockup's brickFloor): the same bricks, size, joint and four
    // tones as Courtyard(), drawn into Art/Textures/Resources/CourtyardBricks.png (the mockup's img/courtyard-bricks.png),
    // which repeats every 2x2 cells (4x4 units). Laid on the paved cells as flat quads at the bricks' top, the cells
    // merged into rectangles; UVs are world units / 4, so the picture tiles with no seam and its edge is the cells' edge.
    // v = -z / 4: the picture's top row sits at z = 0 (mod 4) and runs down with z, as in the mockup (three.js, flipY off,
    // v from the top; Unity's v runs from the bottom). Lit as the ground (Game/Ground), takes shadows, casts none.
    void BrickFloor()
    {
        const float H = 0.012f, Repeat = 4f;
        var cells = new List<(Vector2Int c, string kind)>();
        for (int y = CY0; y <= CY1; y++)
            for (int x = CX0; x <= CX1; x++)
                if (CombatCell(x, y) == 'B' || CombatCell(x, y) == 'C') cells.Add((new Vector2Int(x, y), "paved"));
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        Merged(cells, (c, _, w, h) =>
        {
            float x0 = c.x * Tile, x1 = (c.x + w) * Tile, z0 = c.y * Tile, z1 = (c.y + h) * Tile;
            int n = verts.Count;
            foreach (var (x, z) in new[] { (x0, z0), (x0, z1), (x1, z1), (x1, z0) })
            {
                verts.Add(new Vector3(x, H, z));
                uvs.Add(new Vector2(x / Repeat, -z / Repeat));
            }
            // Facing up (Unity: clockwise seen from above, +x right and +z up the page).
            tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
            tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
        });
        if (verts.Count == 0) return;
        var normals = new Vector3[verts.Count];
        var cols = new Color[verts.Count];
        for (int i = 0; i < normals.Length; i++) { normals[i] = Vector3.up; cols[i] = Color.white; }
        var mesh = new Mesh { name = "CourtyardBricks" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.colors = cols;
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var mat = new Material(AssetService.Get<Material>("Look/Ground")) { name = "CourtyardBricks" };
        mat.SetTexture("_BaseMap", AssetService.Get<Texture2D>("Textures/CourtyardBricks"));
        mat.SetColor("_BaseColor", Color.white);
        var go = new GameObject("CourtyardBricks") { layer = gameObject.layer };
        go.transform.SetParent(_top, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.receiveShadows = true;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // The game's own cat fort on its 2x2 cells, its gate toward the bridge.
    void Base()
    {
        var at = Pivot(_top, new Vector3(40f, 0f, 50f));
        CatFort.Create(at, ShipWidth, BattleColors.EnemyStructure, Vector3.back);
    }

    // ---------- dressing pieces ----------

    void Flag(Transform parent, Vector3 at, float h)
    {
        var p = Pivot(parent, at);
        Box(p, new Vector3(0f, h / 2f, 0f), new Vector3(0.08f, h, 0.08f), WoodDark, false);
        Box(p, new Vector3(0f, h + 0.05f, 0f), new Vector3(0.14f, 0.1f, 0.14f), Gold, false);
        var f = Pivot(p, new Vector3(0f, h - 0.3f, 0f));
        _flags.Add(f);
        _moving.Add(f);
        Box(f, new Vector3(0.35f, 0f, 0f), new Vector3(0.7f, 0.42f, 0.03f), CatRed, false);
        Box(f, new Vector3(0.35f, 0.03f, 0f), new Vector3(0.2f, 0.2f, 0.04f), Cream, false);
        foreach (int s in new[] { -1, 1 }) Box(f, new Vector3(0.35f + s * 0.07f, 0.15f, 0f), new Vector3(0.07f, 0.08f, 0.04f), Cream, false);
    }

    void Palm(Vector3 at)
    {
        var p = Pivot(_dressing, at, new Vector3(0f, Range(0f, 360f), 0f));
        const int N = 6;
        float lean = Range(8f, 18f), y = 0f, x = 0f;
        for (int i = 0; i < N; i++)
        {
            const float Seg = 0.55f;
            float w = 0.32f - i * 0.025f;
            Box(p, new Vector3(x, y + Seg / 2f, 0f), new Vector3(w, Seg, w), i % 2 == 1 ? Trunk : Trunk * 0.88f, false, new Vector3(0f, 0f, -lean * i / N));
            y += Seg * Mathf.Cos(lean * i / N * Mathf.Deg2Rad);
            x += Seg * Mathf.Sin(lean * i / N * Mathf.Deg2Rad);
        }
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f + Range(-10f, 10f), droop = Range(20f, 35f);
            var leaf = Pivot(p, new Vector3(x, y, 0f), new Vector3(0f, a, 0f));
            Box(leaf, new Vector3(0.75f, -0.1f, 0f), new Vector3(1.5f, 0.06f, 0.38f), k % 2 == 1 ? Leaf : LeafDark, false, new Vector3(0f, 0f, -droop));
        }
        for (int k = 0; k < 3; k++)
        {
            float cx = x + Range(-0.12f, 0.12f), cz = Range(-0.12f, 0.12f);
            Box(p, new Vector3(cx, y - 0.15f, cz), Vector3.one * 0.18f, Coconut, false);
        }
    }

    void Tree(Vector3 at)
    {
        var p = Pivot(_dressing, at, new Vector3(0f, Range(0f, 90f), 0f));
        float s = Range(0.85f, 1.2f);
        Box(p, new Vector3(0f, 0.45f * s, 0f), new Vector3(0.25f, 0.9f, 0.25f) * s, Trunk, false);
        Box(p, new Vector3(0f, 1.2f * s, 0f), new Vector3(1.1f, 0.9f, 1.1f) * s, Rnd() < 0.5f ? Leaf : LeafDark, false);
        Box(p, new Vector3(0f, 1.85f * s, 0f), new Vector3(0.7f, 0.5f, 0.7f) * s, Leaf, false, new Vector3(0f, 45f, 0f));
    }

    void RockAt(Vector3 at, float s)
    {
        var e1 = new Vector3(Range(-8f, 8f), Range(0f, 90f), Range(-8f, 8f));
        var e2 = new Vector3(0f, Range(0f, 90f), 0f);
        Box(_dressing, new Vector3(at.x, at.y + s * 0.35f, at.z), new Vector3(s, s * 0.7f, s * 0.85f), Rock, true, e1);
        Box(_dressing, new Vector3(at.x + s * 0.3f, at.y + s * 0.2f, at.z + s * 0.2f), new Vector3(s * 0.55f, s * 0.4f, s * 0.5f), RockDark, true, e2);
    }

    // A rack of fish drying: two posts, a pole, fish hung along it.
    void FishRack(Vector3 at, float yaw)
    {
        var p = Pivot(_dressing, at, new Vector3(0f, yaw, 0f));
        foreach (int s in new[] { -1, 1 }) Box(p, new Vector3(s * 0.7f, 0.45f, 0f), new Vector3(0.08f, 0.9f, 0.08f), WoodDark, false);
        Box(p, new Vector3(0f, 0.88f, 0f), new Vector3(1.6f, 0.06f, 0.06f), Wood, false);
        for (int i = 0; i < 5; i++)
        {
            float fx = -0.55f + i * 0.27f;
            Box(p, new Vector3(fx, 0.65f, 0f), new Vector3(0.1f, 0.36f, 0.04f), Fish, false);
            Box(p, new Vector3(fx, 0.44f, 0f), new Vector3(0.16f, 0.08f, 0.03f), Fish, false, new Vector3(0f, 0f, 45f));
        }
    }

    void YarnBall(Vector3 at, Color col, float s)
    {
        Box(_dressing, new Vector3(at.x, at.y + s / 2f, at.z), new Vector3(s, s, s * 0.8f), col, false);
        Box(_dressing, new Vector3(at.x, at.y + s / 2f, at.z), new Vector3(s * 0.8f, s * 0.8f, s), col, false);
        Box(_dressing, new Vector3(at.x + s * 0.5f, at.y + 0.03f, at.z + s * 0.3f), new Vector3(s * 0.9f, 0.04f, 0.04f), col, false, new Vector3(0f, 30f, 0f));
    }

    void Crate(Transform parent, Vector3 at, float s)
    {
        float yaw = Range(0f, 40f);
        Box(parent, new Vector3(at.x, at.y + s / 2f, at.z), Vector3.one * s, Wood, false, new Vector3(0f, yaw, 0f));
        Box(parent, new Vector3(at.x, at.y + s / 2f, at.z), new Vector3(s + 0.02f, s * 0.15f, s + 0.02f), WoodDark, false, new Vector3(0f, yaw, 0f));
    }

    // A cat's cottage: cream walls, a red gable roof with two ears on the ridge.
    void House(Vector3 at, float yaw)
    {
        var p = Pivot(_dressing, at, new Vector3(0f, yaw, 0f));
        Box(p, new Vector3(0f, 0.525f, 0f), new Vector3(1.5f, 1.05f, 1.2f), Wall, true);
        Box(p, new Vector3(0f, 1.18f, 0f), new Vector3(1.4f, 0.28f, 0.4f), Wall, true);
        foreach (int s in new[] { -1, 1 }) Box(p, new Vector3(0f, 1.3f, s * 0.35f), new Vector3(1.7f, 0.1f, 0.85f), CatRed, true, new Vector3(s * 35f, 0f, 0f));
        Box(p, new Vector3(0f, 1.57f, 0f), new Vector3(1.72f, 0.08f, 0.14f), CatDark, false);
        foreach (int s in new[] { -1, 1 }) Box(p, new Vector3(s * 0.55f, 1.72f, 0f), new Vector3(0.16f, 0.22f, 0.12f), CatDark, false, new Vector3(0f, 0f, s * 15f));
        Box(p, new Vector3(-0.45f, 1.45f, 0.3f), new Vector3(0.18f, 0.4f, 0.18f), StoneDark, false);
        Box(p, new Vector3(-0.2f, 0.3f, -0.618f), new Vector3(0.36f, 0.6f, 0.02f), WoodDark, true);
        Box(p, new Vector3(0.35f, 0.6f, -0.618f), new Vector3(0.3f, 0.3f, 0.02f), Glass, true);
    }

    // ---------- placing the dressing ----------

    bool IsRing(int x, int y) => Mathf.Max(Mathf.Max(CX0 - x, 0), Mathf.Max(x - CX1, Mathf.Max(CY0 - y, y - CY1))) <= 1;

    bool Coastal(int x, int y)
    {
        foreach (var s in Sides) if (!Land(x + s.x, y + s.y)) return true;
        return false;
    }

    Vector3 CellAt(int x, int y) => new Vector3(x * Tile + 1f, TopY(x, y), y * Tile + 1f);

    // The lighthouse: on the highest cell beside the back path, as far back as it goes; red and white bands, a gallery,
    // a lamp with a turning shade.
    void Lighthouse()
    {
        Vector2Int best = default;
        float bestScore = float.MinValue;
        foreach (var c in _pathBack)
            foreach (int x in new[] { c.x - 1, c.x + 1 })
            {
                if (!Land(x, c.y) || _onPath.Contains(new Vector2Int(x, c.y))) continue;
                float s = Tier(x, c.y) * 100 + c.y;
                if (s > bestScore) { bestScore = s; best = new Vector2Int(x, c.y); }
            }
        var p = Pivot(_dressing, CellAt(best.x, best.y));
        Box(p, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1.6f), StoneDark, true);
        float y = 0.5f, w = 1.1f;
        for (int i = 0; i < 5; i++) { Box(p, new Vector3(0f, y + 0.35f, 0f), new Vector3(w, 0.7f, w), i % 2 == 1 ? White : CatRed, true); y += 0.7f; w -= 0.06f; }
        Box(p, new Vector3(0f, y + 0.06f, 0f), new Vector3(1.3f, 0.12f, 1.3f), StoneDark, true);
        foreach (var s in Sides)
            Box(p, new Vector3(s.x * 0.62f, y + 0.3f, s.y * 0.62f), new Vector3(s.x != 0 ? 0.04f : 1.24f, 0.36f, s.y != 0 ? 0.04f : 1.24f), WoodDark, false);
        Box(p, new Vector3(0f, y + 0.42f, 0f), new Vector3(0.5f, 0.6f, 0.5f), Lamp, false);
        _lampShade = Pivot(p, new Vector3(0f, y + 0.42f, 0f));
        _moving.Add(_lampShade);
        foreach (int s in new[] { -1, 1 }) Box(_lampShade, new Vector3(s * 0.3f, 0f, 0f), new Vector3(0.04f, 0.64f, 0.4f), StoneDark, false);
        Box(p, new Vector3(0f, y + 0.85f, 0f), new Vector3(0.8f, 0.25f, 0.8f), CatRed, true);
        Box(p, new Vector3(0f, y + 1.08f, 0f), new Vector3(0.4f, 0.25f, 0.4f), CatRed, true);
        foreach (int s in new[] { -1, 1 }) Box(p, new Vector3(s * 0.14f, y + 1.3f, 0f), new Vector3(0.1f, 0.2f, 0.08f), CatDark, false, new Vector3(0f, 0f, s * 15f));
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) _used.Add(new Vector2Int(best.x + i, best.y + j));
    }

    // Cottages on the terraces, most along the left path, two cells apart, doors toward row 24 where the side paths run.
    void Village()
    {
        var cand = new List<(Vector2Int c, float s)>();
        foreach (var c in _land)
        {
            if (Tier(c.x, c.y) < 1 || _onPath.Contains(c) || IsRing(c.x, c.y) || Coastal(c.x, c.y) || _used.Contains(c)) continue;
            float toLeft = Mathf.Abs(c.y - 24) + (c.x < 20 ? 0 : 6);
            cand.Add((c, toLeft + Hash(c.x, c.y) * 4f));
        }
        // Stable, as the mockup's sort.
        var order = new List<int>();
        for (int i = 0; i < cand.Count; i++) order.Add(i);
        order.Sort((a, b) => cand[a].s != cand[b].s ? cand[a].s.CompareTo(cand[b].s) : a.CompareTo(b));
        var houses = new List<Vector2Int>();
        foreach (int i in order)
        {
            if (houses.Count >= 8) break;
            var c = cand[i].c;
            bool close = false;
            foreach (var h in houses) if (Mathf.Max(Mathf.Abs(h.x - c.x), Mathf.Abs(h.y - c.y)) < 2) { close = true; break; }
            if (close) continue;
            houses.Add(c);
            House(CellAt(c.x, c.y), c.y > 24 ? 0f : 180f);
            _used.Add(c);
        }
    }

    // Off the end of the right path: posts evenly along it, a fishing boat with a cat sail moored at its end.
    void Jetty()
    {
        var e = _pathRight[_pathRight.Count - 1];
        float x0 = (e.x + 1) * Tile, zc = e.y * Tile + 1f, deckY = -0.35f;
        const float Len = 8f;
        Box(_dressing, new Vector3(x0 + Len / 2f, deckY - 0.06f, zc), new Vector3(Len, 0.12f, 1.6f), Wood, true);
        for (int i = 0; i < Len / 0.5f; i++) Box(_dressing, new Vector3(x0 + 0.25f + i * 0.5f, deckY + 0.003f, zc), new Vector3(0.03f, 0.006f, 1.58f), WoodDark, true);
        int posts = Mathf.Max(2, Mathf.CeilToInt(Len / 2f) + 1);
        for (int i = 0; i < posts; i++)
        {
            float px = x0 + 0.15f + i * (Len - 0.3f) / (posts - 1);
            foreach (int s in new[] { -1, 1 })
            {
                float foot = Mathf.Min(SeabedAt(px, zc + s * 0.85f) - 0.2f, deckY - 1.2f);
                Box(_dressing, new Vector3(px, (deckY + 0.2f + foot) / 2f, zc + s * 0.85f), new Vector3(0.18f, deckY + 0.2f - foot, 0.18f), WoodDark, false);
            }
        }
        if (TopY(e.x, e.y) > deckY) Stairs(new Vector2(x0, zc), new Vector2Int(1, 0), deckY, TopY(e.x, e.y), 1.4f);

        _boat = Pivot(_dressing, new Vector3(x0 + Len - 1.4f, WaterY, zc + 1.6f));
        _moving.Add(_boat);
        Box(_boat, new Vector3(0f, 0.12f, 0f), new Vector3(2.4f, 0.5f, 1f), Wood, false);
        Box(_boat, new Vector3(1.25f, 0.18f, 0f), new Vector3(0.5f, 0.38f, 0.7f), Wood, false, new Vector3(0f, 45f, 0f));
        Box(_boat, new Vector3(0f, 0.39f, 0f), new Vector3(2.42f, 0.06f, 1.02f), WoodDark, false);
        foreach (float bx in new[] { -0.6f, 0.5f }) Box(_boat, new Vector3(bx, 0.45f, 0f), new Vector3(0.25f, 0.06f, 0.9f), WoodDark, false);
        Box(_boat, new Vector3(0f, 1.3f, 0f), new Vector3(0.08f, 1.9f, 0.08f), WoodDark, false);
        Box(_boat, new Vector3(0.45f, 1.4f, 0f), new Vector3(0.8f, 1.1f, 0.03f), White, false);
        foreach (int s in new[] { -1, 1 }) Box(_boat, new Vector3(0.45f + s * 0.15f, 1.6f, 0.021f), new Vector3(0.12f, 0.14f, 0.01f), CatRed, false);
        Crate(_boat, new Vector3(-0.8f, 0.42f, 0.15f), 0.3f);

        FishRack(new Vector3(x0 + Len * 0.55f, deckY, zc - 0.45f), 0f);
        Crate(_dressing, new Vector3(x0 + Len - 0.5f, deckY, zc - 0.3f), 0.45f);
        Crate(_dressing, new Vector3(x0 + Len - 0.9f, deckY, zc + 0.35f), 0.35f);
        for (int i = 1; i <= 5; i++) for (int j = -1; j <= 2; j++) _used.Add(new Vector2Int(e.x + i, e.y + j));
    }

    // Trees on the terraces, palms on the coast; the ring round the combat strip stays clear.
    void Trees()
    {
        foreach (var c in _land)
        {
            if (InCombat(c.x, c.y) || IsRing(c.x, c.y) || _onPath.Contains(c) || _used.Contains(c)) continue;
            float r = Rnd();
            var at = CellAt(c.x, c.y);
            at.x += Range(-0.35f, 0.35f);
            at.z += Range(-0.35f, 0.35f);
            if (Coastal(c.x, c.y) && Tier(c.x, c.y) <= 1)
            {
                if (r < 0.35f) Palm(at);
                else if (r < 0.45f) RockAt(at, Range(0.4f, 0.8f));
            }
            else if (r < 0.4f) Tree(at);
            else if (r < 0.48f) RockAt(at, Range(0.4f, 0.8f));
            else if (r < 0.52f) { var col = Yarn[Mathf.FloorToInt(Rnd() * 3f)]; YarnBall(at, col, Range(0.3f, 0.45f)); }
        }
    }

    void BeachDressing()
    {
        foreach (var b in _beach)
        {
            if (_used.Contains(new Vector2Int(b.x, b.y))) continue;
            float ax = b.x * Tile + 1f + Range(-0.5f, 0.5f), az = b.y * Tile + 1f + Range(-0.5f, 0.5f);
            float r = Rnd();
            var at = new Vector3(ax, SeabedAt(ax, az), az);
            if (at.y < WaterY + 0.05f) continue;   // the sand there is under water
            if (b.near == 1 && r < 0.16f) Palm(at);
            else if (r < 0.28f) RockAt(at, Range(0.4f, 0.9f));
            else if (b.near == 1 && r < 0.34f) FishRack(at, Range(0f, 180f));
            else if (b.near == 1 && r < 0.38f) { var col = Yarn[Mathf.FloorToInt(Rnd() * 3f)]; YarnBall(at, col, Range(0.3f, 0.45f)); }
            else if (b.near == 1 && r < 0.43f) Crate(_dressing, at, Range(0.4f, 0.6f));
        }
    }

    // Rocks standing in the sea, clear of the strait and the jetty, each on a foot down to the seabed; none behind the
    // island (Behind; as the mockup: counted, its own draws skipped).
    void SeaRocks()
    {
        int jettyX = _pathRight[_pathRight.Count - 1].x;
        for (int n = 0, tries = 0; n < 16 && tries < 400; tries++)
        {
            float x = Range(-6f, 46f), y = Range(CY0 - 4f, 50f);
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            if (x > 14f && x < 26f && y < CY0 + 1) continue;
            if (Mathf.Abs(y - 24.5f) < 3f && x > jettyX) continue;
            int near = 9;
            for (int j = -6; j <= 6; j++)
                for (int i = -6; i <= 6; i++)
                    if (Land(cx + i, cy + j)) near = Mathf.Min(near, Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)));
            if (near < 3 || near > 6) continue;
            float size = Range(0.6f, 1.6f), baseY = WaterY - 0.3f, foot = SeabedAt(x * Tile, y * Tile) - 0.2f;
            if (Behind(x * Tile, y * Tile)) { n++; continue; }
            RockAt(new Vector3(x * Tile, baseY, y * Tile), size);
            if (foot < baseY)
            {
                float yaw = Range(0f, 90f);
                Box(_dressing, new Vector3(x * Tile, (baseY + foot) / 2f + 0.05f, y * Tile), new Vector3(size * 0.85f, baseY - foot + 0.1f, size * 0.7f), RockDark, true,
                        new Vector3(0f, yaw, 0f));
            }
            n++;
        }
    }

    void IsletsBuild()
    {
        foreach (var (x, z, s) in Islets)
        {
            Box(_dressing, new Vector3(x, WaterY + 0.25f, z), new Vector3(s * 1.4f, 0.5f, s * 1.1f), Grass, true);
            Palm(new Vector3(x + 0.5f, WaterY + 0.5f, z));
            RockAt(new Vector3(x - s * 0.6f, WaterY, z + 0.5f), 0.9f);
        }
    }

    // ---------- the sea's surface (Game/Water), reading the depth field ----------

    void Water()
    {
        var tex = new Texture2D(SeaN, SeaN, TextureFormat.R8, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "SeaDepth" };
        var data = new byte[SeaN * SeaN];
        for (int i = 0; i < data.Length; i++) data[i] = (byte)Mathf.RoundToInt(Mathf.Clamp(_seaDepth[i], 0f, 6f) / 6f * 255f);
        tex.SetPixelData(data, 0);
        tex.Apply(false, true);

        var shader = Shader.Find("Game/Water");
        if (shader == null) { Debug.LogError("[CatIsland] shader Game/Water not found."); return; }
        var mat = new Material(shader) { name = "CatIslandWater" };
        mat.SetTexture("_DepthTex", tex);
        mat.SetVector("_Area", new Vector4(SeaX0, SeaZ0, SeaSize, SeaSize));

        var mesh = SeaSurface();
        var sea = new GameObject("Water") { layer = gameObject.layer };
        sea.transform.SetParent(transform, false);
        sea.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = sea.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // The water's surface, as few triangles as it can be (as the mockup's). One quadtree over a 512-unit square round
    // the island: squares stay as big as they can, and only along the shore, where the water laps onto the terrain just
    // round its level (ShoreLo..ShoreHi), do they go down to 0.5 units, so the edge it draws on the sand and rocks is
    // smooth. Out at sea a square is hundreds of units across: the long low waves need nothing more, and the colour,
    // the clear shallows and the foam come from the depth texture, per pixel. None under the land or under dry sand.
    // Each square with neighbours' corners on its sides is a fan through them, so no crack opens between sizes; a plain
    // one is 2 triangles. Past the square, to the horizon, a few huge triangles.
    Mesh SeaSurface()
    {
        const float Size = 176f, Root = 16f, Fine = 0.5f, ShoreLo = -0.4f, ShoreHi = 0.8f, Far = 2600f;   // x -48..128, z -24..152 the size the user marked; past it, huge triangles to the horizon
        const int N = (int)(Size / Fine), W = N + 1;
        float X0 = -48f, Z0 = -24f;
        // Depth at every grid point, then per cell: does the shore cross it, and can any of it be seen (prefix sums).
        var dep = new float[W * W];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++) dep[j * W + i] = DepthAt(X0 + i * Fine, Z0 + j * Fine);
        var fineSum = new int[W * W];
        var seenSum = new int[W * W];
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float d0 = dep[j * W + i], d1 = dep[j * W + i + 1], d2 = dep[(j + 1) * W + i], d3 = dep[(j + 1) * W + i + 1];
                float lo = Mathf.Min(Mathf.Min(d0, d1), Mathf.Min(d2, d3)), hi = Mathf.Max(Mathf.Max(d0, d1), Mathf.Max(d2, d3));
                float cx = X0 + (i + 0.5f) * Fine, cz = Z0 + (j + 0.5f) * Fine;
                int fine = hi > ShoreLo && lo < ShoreHi ? 1 : 0;
                int seen = hi >= -0.15f && !Land(Mathf.FloorToInt(cx / Tile), Mathf.FloorToInt(cz / Tile)) ? 1 : 0;
                int k = (j + 1) * W + i + 1, l = (j + 1) * W + i, u = j * W + i + 1, ul = j * W + i;
                fineSum[k] = fine + fineSum[l] + fineSum[u] - fineSum[ul];
                seenSum[k] = seen + seenSum[l] + seenSum[u] - seenSum[ul];
            }
        int Sum(int[] S, int i, int j, int n) => S[(j + n) * W + i + n] - S[j * W + i + n] - S[(j + n) * W + i] + S[j * W + i];
        var leaves = new List<(float x, float z, float size)>();
        void Split(int i, int j, int n)
        {
            if (Sum(seenSum, i, j, n) == 0) return;
            if (n > 1 && Sum(fineSum, i, j, n) > 0)
            {
                int h = n / 2;
                Split(i, j, h); Split(i + h, j, h); Split(i, j + h, h); Split(i + h, j + h, h);
                return;
            }
            leaves.Add((X0 + i * Fine, Z0 + j * Fine, n * Fine));
        }
        const int RootN = (int)(Root / Fine);
        for (int j = 0; j < N; j += RootN) for (int i = 0; i < N; i += RootN) Split(i, j, RootN);
        (int, int) Key(float x, float z) => (Mathf.RoundToInt(x / Fine), Mathf.RoundToInt(z / Fine));
        var corners = new HashSet<(int, int)>();
        foreach (var (x, z, sz) in leaves)
        {
            corners.Add(Key(x, z)); corners.Add(Key(x + sz, z)); corners.Add(Key(x, z + sz)); corners.Add(Key(x + sz, z + sz));
        }
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var index = new Dictionary<(int, int), int>();
        int Vert(float x, float z)
        {
            var key = Key(x, z);
            if (!index.TryGetValue(key, out int v)) { index[key] = v = verts.Count; verts.Add(new Vector3(x, WaterY, z)); }
            return v;
        }
        int Extra(float x, float z) { verts.Add(new Vector3(x, WaterY, z)); return verts.Count - 1; }
        void Tri(int a, int b, int c)   // wound to face up (Unity: Cross(b - a, c - a) points to the front)
        {
            Vector3 u = verts[b] - verts[a], v = verts[c] - verts[a];
            if (u.z * v.x - u.x * v.z > 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }
        var ring = new List<int>();
        foreach (var (x, z, sz) in leaves)
        {
            ring.Clear();
            // A square's corners, plus any neighbour's corners along its sides.
            void Side(float x0, float z0, float dx, float dz)
            {
                ring.Add(Vert(x0, z0));
                for (float t = Fine; t < sz - 1e-3f; t += Fine)
                    if (corners.Contains(Key(x0 + dx * t, z0 + dz * t))) ring.Add(Vert(x0 + dx * t, z0 + dz * t));
            }
            Side(x, z, 1f, 0f); Side(x + sz, z, 0f, 1f); Side(x + sz, z + sz, -1f, 0f); Side(x, z + sz, 0f, -1f);
            if (ring.Count == 4) { Tri(ring[0], ring[1], ring[2]); Tri(ring[0], ring[2], ring[3]); continue; }   // a plain square: 2
            int c = Extra(x + sz / 2f, z + sz / 2f);
            for (int i = 0; i < ring.Count; i++) Tri(c, ring[i], ring[(i + 1) % ring.Count]);
        }
        // To the horizon: each side a fan from the far corners to the square's edge points.
        float X1 = X0 + Size, Z1 = Z0 + Size;
        List<int> Edge(System.Func<Vector2, bool> onEdge, System.Func<Vector2, float> along)
        {
            var pts = new List<Vector2>();
            foreach (var k in index.Keys)
            {
                var p = new Vector2(k.Item1 * Fine, k.Item2 * Fine);
                if (onEdge(p)) pts.Add(p);
            }
            pts.Sort((p, q) => along(p).CompareTo(along(q)));
            var list = new List<int>();
            foreach (var p in pts) list.Add(Vert(p.x, p.y));
            return list;
        }
        bool Near(float a, float b) => Mathf.Abs(a - b) < 1e-3f;
        var sides = new (List<int> pts, int o0, int o1)[]
        {
            (Edge(p => Near(p.y, Z0), p => p.x), Extra(X0 - Far, Z0 - Far), Extra(X1 + Far, Z0 - Far)),
            (Edge(p => Near(p.x, X1), p => p.y), Extra(X1 + Far, Z0 - Far), Extra(X1 + Far, Z1 + Far)),
            (Edge(p => Near(p.y, Z1), p => -p.x), Extra(X1 + Far, Z1 + Far), Extra(X0 - Far, Z1 + Far)),
            (Edge(p => Near(p.x, X0), p => -p.y), Extra(X0 - Far, Z1 + Far), Extra(X0 - Far, Z0 - Far)),
        };
        if (Far > 0f) foreach (var (pts, o0, o1) in sides)
        {
            if (pts.Count < 2) continue;
            int mid = (pts.Count - 1) / 2;
            for (int i = 0; i < pts.Count - 1; i++) Tri(i < mid ? o0 : o1, pts[i], pts[i + 1]);
            Tri(o0, o1, pts[mid]);
        }
        var mesh = new Mesh { name = "Sea", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(verts);
        var normals = new Vector3[verts.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- the dogs' ship: docked at the bridge, or sailing in ----------

    // The ship comes out of the fog at the map's edge (z 0) and sails in on a curve, slowing as it comes. It still has a
    // little way on at the bridge: it runs on a touch past its mark and drifts back, pitching and rolling. As soon as it
    // is back on its mark it lands (sails furl, masts go down, the ramp slides out of the bow onto the bridge), the
    // rocking still dying away under it. As the mockup's (Docs/ui-mockups/cat-island.html).
    const float ArriveTime = 7f;
    const float SailSpeed = 4.5f;       // units a second, on average, straight in (SailIn)
    const float Coast = 0.7f;           // how much of the run in is eased to a stop; the rest is the way it still has on at the bridge
    const float SurgeDecay = 0.45f;     // seconds for the run past its mark to drop to a third
    const float SettleDecay = 0.9f;     // seconds for the swaying to drop to a third
    const float LandAfter = 0.9f;       // seconds from reaching its mark to the order to land (it is back on its mark by then)
    const float SwayTime = 5f;          // seconds after which the sway is too small to matter
    const float SurgeRate = 2.2f, PitchRate = 2.6f, RollRate = 1.9f;        // radians a second of the dying sway
    const float PitchKick = 0.03f, RollKick = 0.035f, HeaveKick = 0.06f;    // how hard the stop sets it pitching (rad), rolling (rad), bobbing
    const float IdleRoll = 0.012f, IdleHeave = 0.03f;                       // the gentle rocking at sea

    Vector3 _dock, _arriveFrom, _arriveVia, _along;
    float _arrival = -1f, _settle = -1f, _arriveTime = ArriveTime, _idleSway, _arriveSpeed, _heading;

    void DockShip()
    {
        // Its bow toward the island; the ramp's end meets the bridge's end, its deck level with the bridge.
        Ship = DogShip.Create(transform, ShipWidth, BattleColors.PlayerStructure, Vector3.forward);
        const float Deck = 0.02f, RampLength = 0.6f, Bow = -1.2f;   // DogShip's own, in hold widths
        _dock = new Vector3(40f, -Deck * ShipWidth, 19 * Tile - (RampLength - Bow) * ShipWidth);
        Ship.Landed = true;
        Ship.Settle();
        FromTheFog();
        PlaceShip(1f);
        Sway(0f);
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(AsternId)) _sea = r.sharedMaterial;
    }

    // Out of the distance fog (thick 100 from the battle camera), on a curve, to the dock.
    void FromTheFog() =>
        Course(new Vector3(_dock.x + 18f, _dock.y, -8f), new Vector3(_dock.x, _dock.y, (_dock.z - 8f) / 2f), ArriveTime);

    void Course(Vector3 from, Vector3 via, float seconds)
    {
        (_arriveFrom, _arriveVia, _arriveTime) = (from, via, seconds);
        _along = (_dock - _arriveVia).normalized;
        float length = 0f;
        Vector3 p = _arriveFrom;
        for (int i = 1; i <= 64; i++) { Vector3 q = OnCurve(i / 64f); length += Vector3.Distance(p, q); p = q; }
        _arriveSpeed = (1f - Coast) * length / _arriveTime;   // units a second, as it reaches its mark
    }

    // Under a camera that stays where it is: straight in from just outside its view, then lands as ever. Answers the
    // seconds until it lands.
    public float SailIn(Camera view)
    {
        const float Bow = 4.35f, BowSide = 2.2f, Least = 8f, Most = 30f;   // the bow, from the ship's middle; how far out it may start
        float away = Least;
        bool Seen(float side) =>
            view.WorldToViewportPoint(transform.TransformPoint(_dock + new Vector3(side, 0f, Bow - away))).x > 0f;
        while (away < Most && (Seen(BowSide) || Seen(-BowSide))) away += 0.5f;
        Vector3 from = _dock + Vector3.back * away;
        Course(from, (from + _dock) / 2f, away / SailSpeed);
        PutToSea();
        return _arriveTime + LandAfter;
    }

    public void Arrive()
    {
        FromTheFog();
        PutToSea();
    }

    void PutToSea()
    {
        Ship.Landed = false;
        Ship.Settle();
        _arrival = 0f;
        _settle = -1f;
        _idleSway = _way = 1f;
        PlaceShip(0f);
    }

    // Stops an arrival under way at the dock.
    public void StopArrival()
    {
        StopShot();
        if (_arrival < 0f && _settle < 0f) return;
        _arrival = _settle = -1f;
        PlaceShip(1f);
    }

    Vector3 OnCurve(float s)
    {
        float a = 1f - s;
        return a * a * _arriveFrom + 2f * a * s * _arriveVia + s * s * _dock;
    }

    void PlaceShip(float s, float surge = 0f)
    {
        float a = 1f - s;
        Vector3 tangent = 2f * a * (_arriveVia - _arriveFrom) + 2f * s * (_dock - _arriveVia);
        _shipAt = OnCurve(s) + _along * surge;
        // Its bow is its local -z.
        _heading = Mathf.Atan2(-tangent.x, -tangent.z) * Mathf.Rad2Deg;
    }

    Vector3 _shipAt;

    void Arrival(float dt)
    {
        if (_arrival >= 0f)
        {
            _arrival += dt;
            if (_arrival < _arriveTime)
            {
                float u = _arrival / _arriveTime;
                PlaceShip(Coast * (1f - (1f - u) * (1f - u)) + (1f - Coast) * u);
            }
            else { _settle = _arrival - _arriveTime; _arrival = -1f; }
        }
        else if (_settle >= 0f) _settle += dt;
        if (_settle >= 0f)
        {
            // Past its mark and back: starts at the speed it came in with, dying away; the sway goes on dying under the
            // landing.
            PlaceShip(1f, _arriveSpeed / SurgeRate * Mathf.Exp(-_settle / SurgeDecay) * Mathf.Sin(SurgeRate * _settle));
            if (_settle >= LandAfter && !Ship.Landed) Ship.Landed = true;
            if (_settle >= SwayTime) { _settle = -1f; PlaceShip(1f); }
        }
        // The rocking at sea fades out as it comes in to stop, and back in when it puts to sea.
        float idle = Ship.Landed || _settle >= 0f || _arrival >= _arriveTime * 0.7f ? 0f : 1f;
        _idleSway += (idle - _idleSway) * Mathf.Min(1f, dt / 1.2f);
    }

    // The ship's wake on the sea (Wake.hlsl, measured for a ship of this width): thinning as it slows, dying away once
    // it is in.
    const float WashTime = 2.5f;
    static readonly int ShipId = Shader.PropertyToID("_Ship"), AsternId = Shader.PropertyToID("_Astern");
    Material _sea;
    float _way;

    void Wash(float dt)
    {
        if (_way <= 0f || _sea == null) return;
        _way = Mathf.MoveTowards(_way, _arrival >= 0f ? 1f - 0.5f * _arrival / _arriveTime : 0f, dt / WashTime);
        Vector3 astern = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;
        _sea.SetVector(ShipId, new Vector4(_shipAt.x, _shipAt.z, 1f, _way));
        _sea.SetVector(AsternId, new Vector4(astern.x, astern.z, 0f, 0f));
    }

    void Sway(float t)
    {
        float pitch = 0f, roll = Mathf.Sin(t * 0.9f) * IdleRoll * _idleSway, heave = Mathf.Sin(t * 1.3f) * IdleHeave * _idleSway;
        if (_settle >= 0f)
        {
            float k = _settle, fade = Mathf.Exp(-k / SettleDecay);
            pitch = -PitchKick * fade * Mathf.Sin(PitchRate * k);   // the bow (its -z) dips as it stops, then rocks back
            roll += RollKick * fade * Mathf.Sin(RollRate * k);
            heave -= HeaveKick * fade * Mathf.Sin(PitchRate * k);
        }
        Ship.transform.localPosition = _shipAt + Vector3.up * heave;
        Ship.transform.localRotation = Quaternion.Euler(0f, _heading, 0f) * Quaternion.Euler(pitch * Mathf.Rad2Deg, 0f, roll * Mathf.Rad2Deg);
    }

    // ---------- the docking shot ----------

    // Played over Arrive(), in one sweep with no stops: from just behind and above the helmsman, looking over the bow and
    // riding with the ship; drawing back and up into the air behind it, toward the cat base; round into the battle
    // camera's angle but aimed at the ship as it comes in, rocks and lands; drifting in on the admiral's hatch as his
    // chair comes up out of the roof; then, the angle kept, over to the battle camera's centre. Each pose follows the
    // ship as it moves; the camera runs through them on one smooth curve in time (Catmull-Rom), easing in only at the
    // start and out only at the end.
    static readonly float[] ShotKeys = { 0f, 3.5f, 6.5f, ArriveTime + LandAfter + 2.4f, ArriveTime + LandAfter + 5f };   // helm, air, ship, admiral, battle
    // Ship-local hold widths: over the helmsman's left shoulder, ahead of the ensign's staff; ahead over the bow.
    static readonly Vector3 HelmEye = new Vector3(-0.2f, 0.66f, 1.1f), HelmLook = new Vector3(0f, 0.3f, -1.6f);   // lowered with the sterncastle and the keep
    static readonly Vector3 AdmiralAt = new Vector3(0f, 0.35f, 0.305f);   // over the first admiral's hatch (the walled keep sets it back)
    const float AirBack = 13f, AirUp = 9f;   // units behind (astern of) and above the ship
    const float ShipFocusUp = 1.2f;          // the point watched on the ship, above its deck
    const float AdmiralNear = 0.8f;          // how much closer than the battle camera on the admiral
    const float HelmFov = 55f, AirFov = 38f;
    static readonly Vector3 CatBase = new Vector3(40f, 0f, 50f);

    Camera _shotCam;
    Vector3 _battleOffset;
    float _battleFov, _shot = -1f;
    Vector3? _focus;
    float _hold;   // seconds left before the shot and the ship start: both stand at their start

    public bool Shooting => _shot >= 0f;
    // How long the shot runs, start to the battle camera.
    public static float ShotLength => ShotKeys[ShotKeys.Length - 1];
    // Called as the shot runs, with the seconds left of it.
    public event System.Action<float> ShotRuns;
    // Called when the shot ends on the battle camera.
    public event System.Action ShotDone;

    // Runs the arrival with the camera on it; ends on the battle camera (pitch, yaw, distance, fov), looking at focus
    // (a world point), or at the bridge's middle when none is given. For the first hold seconds the camera and the
    // ship stand still at their start, then both set off (ShotLength does not count the hold).
    public void PlayShot(Camera cam, float pitch, float yaw, float distance, float fov, Vector3? focus = null, float hold = 0f)
    {
        _focus = focus;
        _shotCam = cam;
        _battleOffset = -(Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward) * distance;
        _battleFov = fov;
        Arrive();
        _hold = Mathf.Max(0f, hold);
        if (_hold > 0f) _arrival = -1f;   // at its start, not yet under way
        _shot = 0f;
        _shotCam.farClipPlane = RenderSettings.fogEndDistance + 10f;   // past the fog's end there is only its colour
    }

    void StopShot()
    {
        if (_shot < 0f) return;
        _shot = -1f;
        _hold = 0f;
        ShotRuns?.Invoke(0f);
        ShotDone?.Invoke();
    }

    // Cubic Hermite through values at the keys' times, tangents Catmull-Rom (none at the ends): continuous speed through
    // every key.
    static Vector4 Sweep(Vector4[] v, float t)
    {
        var k = ShotKeys;
        int i = 0;
        while (i < k.Length - 2 && t > k[i + 1]) i++;
        float h = k[i + 1] - k[i], u = Mathf.Clamp01((t - k[i]) / h);
        Vector4 Tangent(int j) => j == 0 || j == k.Length - 1 ? Vector4.zero : (v[j + 1] - v[j - 1]) / (k[j + 1] - k[j - 1]);
        float u2 = u * u, u3 = u2 * u;
        return v[i] * (2f * u3 - 3f * u2 + 1f) + Tangent(i) * (h * (u3 - 2f * u2 + u)) + v[i + 1] * (-2f * u3 + 3f * u2) + Tangent(i + 1) * (h * (u3 - u2));
    }

    void Shot(float dt)
    {
        if (_shot < 0f || _shotCam == null) return;
        if (_hold > 0f)
        {
            _hold -= dt;
            if (_hold > 0f) dt = 0f;
            else { dt = -_hold; _hold = 0f; _arrival = dt; }   // under way now, the hold's overshoot counted
        }
        _shot += dt;
        if (_shot >= ShotLength) { StopShot(); return; }
        ShotRuns?.Invoke(ShotLength - _shot);
        Transform ship = Ship.transform;
        Vector3 shipPos = ship.position, astern = Vector3.ProjectOnPlane(ship.forward, Vector3.up).normalized;
        Vector3 helmEye = ship.TransformPoint(HelmEye), helmLook = ship.TransformPoint(HelmLook);
        Vector3 airEye = shipPos + astern * AirBack;
        airEye.y = AirUp;
        Vector3 shipFocus = new Vector3(shipPos.x, ShipFocusUp, shipPos.z), shipEye = shipFocus + _battleOffset;
        Vector3 admiral = ship.TransformPoint(AdmiralAt), admiralEye = admiral + _battleOffset * AdmiralNear;
        Vector3 middle = _focus ?? transform.TransformPoint(BridgeMiddle), battleEye = middle + _battleOffset;
        Vector4 eye = Sweep(new[] { V(helmEye, HelmFov), V(airEye, AirFov), V(shipEye, _battleFov), V(admiralEye, _battleFov), V(battleEye, _battleFov) }, _shot);
        Vector3 look = Sweep(new[] { V(helmLook, 0f), V(transform.TransformPoint(CatBase), 0f), V(shipFocus, 0f), V(admiral, 0f), V(middle, 0f) }, _shot);
        _shotCam.transform.position = eye;
        _shotCam.transform.rotation = Quaternion.LookRotation((look - (Vector3)eye).normalized, Vector3.up);
        _shotCam.fieldOfView = eye.w;
    }

    static Vector4 V(Vector3 p, float w) => new Vector4(p.x, p.y, p.z, w);

    void Update()
    {
        float t = Time.time;
        Arrival(Time.deltaTime);
        Wash(Time.deltaTime);
        Sway(t);
        for (int i = 0; i < _flags.Count; i++) _flags[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 3f + i) * 0.25f * Mathf.Rad2Deg, 0f);
        if (_lampShade != null) _lampShade.localRotation = Quaternion.Euler(0f, t * 1.2f * Mathf.Rad2Deg, 0f);
        if (_boat != null)
        {
            _boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 0.04f * Mathf.Rad2Deg, 0f, 0f);
            var p = _boat.localPosition;
            p.y = WaterY + Mathf.Sin(t * 1.7f) * 0.04f;
            _boat.localPosition = p;
        }
    }

    // After every Update, the ship's and the gallery camera's, so the camera rides the ship without lagging a frame.
    void LateUpdate() => Shot(Time.deltaTime);
}
