using UnityEngine;
using UnityEngine.Rendering;

// The sea round an island, or with none in sight: its water, its floor and the sun's rays over it, drawn from the picture of
// its depths alone (DepthSea.hlsl), as Docs/ui-mockups/sea-depth.js draws it. No mesh is built for either: each is one flat
// square round the camera. Places are in the parent's frame. While it is there, whatever stands under its surface
// takes on the water's colour (GameSunk).
[DefaultExecutionOrder(150)]   // after whoever moves it on
public sealed class DepthSea : MonoBehaviour
{
    // The floor under it. Depths: Size by Size of them, 255 for 6 units, 0 where land stands; Inset: how many of them round
    // that still lie under the land's edge, for the surf to begin at the edge itself. Open: how deep the sea lies away from land; Relief: how much its floor rises and falls there, 0
    // flat; Sinking, SinksFrom: how fast it looks deeper, from how far off the depths' middle; Murk: how fast
    // what lies under water is lost in it on the way down, less is clearer; Rock: how far bare rock shows on its steep faces, dark in
    // its cracks and light along its edges, 0 none; Blocks: the floor in squares this wide, each at one height, as the land is, 0 none (Rock is
    // not asked then); Rise: their heights are whole steps of this, 0 steps of .8; Sides: the land's own walls stop at the water and the floor draws them from there down (its edges must lie on
    // the squares'); Earth: the island's own, linear, for the squares' sides; Endless: they go on past the picture; Turn, Shift: from a place here to its own in the depths.
    public sealed class Bed
    {
        public byte[] Depths;
        public int Size, Inset;
        public Vector4 Area = new(0f, 0f, 1f, 1f);
        public float Open = 4.4f, Relief, Sinking = .12f, SinksFrom = 55f, Murk = 1f, Rock, Blocks, Rise, Turn;
        public bool Sides, Endless;
        public Color Earth = new(.3916f, .1384f, .0452f);
        public Vector2 Shift;
        public Color32[] Water;   // shallow, middle, deep

        // How deep a square of that depth is drawn (DepthSea.hlsl, SquareAt).
        public float Stepped(float depth) => Rise > 0f ? Mathf.Max(1f, Mathf.Floor(depth / Rise + .5f)) * Rise : Mathf.Floor(depth / .8f) * .8f + .4f;

        // How deep the floor in squares is there, a place in its own frame.
        public float At(Vector2 at)
        {
            float Cell(float v, float from) => ((Mathf.Floor((v - from) / Blocks) + .5f) * Blocks) / Area.z * Size;
            int i = Mathf.FloorToInt(Cell(at.x, Area.x)), j = Mathf.FloorToInt(Cell(at.y, Area.y));
            return i < 0 || j < 0 || i >= Size || j >= Size ? Open : Stepped(Depths[j * Size + i] * 6f / 255f);
        }

        // The same floor under an island that stands at that scale in the sea's frame.
        public Bed Scaled(float by)
        {
            Depths = System.Array.ConvertAll(Depths, d => d < Ashore ? d : (byte)Mathf.Max(Shallowest, Mathf.RoundToInt(d * by)));
            Area *= by;
            (Open, Relief, Blocks, Rise) = (Open * by, Relief * by, Blocks * by, Rise * by);
            return this;
        }

        // Banks and hollows away from land too, going on without end.
        public Bed Banked()
        {
            (Open, Relief, Rise, Sinking, Murk, Endless) = (5.2f, 2.6f, 0f, 0f, .4f, true);
            return this;
        }
    }

    const float Half = 500f, Reach = 16f;   // past any camera's far end; the furthest out from land the surf asks for (DepthSea.hlsl, SEA_REACH)
    const byte Ashore = 15, Shallowest = 17;   // of the depths, for a floor in squares: below the first is land; the least a square of sea has
    const int NoiseSize = 256, MostRocks = 4;

    static readonly int NoiseId = Shader.PropertyToID("_SeaNoise"), SunkId = Shader.PropertyToID("_SeaSunk");
    static readonly int SunkNearId = Shader.PropertyToID("_SeaSunkNear"), SunkFarId = Shader.PropertyToID("_SeaSunkFar");
    static readonly int DepthId = Shader.PropertyToID("_DepthTex"), LiesId = Shader.PropertyToID("_LiesTex"), AreaId = Shader.PropertyToID("_Area"), PlaceId = Shader.PropertyToID("_Place");
    static readonly int BedId = Shader.PropertyToID("_Bed"), MoveId = Shader.PropertyToID("_Move"), LightId = Shader.PropertyToID("_Light");
    static readonly int ShallowId = Shader.PropertyToID("_Shallow"), MidId = Shader.PropertyToID("_Mid"), DeepId = Shader.PropertyToID("_Deep");
    static readonly int DeepTintId = Shader.PropertyToID("_DeepTint"), FoamId = Shader.PropertyToID("_Foam"), SunSideId = Shader.PropertyToID("_SunSide");
    static readonly int HitId = Shader.PropertyToID("_Hit"), RocksId = Shader.PropertyToID("_Rocks");
    static readonly int ToneId = Shader.PropertyToID("_Tone"), SunId = Shader.PropertyToID("_Sun"), MurkId = Shader.PropertyToID("_Murk"), RockId = Shader.PropertyToID("_Rock");
    static readonly int BlocksId = Shader.PropertyToID("_Blocks"), EarthId = Shader.PropertyToID("_Earth");

    static readonly BattleLights.Look Day = new();   // the sea's part of a look is by day unless it says otherwise

    static Texture2D _noise;
    static byte[] _dice;   // the noise, as _noise has it
    static readonly System.Collections.Generic.Dictionary<float, Texture2D> _lies = new();   // by how wide the squares are
    static DepthSea _over;   // whose water things stand under

    readonly Vector4[] _rocks = new Vector4[MostRocks];
    Mesh _square, _beams;
    Texture2D _bed;
    float _sinksFrom, _murk;
    Vector4 _place;
    bool _inSquares;
    Material _water, _floor, _rays;
    Material[] _both;   // the water and its floor
    Color _near, _far;
    Vector4 _tone;   // of the sun's rays

    // What falls on the water, as the shaders take it; for whatever else lies on it (ShipWake).
    public Color Lit { get; private set; }

    // Toward the sun; none: the scene's own. For a sea seen by a camera with its own light (the lobby's).
    public Vector3? Sun { get; set; }

    // For a sea that runs past a ship standing at 0, 0 (OceanStage).
    public float? Clock { get; set; }           // seconds; none: the game's
    public float Run { get; set; }              // how far it has run by, toward +z
    public bool Land { get; set; } = true;      // the depths count; off: open sea all over
    public bool Hull { get; set; }              // foam round the ship at 0, 0, and round the Rocks
    public Vector4 Hit { get; set; } = new(0f, 0f, -1f, 0f);   // a shot fallen: x, z, seconds since, below 0 none
    public float Shine { get; set; } = 1f;      // how much of the sun's rays is seen
    public Vector4[] Rocks => _rocks;           // x, z, how wide

    // Where the island has been laid on a running sea: from a spot of the sea to its own in the depths, the turn being the Bed's.
    public void Lay(Vector2 shift)
    {
        _place.z = shift.x;
        _place.w = shift.y;
        foreach (var part in _both) part.SetVector(PlaceId, _place);
    }

    // level: of its surface. beams: where the sun's rays fall: x, z, how wide, their own rhythm.
    public static DepthSea Create(Transform parent, float level, Bed bed, Vector4[] beams)
    {
        var root = new GameObject("Sea") { layer = parent.gameObject.layer };
        root.transform.SetParent(parent, false);
        root.transform.localPosition = Vector3.up * level;
        var sea = root.AddComponent<DepthSea>();
        sea.Build(bed, beams);
        return sea;
    }

    void Build(Bed bed, Vector4[] beams)
    {
        Noise();
        _square = new Mesh { name = "Sea" };
        _square.vertices = new[] { new Vector3(-Half, 0f, -Half), new Vector3(-Half, 0f, Half), new Vector3(Half, 0f, Half), new Vector3(Half, 0f, -Half) };
        _square.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        _square.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);   // it goes with the camera: always seen
        _floor = Show("Floor", _square, "Look/SeaFloor");
        _water = Show("Water", _square, "Look/SeaWater");
        _both = new[] { _floor, _water };
        (_sinksFrom, _murk) = (bed.SinksFrom, bed.Murk);
        _inSquares = bed.Blocks > 0f;
        var area = bed.Area;
        float fades = 0f;
        if (bed.Depths != null) _bed = _inSquares ? Squares(bed, out area, out fades) : Picture(bed);
        float turn = bed.Turn * Mathf.Deg2Rad;
        _place = new Vector4(Mathf.Cos(turn), Mathf.Sin(turn), bed.Shift.x, bed.Shift.y);
        foreach (var part in _both)
        {
            if (_bed != null) part.SetTexture(DepthId, _bed);
            part.SetVector(AreaId, area);
            part.SetVector(PlaceId, _place);
            part.SetVector(BedId, new Vector4(bed.Open, bed.Relief, bed.Open + bed.Relief * .62f, bed.Sinking));
            part.SetFloat(MurkId, _murk);
            part.SetFloat(RockId, bed.Rock);
            if (_inSquares)
            {
                part.EnableKeyword("SEA_BLOCKS");
                part.SetVector(BlocksId, new Vector4(bed.Blocks, bed.Endless ? 0f : fades, bed.Rise, 0f));
                part.SetVector(EarthId, bed.Earth);
                if (bed.Relief > 0f) part.SetTexture(LiesId, Lies(bed.Blocks));
            }
            part.SetColor(ShallowId, bed.Water[0]);
            part.SetColor(MidId, bed.Water[1]);
            part.SetColor(DeepId, bed.Water[2]);
        }
        (_near, _far) = (((Color)bed.Water[0]).linear, Color.Lerp(((Color)bed.Water[1]).linear, ((Color)bed.Water[2]).linear, 1f - _murk));
        _beams = Beams(beams);
        _rays = Show("Rays", _beams, "Look/SunRays");
        Light(null);
    }

    // look: null by day.
    public void Light(BattleLights.Look look)
    {
        look ??= Day;
        Lit = look.sea.linear;
        Color deep = look.deep.linear, foam = look.foam.linear, tone = look.sun.linear;
        foreach (var part in _both)
        {
            part.SetVector(LightId, new Vector4(Lit.r, Lit.g, Lit.b, look.glint));
            part.SetVector(DeepTintId, new Vector4(deep.r, deep.g, deep.b, 1f));
            part.SetVector(FoamId, new Vector4(foam.r, foam.g, foam.b, look.clear));
        }
        _tone = new Vector4(tone.r, tone.g, tone.b, look.rays);
        Sink();
    }

    void OnEnable()
    {
        _over = this;
        Sink();
    }

    void OnDisable()
    {
        if (_over != this) return;
        _over = null;
        Shader.SetGlobalVector(SunkId, Vector4.zero);
    }

    void Sink()
    {
        if (_over != this || _water == null) return;
        Vector3 at = transform.position;
        Shader.SetGlobalVector(SunkId, new Vector4(at.x, at.z, at.y, _murk / transform.lossyScale.y));
        Color near = _near * Lit * 1.1f;
        near.a = _inSquares ? 1f : 0f;
        Shader.SetGlobalVector(SunkNearId, near);
        Shader.SetGlobalVector(SunkFarId, _far * Lit * 1.1f);
    }

    void LateUpdate()
    {
        float clock = Clock ?? Time.time;
        Vector3 sun = Sun ?? -RenderSettings.sun.transform.forward, side = transform.InverseTransformDirection(sun);
        Vector2 toward = new Vector2(side.x, side.z).normalized;
        foreach (var part in _both)
        {
            part.SetVector(MoveId, new Vector4(clock, Run, Land ? 1f : 0f, _sinksFrom));
            part.SetVector(SunSideId, toward);
            part.SetVector(HitId, new Vector4(Hit.x, Hit.y, Hit.z, Hull ? 1f : 0f));
        }
        if (Hull) foreach (var part in _both) part.SetVectorArray(RocksId, _rocks);
        _rays.SetVector(SunId, new Vector4(sun.x, sun.y, sun.z, clock));
        _rays.SetVector(ToneId, new Vector4(_tone.x, _tone.y, _tone.z, _tone.w * Shine));
        Sink();
    }

    Material Show(string name, Mesh mesh, string look)
    {
        var piece = new GameObject(name) { layer = gameObject.layer };
        piece.transform.SetParent(transform, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        var material = new Material(AssetService.Get<Material>(look));
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return material;
    }

    // For the shaders: the depth in r, how far out from the nearest land in g, up to Reach (two passes over the picture, each
    // spot asking its neighbours); how steep the floor is in b, 255 for 2.5 to 1; how much deeper it lies than what is round about
    // in a, 128 for level, 100 to a unit. Docs/ui-mockups/sea-depth.js has the same.
    static Texture2D Picture(Bed bed)
    {
        const float Aslant = 1.41421356f;
        int n = bed.Size;
        var far = new float[n * n];
        System.Array.Fill(far, 1e6f);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                if (bed.Depths[j * n + i] != 0) continue;
                int left = Mathf.Max(0, i - bed.Inset), right = Mathf.Min(n - 1, i + bed.Inset), last = Mathf.Min(n - 1, j + bed.Inset);
                for (int row = Mathf.Max(0, j - bed.Inset); row <= last; row++) System.Array.Clear(far, row * n + left, right - left + 1);
            }
        for (int pass = 0; pass < 2; pass++)
        {
            int step = pass == 0 ? 1 : -1, first = pass == 0 ? 0 : n - 1;
            for (int j = first; j >= 0 && j < n; j += step)
                for (int i = first; i >= 0 && i < n; i += step)
                {
                    int at = j * n + i, behind = i - step, row = at - step * n;
                    bool before = behind >= 0 && behind < n, after = i + step >= 0 && i + step < n;
                    float d = far[at];
                    if (before) d = Mathf.Min(d, far[at - step] + 1f);
                    if (j != first)
                    {
                        d = Mathf.Min(d, far[row] + 1f);
                        if (before) d = Mathf.Min(d, far[row - step] + Aslant);
                        if (after) d = Mathf.Min(d, far[row + step] + Aslant);
                    }
                    far[at] = d;
                }
        }
        var all = new byte[n * n * 4];
        float step1 = bed.Area.z / n, scale = step1 / Reach * 255f;
        float At(int i, int j) => bed.Depths[Mathf.Clamp(j, 0, n - 1) * n + Mathf.Clamp(i, 0, n - 1)] * (6f / 255f);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int k = j * n + i;
                float across = At(i + 1, j) - At(i - 1, j), along = At(i, j + 1) - At(i, j - 1);
                float round = (At(i + 2, j) + At(i - 2, j) + At(i, j + 2) + At(i, j - 2) + At(i + 1, j + 1) + At(i - 1, j + 1) + At(i + 1, j - 1) + At(i - 1, j - 1)) / 8f;
                all[k * 4] = bed.Depths[k];
                all[k * 4 + 1] = (byte)Mathf.Clamp((far[k] - .5f) * scale, 0f, 255f);
                all[k * 4 + 2] = (byte)Mathf.Min(255f, Mathf.Sqrt(across * across + along * along) / (2f * step1) / 2.5f * 255f);
                all[k * 4 + 3] = (byte)Mathf.Clamp(128f + 100f * (At(i, j) - round), 0f, 255f);
            }
        var picture = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { name = "Sea depths", wrapMode = TextureWrapMode.Clamp };
        picture.LoadRawTextureData(all);
        picture.Apply(false, true);
        return picture;
    }

    // For a floor in squares: Fine by Fine points each. r: the square's depth, 0 on land with Sides; g: how far the point is from the
    // land's edge and one more, less than nothing on land, so that between two points the edge itself comes out right. It is
    // measured in squares too, straight or slantwise alike, for the surf to turn the land's corners as sharply as the land does.
    // Only what lies about the land is kept (area), and the floor is lost before that ends (fades).
    const int Fine = 4;
    static Texture2D Squares(Bed bed, out Vector4 area, out float fades)
    {
        int n = bed.Size, per = Mathf.RoundToInt(bed.Blocks * n / bed.Area.z), m = n / per;
        var land = new bool[m * m];
        for (int j = 0; j < m; j++)
            for (int i = 0; i < m; i++) land[j * m + i] = bed.Depths[(j * per + per / 2) * n + i * per + per / 2] < Ashore;
        bool Sea(int i, int j) => i >= 0 && j >= 0 && i < m && j < m && !land[j * m + i];
        Vector2Int least = new(m, m), most = new(-1, -1);
        for (int j = 0; j < m; j++)
            for (int i = 0; i < m; i++)
            {
                if (!land[j * m + i] || !(Sea(i + 1, j) || Sea(i - 1, j) || Sea(i, j + 1) || Sea(i, j - 1))) continue;
                var at = new Vector2Int(i, j);
                least = Vector2Int.Min(least, at);
                most = Vector2Int.Max(most, at);
            }
        int round = Mathf.CeilToInt(3f * (Reach + 2f) / bed.Blocks);
        int i0 = Mathf.Max(0, least.x - round), i1 = Mathf.Min(m, most.x + round + 1), j0 = Mathf.Max(0, least.y - round), j1 = Mathf.Min(m, most.y + round + 1);
        int wide = i1 - i0, deep = j1 - j0;
        fades = Mathf.Max(8f, Mathf.Min(least.x - i0, i1 - 1 - most.x, least.y - j0, j1 - 1 - most.y) * bed.Blocks - 12f);
        area = new Vector4(bed.Area.x + i0 * bed.Blocks, bed.Area.y + j0 * bed.Blocks, wide * bed.Blocks, deep * bed.Blocks);
        int across = wide * Fine, down = deep * Fine;
        float point = bed.Blocks / Fine;
        var steps = new int[across * down];   // points to the nearest one on land
        // The land as it was drawn, not as the squares have it: its edge may run through the middle of one. Shallows are land's edge with an
        // Inset; without one they are a ledge under the water, no shore.
        int shore = bed.Inset > 0 ? Ashore : 1;
        bool Ground(int i, int j) => bed.Depths[j * n + i] < shore;
        for (int y = 0; y < down; y++)
            for (int x = 0; x < across; x++)
                steps[y * across + x] = Ground(i0 * per + (2 * x + 1) * per / (2 * Fine), j0 * per + (2 * y + 1) * per / (2 * Fine)) ? 0 : across + down;
        void Nearer(int x, int y, int u, int v)
        {
            if (u >= 0 && v >= 0 && u < across && v < down) steps[y * across + x] = Mathf.Min(steps[y * across + x], steps[v * across + u] + 1);
        }
        for (int y = 0; y < down; y++)
            for (int x = 0; x < across; x++)
            {
                Nearer(x, y, x - 1, y);
                for (int u = -1; u <= 1; u++) Nearer(x, y, x + u, y - 1);
            }
        for (int y = down - 1; y >= 0; y--)
            for (int x = across - 1; x >= 0; x--)
            {
                Nearer(x, y, x + 1, y);
                for (int u = -1; u <= 1; u++) Nearer(x, y, x + u, y + 1);
            }
        var all = new byte[across * down * 2];
        for (int j = j0; j < j1; j++)
            for (int i = i0; i < i1; i++)
            {
                bool ashore = land[j * m + i];
                int sum = 0;
                if (!ashore)
                    for (int v = -1; v <= 0; v++)
                        for (int u = -1; u <= 0; u++) sum += bed.Depths[(j * per + per / 2 + v) * n + i * per + per / 2 + u];
                byte depth = ashore ? bed.Sides ? (byte)0 : Shallowest : (byte)Mathf.Max(Shallowest, sum / 4);
                for (int y = (j - j0) * Fine; y < (j - j0 + 1) * Fine; y++)
                    for (int x = (i - i0) * Fine; x < (i - i0 + 1) * Fine; x++)
                    {
                        int k = y * across + x;
                        all[k * 2] = depth;
                        all[k * 2 + 1] = (byte)Mathf.Clamp(((steps[k] - .5f) * point + 1f) / Reach * 255f + .5f, 0f, 255f);
                    }
            }
        var picture = new Texture2D(across, down, TextureFormat.RG16, false, true) { name = "Sea squares", wrapMode = TextureWrapMode.Clamp };
        picture.LoadRawTextureData(all);
        picture.Apply(false, true);
        return picture;
    }

    // How the open floor lies, a point a square: r bank or hollow, g how rough (Docs/ui-mockups/sea-depth.js, lies).
    static Texture2D Lies(float blocks)
    {
        if (_lies.TryGetValue(blocks, out var laid) && laid != null) return laid;
        const int n = NoiseSize;
        float At(int i, int j, int channel) => _dice[((j & 255) * n + (i & 255)) * 4 + channel] / 255f;
        float Noise(float x, float y, int channel)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = Mathf.SmoothStep(0f, 1f, x - i), v = Mathf.SmoothStep(0f, 1f, y - j);
            return Mathf.Lerp(Mathf.Lerp(At(i, j, channel), At(i + 1, j, channel), u), Mathf.Lerp(At(i, j + 1, channel), At(i + 1, j + 1, channel), u), v);
        }
        var all = new byte[n * n * 2];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = ((i < n / 2 ? i : i - n) + .5f) * blocks, y = ((j < n / 2 ? j : j - n) + .5f) * blocks;
                float hill = Noise(x * .075f + 5.3f, y * .075f + 5.3f, 0) * .7f + Noise(x * .19f + 2.1f, y * .19f + 2.1f, 1) * .3f;
                int k = (j * n + i) * 2;
                all[k] = (byte)Mathf.RoundToInt(255f * (.22f + .78f * Mathf.SmoothStep(0f, 1f, (hill - .14f) / .5f)));
                all[k + 1] = (byte)Mathf.RoundToInt(255f * Noise(x * .45f + 7f, y * .45f + 7f, 0));
            }
        laid = new Texture2D(n, n, TextureFormat.RG16, false, true) { name = "Sea lies", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        laid.LoadRawTextureData(all);
        laid.Apply(false, true);
        return _lies[blocks] = laid;
    }

    static Mesh Beams(Vector4[] beams)
    {
        int n = beams.Length;
        var points = new Vector3[n * 4];
        var uv = new Vector2[n * 4];
        var own = new Vector4[n * 4];
        var triangles = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            for (int k = 0; k < 4; k++) (uv[i * 4 + k], own[i * 4 + k]) = (new Vector2(k & 1, k >> 1), beams[i]);
            int[] corners = { 0, 1, 2, 2, 1, 3 };
            for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + corners[k];
        }
        var mesh = new Mesh { name = "Sun rays", vertices = points, uv = uv, triangles = triangles };
        mesh.SetUVs(1, own);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        return mesh;
    }

    // The mockup's own random numbers, so every bank and patch lies where it has it.
    static void Noise()
    {
        if (_noise != null) return;
        var bytes = new byte[NoiseSize * NoiseSize * 4];
        uint s = 7;
        for (int i = 0; i < bytes.Length; i++)
        {
            s = unchecked(s * 1664525u + 1013904223u);
            bytes[i] = (byte)(s >> 24);
        }
        _noise = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, false, true)
            { name = "Sea noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        _noise.SetPixelData(_dice = bytes, 0);
        _noise.Apply(false, true);
        Shader.SetGlobalTexture(NoiseId, _noise);
    }

    void OnDestroy()
    {
        foreach (Object item in new Object[] { _square, _beams, _bed, _water, _floor, _rays })
            if (item != null) Destroy(item);
    }
}
