using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The opening's sea and sky: the water with the ship's wake, the rocks and flotsam she sails past, the banks of cloud
// that part as the camera comes down and the few that stand on the horizon.
public sealed partial class OceanStage
{
    const float Speed = 2.2f, Reach = 84f, SeaHalf = 210f;
    static readonly int OpacityId = Shader.PropertyToID("_Opacity"), GlowId = Shader.PropertyToID("_Glow");
    static readonly int FoggedId = Shader.PropertyToID("_Fogged"), BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ClockId = Shader.PropertyToID("_Clock"), RunId = Shader.PropertyToID("_Run"), WayId = Shader.PropertyToID("_Way");
    static readonly int HitId = Shader.PropertyToID("_Hit"), IsleId = Shader.PropertyToID("_Isle"), RocksId = Shader.PropertyToID("_Rocks");

    enum Kind { Rock, Barrel, Planks, Crate }

    // Few and far between, so that each is something met on the way: across, along, size.
    static readonly (Kind kind, float x, float z, float size)[] Met =
    {
        (Kind.Rock, -19f, 62f, 1.3f), (Kind.Rock, 24f, 104f, 1.6f), (Kind.Rock, -27f, 150f, 1.1f),
        (Kind.Barrel, 9.5f, 72f, 1f), (Kind.Planks, -10f, 112f, .95f), (Kind.Crate, 13f, 158f, .9f),
    };

    // Great and far off, no more than two in a picture.
    static readonly (Vector3 at, float size)[] Horizon =
    {
        (new(-24f, 14f, 188f), 13f), (new(84f, 19f, 187f), 9f), (new(-95f, 16f, -165f), 14f), (new(-190f, 20f, 13f), 11f),
        (new(185f, 24f, -30f), 17f),
    };

    sealed class Passing
    {
        public Transform Body;
        public bool Rock, Gone;
        public float X, Z, Size, Turn, Slow;
    }

    sealed class Bank
    {
        public Transform[] Sides;
        public Material Look;
    }

    readonly List<Passing> _passing = new();
    readonly List<Object> _owned = new();
    readonly Bank[] _banks = new Bank[2];
    readonly Vector4[] _rocks = new Vector4[3];
    readonly Plane[] _frame = new Plane[6];
    Material _water;
    Texture _shore;
    Vector4 _shoreArea, _hit = new(0f, 0f, -1f, 0f);
    float _way = 1f, _run, _parted;
    bool _sailing = true;

    void BuildSea()
    {
        var plane = Own(new Mesh { name = "Open sea" });
        plane.vertices = new[]
        {
            new Vector3(-SeaHalf, 0f, -SeaHalf), new Vector3(-SeaHalf, 0f, SeaHalf),
            new Vector3(SeaHalf, 0f, SeaHalf), new Vector3(SeaHalf, 0f, -SeaHalf)
        };
        plane.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        _water = Own(new Material(sea));
        if (_shore != null)
        {
            _water.SetTexture("_ShoreTex", _shore);
            _water.SetVector("_ShoreArea", _shoreArea);
        }
        Piece(transform, plane, _water).transform.localPosition = Vector3.up * SeaLevel;

        BuildClouds();
        for (int i = 0; i < Met.Length; i++) _passing.Add(Afloat(i));
    }

    // Shot at, she loses her way: with the island in sight the sea stands still.
    public void StopSailing() => _sailing = false;

    void Drift(float dt)
    {
        _way = Mathf.MoveTowards(_way, _sailing ? 1f : 0f, dt * .7f);
        _run += dt * Speed * _way;
        GeometryUtility.CalculateFrustumPlanes(_view, _frame);
        int rocks = 0;
        foreach (var o in _passing)
        {
            // Stopped, those out of the picture go, never seen to vanish.
            if (_sailing) o.Gone = false;
            else if (!GeometryUtility.TestPlanesAABB(_frame, new Bounds(o.Body.position, Vector3.one * 6f))) o.Gone = true;
            o.Body.gameObject.SetActive(!o.Gone);
            float z = Mathf.Repeat(o.Z + _run * o.Slow, Reach * 2f) - Reach, edge = Ease((Reach - Mathf.Abs(z)) / 9f);
            float t = _clock * 1.3f + o.Turn;
            o.Body.localPosition = new Vector3(o.X, SeaLevel + (o.Rock ? 0f : .07f * Mathf.Sin(t)), z);
            o.Body.localScale = Vector3.one * Mathf.Max(.001f, o.Size * edge);
            o.Body.localRotation = o.Rock ? Quaternion.Euler(0f, o.Turn, 0f)
                : Quaternion.Euler(.09f * Mathf.Sin(t * .9f) * Mathf.Rad2Deg, o.Turn + _clock * .12f * Mathf.Rad2Deg, .12f * Mathf.Cos(t * 1.1f) * Mathf.Rad2Deg);
            if (o.Rock) _rocks[rocks++] = new Vector4(o.X, z, o.Gone ? 0f : o.Size * edge, 0f);
        }
    }

    void ShowSea()
    {
        _water.SetFloat(ClockId, _clock);
        _water.SetFloat(RunId, _run);
        _water.SetFloat(WayId, _way);
        _water.SetVector(HitId, _hit);
        _water.SetVectorArray(RocksId, _rocks);
        var at = _isle.localPosition;
        _water.SetVector(IsleId, new Vector4(at.x, at.z, _isle.localEulerAngles.y * Mathf.Deg2Rad,
            _shore != null && _isle.gameObject.activeSelf ? 1f : 0f));
    }

    Passing Afloat(int index)
    {
        var (kind, x, z, size) = Met[index];
        var body = Pivot(transform, Vector3.zero);
        int[] grey = { 0x928591, 0x7e858d, 0x615972 };
        void Part(Vector3 at, Vector3 of, int color, Vector3 turn = default) => Block(body, at, of, Rgb(color), turn);
        switch (kind)
        {
            case Kind.Rock:
                Part(new(0f, .15f, 0f), new(1.9f, 1.5f, 1.6f), grey[index % 3], new(0f, Roll(0f, 90f), 5f));
                Part(new(.85f, -.05f, .5f), new(1.1f, .9f, 1f), grey[(index + 1) % 3], new(4f, Roll(0f, 90f), 0f));
                Part(new(-.25f, .85f, -.1f), new(1f, .7f, .9f), grey[index % 3], new(0f, Roll(0f, 90f), -7f));
                if (index % 3 > 0) Part(new(-.2f, 1.22f, -.1f), new(.8f, .1f, .72f), 0x7fb851, new(0f, 20f, -7f));
                break;
            case Kind.Barrel:   // on its side
                Part(new(0f, .05f, 0f), new(.62f, .62f, 1f), 0x9c6236);
                Part(new(0f, .05f, 0f), new(.7f, .36f, .8f), 0x9c6236);
                Part(new(0f, .05f, 0f), new(.36f, .7f, .8f), 0x9c6236);
                Part(new(0f, .05f, -.3f), new(.72f, .72f, .1f), 0x4a4450);
                Part(new(0f, .05f, .3f), new(.72f, .72f, .1f), 0x4a4450);
                break;
            case Kind.Crate:
                Part(new(0f, .12f, 0f), new(.9f, .8f, .9f), 0xd6a263, new(9f, 0f, 12f));
                Part(new(0f, .12f, 0f), new(.96f, .16f, .96f), 0x9c6236, new(9f, 0f, 12f));
                break;
            default:            // planks of a wreck
                Part(new(0f, 0f, 0f), new(.34f, .12f, 2.1f), 0xb98350, new(0f, 14f, 0f));
                Part(new(.42f, .03f, .2f), new(.32f, .12f, 1.5f), 0xcf9a62, new(0f, -9f, 0f));
                Part(new(.15f, .12f, -.2f), new(1.3f, .1f, .26f), 0x7c4c2a);
                break;
        }
        bool rock = kind == Kind.Rock;
        return new Passing { Body = body, Rock = rock, X = x, Z = z, Size = size, Turn = Roll(0f, 360f), Slow = rock ? 1f : Roll(.8f, .92f) };
    }

    // ---------- clouds ----------

    void BuildClouds()
    {
        for (int i = 0; i < _banks.Length; i++)
        {
            var look = Own(new Material(BlockClouds.Look));
            var bank = _banks[i] = new Bank { Look = look, Sides = new Transform[2] };
            for (int side = 0; side < 2; side++)
            {
                var heaps = new BlockMesh("Clouds");
                for (int j = 0; j < 28; j++)
                    BlockClouds.Heap(heaps, new Vector3((side * 2 - 1) * (1.4f + i * 3f + j % 4 * 4.6f + Roll(-1f, 1f)), Roll(-1.5f, 1.5f),
                        14f - j / 4 * 4.4f - Roll(-1f, 1f)), Roll(1.3f, 2f), Roll);
                heaps.Apply();
                bank.Sides[side] = Show(transform, heaps, look).transform;
                bank.Sides[side].localPosition = new Vector3(0f, i == 0 ? 33f : 24f, i == 0 ? 18f : 12f);
            }
        }
        var far = new BlockMesh("Far clouds");
        foreach (var (at, size) in Horizon) BlockClouds.Heap(far, at, size, Roll);
        far.Apply();
        Show(transform, far, BlockClouds.Look);
    }

    void MoveClouds()
    {
        for (int i = 0; i < _banks.Length; i++)
        {
            float k = Ease((_parted - .02f - i * .03f) / .27f), opacity = 1f - Ease((k - .7f) / .3f);   // aside before the camera comes to it
            _banks[i].Look.SetFloat(OpacityId, opacity);
            for (int side = 0; side < 2; side++)
            {
                var bank = _banks[i].Sides[side];
                var at = bank.localPosition;
                at.x = (side * 2 - 1) * k * 19f;
                bank.localPosition = at;
                bank.gameObject.SetActive(opacity > .01f);
            }
        }
    }

    // ---------- pieces ----------

    Material Vapour(int color, int glow, bool fogged)
    {
        var look = Own(new Material(vapour));
        look.SetColor(BaseColorId, Hex(color));
        look.SetColor(GlowId, Hex(glow));
        look.SetFloat(FoggedId, fogged ? 1f : 0f);
        return look;
    }

    GameObject Show(Transform parent, BlockMesh blocks, Material look) => Piece(parent, Own(blocks.Mesh), look);

    static GameObject Piece(Transform parent, Mesh mesh, Material look, bool shadow = false)
    {
        var piece = new GameObject(mesh.name) { layer = BattleVisual.Layer };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = look;
        renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return piece;
    }

    T Own<T>(T item) where T : Object
    {
        _owned.Add(item);
        return item;
    }

    void OnDestroy()
    {
        foreach (var item in _owned)
            if (item != null) Destroy(item);
    }
}
