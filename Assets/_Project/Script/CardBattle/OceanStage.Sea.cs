using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The opening's sea and sky: the water with the ship's wake, the rocks and flotsam she sails past, the banks of cloud
// that part as the camera comes down and the few that stand on the horizon.
public sealed partial class OceanStage
{
    const float Speed = 2.2f, Reach = 84f;
    static readonly int OpacityId = Shader.PropertyToID("_Opacity"), GlowId = Shader.PropertyToID("_Glow");
    static readonly int FoggedId = Shader.PropertyToID("_Fogged"), BaseColorId = Shader.PropertyToID("_BaseColor");
    const float Shine = .45f;   // how much of the sun's rays is seen on the open sea
    const float WakeLife = 13f;
    static readonly Vector4[] Beams = { new(-6f, 9f, 1.1f, .4f), new(-9f, -2f, .7f, 2.9f), new(7f, 6f, .8f, 1.7f), new(9f, -5f, 1.2f, 5.5f) };
    static readonly Color32[] Lagoon = { new(0x5f, 0xe3, 0xd6, 255), new(0x24, 0xa6, 0xd6, 255), new(0x14, 0x60, 0x9e, 255) };   // with no island baked

    enum Kind { Rock, Barrel, Planks, Crate }

    // Few and far between, so that each is something met on the way: across, along, size.
    static readonly (Kind kind, float x, float z, float size)[] Met =
    {
        (Kind.Rock, -19f, 61f, 0f), (Kind.Rock, 23f, 103f, 1f), (Kind.Rock, -21f, 149f, 2f), (Kind.Rock, 17f, 31f, 2f),   // of these: which of the Stacks
        (Kind.Barrel, 9.5f, 72f, 1f), (Kind.Planks, -10f, 112f, .95f), (Kind.Crate, 13f, 158f, .9f),
    };

    // Rocks by their squares, as the land's and lying on the sea's own: across, along, how high, 1 grass on it, 2 a tree too.
    static readonly Vector4[][] Stacks =
    {
        new Vector4[] { new(0f, 0f, 2f, 2f), new(1f, 0f, 1f, 1f), new(0f, 1f, 1f, 0f), new(-1f, 0f, .5f, 0f) },
        new Vector4[] { new(0f, 0f, 3f, 1f), new(-1f, 0f, 2f, 2f), new(0f, -1f, 1.5f, 1f), new(1f, 0f, 1f, 0f), new(0f, 1f, .5f, 0f) },
        new Vector4[] { new(0f, 0f, 1.5f, 1f), new(0f, -1f, .5f, 0f) },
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
        public float X, Z, Size, Wide, Turn, Slow;   // Wide: a rock, for the floor that climbs to it and the foam round it
    }

    sealed class Bank
    {
        public Transform[] Sides;
        public Material Look;
    }

    readonly List<Passing> _passing = new();
    readonly List<Object> _owned = new();
    readonly Bank[] _banks = new Bank[2];
    readonly Plane[] _frame = new Plane[6];
    DepthSea _sea;
    ShipWake _wake;
    float _way = 1f, _run, _parted, _near = float.MaxValue;   // _near: since when the ship is seen from near by
    bool _sailing = true;

    void BuildSea(DepthSea.Bed bed)
    {
        bed ??= new DepthSea.Bed { Water = Lagoon, Blocks = 2f };
        _sea = DepthSea.Create(transform, SeaLevel, bed.Banked(), Beams);
        _sea.Hull = true;
        _wake = ShipWake.Create(transform, SeaLevel, Speed, WakeLife);
        _wake.Light(_sea.Lit);
        // She has been under way for a while.
        const float step = .1f;
        for (float ago = WakeLife; ago > 0f; ago -= step) _wake.Sail(step, new Vector2(0f, Speed * ago), 180f, Speed);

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
            else if (!GeometryUtility.TestPlanesAABB(_frame, new Bounds(o.Body.position, Vector3.one * 8f))) o.Gone = true;
            o.Body.gameObject.SetActive(!o.Gone);
            float z = Mathf.Repeat(o.Z + _run * o.Slow, Reach * 2f) - Reach, edge = Ease((Reach - Mathf.Abs(z)) / 9f);
            float t = _clock * 1.3f + o.Turn;
            o.Body.localPosition = new Vector3(o.X, SeaLevel + (o.Rock ? 0f : .07f * Mathf.Sin(t)), z);
            o.Body.localScale = Vector3.one * Mathf.Max(.001f, o.Size * edge);
            o.Body.localRotation = o.Rock ? Quaternion.Euler(0f, o.Turn, 0f)
                : Quaternion.Euler(.09f * Mathf.Sin(t * .9f) * Mathf.Rad2Deg, o.Turn + _clock * .12f * Mathf.Rad2Deg, .12f * Mathf.Cos(t * 1.1f) * Mathf.Rad2Deg);
            if (o.Rock) _sea.Rocks[rocks++] = new Vector4(o.X, z, o.Gone ? 0f : o.Wide * edge, 0f);
        }
    }

    void ShowSea(float dt)
    {
        _sea.Clock = _clock;
        _sea.Run = _run;
        _sea.Land = _isle.gameObject.activeSelf;
        _sea.Shine = Shine * Ease((_clock - _near) / 3f);
        // The wake lies on the sea, which runs by.
        _wake.transform.localPosition = new Vector3(0f, SeaLevel, _run);
        _wake.Sail(dt, new Vector2(0f, -_run), 180f, Speed * _way);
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
                foreach (var s in Stacks[(int)size])
                {
                    float u = s.x * 2f, v = s.y * 2f, high = s.z * .9f;
                    Part(new(u, high / 2f - .6f, v), new(2f, high + 1.2f, 2f), grey[((int)s.x + (int)s.y * 2 + 9) % 3]);
                    if (s.w > 0f) Part(new(u, high + .09f, v), new(2f, .18f, 2f), 0x7fb851);
                    if (s.w < 2f) continue;
                    Part(new(u, high + .8f, v), new(.34f, 1.4f, .34f), 0x7c4c2a);
                    Part(new(u, high + 1.9f, v), new(1.7f, 1f, 1.7f), 0x4f9a45);
                    Part(new(u + .1f, high + 2.6f, v), new(1f, .7f, 1f), 0x62b04f);
                }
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
        return new Passing
        {
            Body = body, Rock = rock, X = x, Z = z, Size = rock ? 1f : size, Wide = rock ? 1.6f + Stacks[(int)size].Length * .35f : 0f,
            Turn = rock ? 0f : Roll(0f, 360f), Slow = rock ? 1f : Roll(.8f, .92f)
        };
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

    static GameObject Piece(Transform parent, Mesh mesh, Material look)
    {
        var piece = new GameObject(mesh.name) { layer = BattleVisual.Layer };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = look;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return piece;
    }

    T Own<T>(T item) where T : Object
    {
        _owned.Add(item);
        return item;
    }

    void OnDestroy()
    {
        LightFar(false);
        foreach (var item in _owned)
            if (item != null) Destroy(item);
    }
}
