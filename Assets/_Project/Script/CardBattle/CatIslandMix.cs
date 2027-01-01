using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// One choice from each of the mockup's lists (Docs/ui-mockups/cat-kit.js), and the cats' base on it.
[Serializable]
public struct IslandRecipe
{
    public const int Parts = 6;
    public int shape, tree, home, soil, paint, water, fort;

    public int this[int part]
    {
        readonly get => part switch { 0 => shape, 1 => tree, 2 => home, 3 => soil, 4 => paint, _ => water };
        set
        {
            switch (part)
            {
                case 0: shape = value; break;
                case 1: tree = value; break;
                case 2: home = value; break;
                case 3: soil = value; break;
                case 4: paint = value; break;
                default: water = value; break;
            }
        }
    }
}

// What the islands share, read once: the choices and their names, the presets, the pictures.
public static class CatIslandKit
{
    public sealed class Shape
    {
        public string Key, Label;
        public bool Boss, Rare;
    }

    // A picture whose every pixel is a swatch, so one copy serves all the palettes.
    public sealed class Picture
    {
        public int Width, Height;
        public bool Repeat;
        public Swatches Colours;
        public ushort[] Pixels;
    }

    public static readonly string[] PartNames = { "Dáng đảo", "Cây", "Kiểu nhà", "Màu đất", "Sơn nhà", "Nước" };
    public static Shape[] Shapes { get; private set; }
    public static string[] Forts { get; private set; }
    public static (string Label, IslandRecipe Recipe)[] Presets { get; private set; }
    public static Color32[][] Waters { get; private set; }
    public static Picture[] Pictures { get; private set; }
    static string[][] _labels;

    const float RareChance = 0.2f;   // the rare shapes' share of the rolls (cat-kit.js)
    internal const int TreePart = 1, HomePart = 2, SoilPart = 3;   // soil, paint and water follow one another

    public static int Count(int part) => _labels[part].Length;

    // A paint's first colour, as cat-kit.js lists it: what a figure model in that paint takes as its side colour.
    static readonly Dictionary<string, Color32> PaintColours = new()
    {
        ["Ngói son"] = new Color32(0xf4, 0x49, 0x36, 255), ["Mâm xôi"] = new Color32(0xee, 0x42, 0x54, 255),
        ["Lam ngọc"] = new Color32(0x07, 0x8f, 0x99, 255), ["Đỏ rượu"] = new Color32(0xb9, 0x22, 0x47, 255),
    };

    // The preset island of that shape, by the shape's name; an unknown name is logged and gives the first.
    public static IslandRecipe Preset(string shape)
    {
        foreach (var p in Presets)
            if (Shapes[p.Recipe.shape].Key == shape) return p.Recipe;
        Debug.LogError($"[CatIslandKit] no island '{shape}'; the first one is used.");
        return Presets[0].Recipe;
    }

    public static Color PaintOf(IslandRecipe recipe) =>
        PaintColours.TryGetValue(Label(4, recipe.paint), out var c) ? c : PaintColours["Ngói son"];
    public static string Label(int part, int choice) => _labels[part][choice];

    // The choice of that name; without a name, or with an unknown one (logged), the one given.
    public static int Choice(int part, string label, int otherwise)
    {
        if (string.IsNullOrEmpty(label)) return otherwise;
        int at = Array.IndexOf(_labels[part], label);
        if (at < 0) Debug.LogError($"[CatIslandKit] no '{label}' among: {string.Join(", ", _labels[part])}");
        return at < 0 ? otherwise : at;
    }

    public static bool Load()
    {
        if (Shapes != null) return true;
        using var r = Open("CatIslandKit");
        if (r == null) return false;
        var shapes = new Shape[r.ReadByte()];
        for (int i = 0; i < shapes.Length; i++)
        {
            var shape = shapes[i] = new Shape { Key = r.ReadString(), Label = r.ReadString() };
            int kind = r.ReadByte();
            shape.Boss = (kind & 1) != 0;
            shape.Rare = (kind & 2) != 0;
        }
        string[] trees = Names(r), homes = Names(r), soils = Names(r);
        Forts = Names(r);
        string[] paints = Names(r);
        var waters = new string[r.ReadByte()];
        Waters = new Color32[waters.Length][];
        for (int i = 0; i < waters.Length; i++)
        {
            waters[i] = r.ReadString();
            Waters[i] = new[] { Rgb(r), Rgb(r), Rgb(r) };
        }
        _labels = new[] { Array.ConvertAll(shapes, s => s.Label), trees, homes, soils, paints, waters };
        Presets = new (string, IslandRecipe)[r.ReadByte()];
        for (int i = 0; i < Presets.Length; i++)
        {
            string label = r.ReadString();
            var recipe = new IslandRecipe();
            for (int part = 0; part < IslandRecipe.Parts; part++) recipe[part] = r.ReadByte();
            recipe.fort = r.ReadByte();
            Presets[i] = (label, recipe);
        }
        Pictures = new Picture[r.ReadByte()];
        for (int i = 0; i < Pictures.Length; i++)
        {
            var picture = Pictures[i] = new Picture { Width = r.ReadUInt16(), Height = r.ReadUInt16(), Repeat = r.ReadBoolean() };
            picture.Colours = new Swatches(r);
            picture.Pixels = Shorts(r, picture.Width * picture.Height);
        }
        Shapes = shapes;
        return true;
    }

    // A new roll of every part not kept, never the same island again. The boss's island is only picked by hand, and
    // once picked its shape stays.
    public static IslandRecipe Roll(System.Random random, IslandRecipe from, bool[] keep = null)
    {
        if (!Load()) return from;
        bool Free(int part) => (keep == null || !keep[part]) && (part != 0 || !Shapes[from.shape].Boss);
        bool any = false;
        for (int part = 0; part < IslandRecipe.Parts; part++) any |= Free(part);
        if (!any) return from;
        while (true)
        {
            var next = from;
            bool changed = false;
            for (int part = 0; part < IslandRecipe.Parts; part++)
            {
                if (!Free(part)) continue;
                next[part] = part == 0 ? RollShape(random) : random.Next(Count(part));
                changed |= next[part] != from[part];
            }
            if (changed) return next;
        }
    }

    static int RollShape(System.Random random)
    {
        bool rare = random.NextDouble() < RareChance;
        var pool = new List<int>();
        for (int i = 0; i < Shapes.Length; i++)
            if (!Shapes[i].Boss && Shapes[i].Rare == rare) pool.Add(i);
        return pool[random.Next(pool.Count)];
    }

    static string[] Names(BinaryReader r)
    {
        var names = new string[r.ReadByte()];
        for (int i = 0; i < names.Length; i++) names[i] = r.ReadString();
        return names;
    }

    internal static Color32 Rgb(BinaryReader r) => new(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);

    internal static ushort[] Shorts(BinaryReader r, int count)
    {
        var values = new ushort[count];
        Buffer.BlockCopy(r.ReadBytes(count * 2), 0, values, 0, count * 2);
        return values;
    }

    internal static BinaryReader Open(string name)
    {
        var data = AssetService.Get<TextAsset>(ModelKey.Of(name));
        if (data != null)
        {
            using var zip = new GZipStream(new MemoryStream(data.bytes), CompressionMode.Decompress);
            var raw = new MemoryStream();
            zip.CopyTo(raw);
            raw.Position = 0;
            return new BinaryReader(raw);
        }
        Debug.LogError($"[CatIslandMix] Missing {ModelKey.Of(name)}.bytes (Tools/Blender/cat_islands.py).");
        return null;
    }

    // The colours of one file, each following one palette: none, the soil, the paint or the water.
    public sealed class Swatches
    {
        readonly byte[] _follows;
        readonly Color32[][] _values;   // one per choice of the palette it follows

        internal Swatches(BinaryReader r)
        {
            _follows = new byte[r.ReadUInt16()];
            _values = new Color32[_follows.Length][];
            for (int i = 0; i < _follows.Length; i++)
            {
                _follows[i] = r.ReadByte();
                var values = _values[i] = new Color32[_follows[i] == 0 ? 1 : Count(SoilPart - 1 + _follows[i])];
                for (int j = 0; j < values.Length; j++) values[j] = Rgb(r);
            }
        }

        public Color32[] In(IslandRecipe recipe)
        {
            var colours = new Color32[_follows.Length];
            for (int i = 0; i < colours.Length; i++)
                colours[i] = _values[i][_follows[i] == 0 ? 0 : recipe[SoilPart - 1 + _follows[i]]];
            return colours;
        }
    }
}

// A cat island put together from its parts as cat-island.html builds it: its land, one kind of trees, one style of
// houses and one base, in the recipe's soil, paint and water, with the dogs' ship docked at its bridge. The base's
// plot, its road and the ship's place are the same on every island. Baked by Tools/Blender/cat_islands.py. In battle
// the base and the ship are the match's own (fort and ship false): only the island and its sea come from here.
public sealed class CatIslandMix : MonoBehaviour
{
    const int Sector = 28, DepthSize = 352;
    const int LandInset = 2;   // texels: the depths go in so far under the land (cat-island.html, inset)
    const float FallsSpeed = 0.83f;
    static readonly Vector4 SeaArea = new(-48, -24, 176, 176);
    // Where the sun's rays fall: x, z, how wide, their own rhythm.
    static readonly Vector4[] Beams =
        { new(34.2f, 40.5f, 1.1f, .4f), new(35.6f, 39.2f, .65f, 2.9f), new(47.2f, 41.5f, .7f, 1.7f), new(48.6f, 43f, 1.2f, 5.5f), new(31f, 47f, .9f, 4.1f) };
    static readonly int NaturalId = Shader.PropertyToID("_Natural");

    public IslandRecipe Recipe { get; private set; }
    public int TriangleCount { get; private set; }
    public DepthSea Sea { get; private set; }
    // The floor of its sea, in its own frame, for one who draws the sea himself.
    public DepthSea.Bed Bed { get; private set; }

    readonly List<Object> _owned = new();
    readonly Dictionary<(int, bool), Material> _pictures = new();
    readonly Dictionary<Key, Bucket> _buckets = new();
    readonly List<Mover> _movers = new();
    Material _falls;

    // sea: off when it lies in a greater one (OceanStage), which takes its Bed.
    public static CatIslandMix Create(Transform parent, IslandRecipe recipe, bool fort = true, bool ship = true, bool sea = true)
    {
        if (!CatIslandKit.Load()) return null;
        using var island = CatIslandKit.Open("CatIsland_" + CatIslandKit.Shapes[recipe.shape].Key);
        using var forts = CatIslandKit.Open("CatIslandForts");
        using var bridge = CatIslandKit.Open("CatIslandBridge");
        if (island == null || forts == null || bridge == null) return null;
        var root = new GameObject("Cat island") { layer = parent.gameObject.layer };
        root.transform.SetParent(parent, false);
        var mix = root.AddComponent<CatIslandMix>();
        mix.Recipe = recipe;
        mix.Build(island, bridge, fort ? forts : null);
        if (sea) mix.Sea = DepthSea.Create(root.transform, SeaLevel, mix.Bed, Beams);
        if (!ship) return mix;
        CatIsland.DockAt(root.transform);
        return mix;
    }

    // The sea's level in the island's own frame: a tile under the ground, as the mockup has it.
    public const float SeaLevel = -2f;

    // The height of the seabed under a place, both in the island's own frame.
    public float SeabedAt(Vector3 at)
    {
        const float Deepest = 6f;   // the depth a full texel stands for
        int x = Mathf.Clamp((int)((at.x - SeaArea.x) / SeaArea.z * DepthSize), 0, DepthSize - 1);
        int z = Mathf.Clamp((int)((at.z - SeaArea.y) / SeaArea.w * DepthSize), 0, DepthSize - 1);
        float depth = _depths[z * DepthSize + x] / 255f * Deepest;
        return SeaLevel - (Bed.Blocks > 0f ? Bed.Stepped(depth) : depth);
    }
    byte[] _depths;

    // A part that bobs, sways or turns on its own.
    sealed class Mover
    {
        public Transform Node;
        Vector3 _at;
        Quaternion _turn;
        float _period, _bob, _pitch, _roll;
        bool _spin;

        public void Read(BinaryReader r)
        {
            _at = Vec(r);
            _turn = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Node.localScale = Vec(r);
            _period = r.ReadSingle();
            _bob = r.ReadSingle();
            _pitch = r.ReadSingle() * Mathf.Rad2Deg;
            _roll = r.ReadSingle() * Mathf.Rad2Deg;
            _spin = r.ReadBoolean();
            Pose(0f);
        }

        public void Pose(float time)
        {
            float a = Mathf.Repeat(time / _period, 1f) * 2f * Mathf.PI, sway = Mathf.Cos(a);
            Node.SetLocalPositionAndRotation(_at + Vector3.up * (_bob * Mathf.Sin(a)),
                _turn * Quaternion.Euler(_pitch * sway, _spin ? a * Mathf.Rad2Deg : 0f, _roll * sway));
        }
    }

    readonly struct Key : IEquatable<Key>
    {
        public readonly int Node, Picture, Square;
        public readonly bool Cast, Receive, Natural;

        public Key(int node, int picture, bool cast, bool receive, bool natural, Vector3 at)
        {
            (Node, Picture, Cast, Receive, Natural) = (node, picture, cast, receive, natural && node == 0 && picture == 0);
            // One mesh per square of the map, so the battle camera draws only those it sees.
            Square = node == 0 && picture == 0 ? Mathf.FloorToInt(at.x / Sector) * 1000 + Mathf.FloorToInt(at.z / Sector) : 0;
        }

        public bool Equals(Key o) => Node == o.Node && Picture == o.Picture && Square == o.Square && Cast == o.Cast && Receive == o.Receive && Natural == o.Natural;
        public override bool Equals(object o) => o is Key k && Equals(k);
        public override int GetHashCode() => HashCode.Combine(Node, Picture, Square, Cast, Receive, Natural);
    }

    sealed class Bucket
    {
        public readonly List<Vector3> Points = new(), Normals = new();
        public readonly List<Color32> Colours = new();
        public readonly List<Vector2> Uv = new();
        public readonly List<int> Triangles = new();
    }

    Bucket In(Key key)
    {
        if (!_buckets.TryGetValue(key, out var bucket)) _buckets[key] = bucket = new Bucket();
        return bucket;
    }

    // bridge: the one bridge of every island, with the paving before the base.
    void Build(BinaryReader island, BinaryReader bridge, BinaryReader forts)
    {
        var colours = new CatIslandKit.Swatches(island).In(Recipe);
        var nodes = new Transform[island.ReadByte() + 1];
        nodes[0] = transform;
        for (int i = 1; i < nodes.Length; i++)
        {
            nodes[i] = Child("Moving " + i);
            var mover = new Mover { Node = nodes[i] };
            mover.Read(island);
            _movers.Add(mover);
        }
        ReadBed(island, colours);
        // The land is uneven in tone; the bridge and the base, where the fight is, are not.
        ReadLayer(island, colours, true, true);
        for (int i = 0; i < CatIslandKit.Count(CatIslandKit.TreePart); i++) ReadLayer(island, colours, i == Recipe.tree, true);
        for (int i = 0; i < CatIslandKit.Count(CatIslandKit.HomePart); i++) ReadLayer(island, colours, i == Recipe.home, true);

        ReadLayer(bridge, new CatIslandKit.Swatches(bridge).In(Recipe), true);
        if (forts != null)
        {
            colours = new CatIslandKit.Swatches(forts).In(Recipe);
            for (int i = 0; i <= Recipe.fort; i++) ReadLayer(forts, colours, i == Recipe.fort);
        }

        foreach (var (key, bucket) in _buckets)
        {
            var material = key.Picture > 0 ? Picture(key.Picture - 1, key.Receive)
                : key.Natural ? Natural(key.Receive) : AssetService.Get<Material>("Look/Figure" + (key.Receive ? "" : "NoShadows"));
            var renderer = Show(nodes[key.Node], bucket, material);
            renderer.shadowCastingMode = key.Cast ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            renderer.receiveShadows = key.Receive;
        }
        _buckets.Clear();
    }

    // Its sea's floor as the mockup has it (cat-island.html).
    void ReadBed(BinaryReader r, Color32[] colours)
    {
        _depths = r.ReadBytes(DepthSize * DepthSize);
        Bed = new DepthSea.Bed { Depths = _depths, Size = DepthSize, Inset = LandInset, Area = SeaArea, Water = CatIslandKit.Waters[Recipe.water],
            Open = r.ReadSingle(), Relief = r.ReadSingle(), Sinking = r.ReadSingle(), SinksFrom = r.ReadSingle(), Murk = r.ReadSingle(), Rock = r.ReadSingle(),
            Blocks = r.ReadSingle(), Rise = r.ReadSingle(), Sides = r.ReadBoolean(), Earth = colours[r.ReadUInt16()] };
    }

    const int BoxBytes = 36;   // a block in the file

    // A layer not picked is still read, to reach the next one.
    void ReadLayer(BinaryReader r, Color32[] colours, bool picked, bool natural = false)
    {
        int boxes = r.ReadUInt16();
        if (!picked) r.BaseStream.Seek(boxes * BoxBytes, SeekOrigin.Current);
        else
            for (int i = 0; i < boxes; i++)
            {
                int node = r.ReadByte(), flags = r.ReadByte();
                var at = Vec(r);
                const float scale = 1f / short.MaxValue;
                var turn = new Quaternion(r.ReadInt16() * scale, r.ReadInt16() * scale, r.ReadInt16() * scale, r.ReadInt16() * scale).normalized;
                var size = Vec(r);
                AddBox(In(new Key(node, 0, (flags & 64) != 0, (flags & 128) != 0, natural, at)), at, turn, size, colours[r.ReadUInt16()], flags);
            }
        int meshes = r.ReadUInt16();
        for (int i = 0; i < meshes; i++) ReadMesh(r, colours, picked, natural);
    }

    // Each face's normal and the two sides it runs along, wound as Unity's front.
    static readonly (Vector3 Out, Vector3 U, Vector3 V)[] Faces =
    {
        (Vector3.right, Vector3.back, Vector3.up), (Vector3.left, Vector3.forward, Vector3.up),
        (Vector3.up, Vector3.right, Vector3.back), (Vector3.down, Vector3.right, Vector3.forward),
        (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.left, Vector3.up),
    };

    static void AddBox(Bucket to, Vector3 at, Quaternion turn, Vector3 size, Color32 colour, int mask)
    {
        for (int i = 0; i < Faces.Length; i++)
        {
            if ((mask & 1 << i) == 0) continue;
            var face = Faces[i];
            Vector3 middle = at + turn * Vector3.Scale(face.Out, size) * 0.5f, normal = turn * face.Out;
            Vector3 u = turn * Vector3.Scale(face.U, size) * 0.5f, v = turn * Vector3.Scale(face.V, size) * 0.5f;
            int first = to.Points.Count;
            to.Points.Add(middle - u - v);
            to.Points.Add(middle + u - v);
            to.Points.Add(middle + u + v);
            to.Points.Add(middle - u + v);
            for (int j = 0; j < 4; j++)
            {
                to.Normals.Add(normal);
                to.Colours.Add(colour);
            }
            to.Triangles.Add(first);
            to.Triangles.Add(first + 1);
            to.Triangles.Add(first + 2);
            to.Triangles.Add(first);
            to.Triangles.Add(first + 2);
            to.Triangles.Add(first + 3);
        }
    }

    void ReadMesh(BinaryReader r, Color32[] colours, bool picked, bool natural)
    {
        int node = r.ReadByte(), flags = r.ReadByte(), picture = r.ReadByte(), count = r.ReadUInt16();
        if (!picked)
        {
            r.BaseStream.Seek(count * (picture > 0 ? 32 : 26), SeekOrigin.Current);
            r.BaseStream.Seek(r.ReadInt32() * 2, SeekOrigin.Current);
            return;
        }
        // Its triangles may run past every square: a mesh of its own, kept out of them by its place.
        var to = In(new Key(node, picture, (flags & 1) != 0, (flags & 2) != 0, natural, Vector3.one * -Sector * 100));
        int first = to.Points.Count;
        for (int i = 0; i < count; i++) to.Points.Add(Vec(r));
        for (int i = 0; i < count; i++) to.Normals.Add(Vec(r));
        if (picture > 0) for (int i = 0; i < count; i++) to.Uv.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
        else foreach (ushort swatch in CatIslandKit.Shorts(r, count)) to.Colours.Add(colours[swatch]);
        var triangles = CatIslandKit.Shorts(r, r.ReadInt32());
        foreach (ushort i in triangles) to.Triangles.Add(first + i);
        if ((flags & 4) == 0) return;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            to.Triangles.Add(first + triangles[i]);
            to.Triangles.Add(first + triangles[i + 2]);
            to.Triangles.Add(first + triangles[i + 1]);
        }
    }

    Material Natural(bool receive)
    {
        ref var material = ref _natural[receive ? 1 : 0];
        return material != null ? material : material = Own(NaturalLook(receive, transform.lossyScale.x));
    }

    // Land that is uneven in tone, as nature is (GameNatural); scale: the island's in the world. The caller destroys it.
    public static Material NaturalLook(bool receive, float scale)
    {
        var look = new Material(AssetService.Get<Material>("Look/Figure" + (receive ? "" : "NoShadows")));
        look.SetFloat(NaturalId, 1f / scale);
        return look;
    }
    readonly Material[] _natural = new Material[2];

    Material Picture(int index, bool receive)
    {
        if (_pictures.TryGetValue((index, receive), out var material)) return material;
        var picture = CatIslandKit.Pictures[index];
        var colours = picture.Colours.In(Recipe);
        var pixels = new Color32[picture.Pixels.Length];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = colours[picture.Pixels[i]];
        var texture = Own(new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, true)
            { wrapMode = picture.Repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp });
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        material = Own(new Material(AssetService.Get<Material>("Look/Cloth" + (receive ? "" : "NoShadows"))));
        material.SetTexture("_BaseMap", texture);
        if (picture.Repeat) _falls = material;   // only the waterfall's picture repeats
        return _pictures[(index, receive)] = material;
    }

    MeshRenderer Show(Transform node, Bucket from, Material material)
    {
        var mesh = Own(new Mesh { name = "Cat island" });
        if (from.Points.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(from.Points);
        mesh.SetNormals(from.Normals);
        if (from.Colours.Count > 0) mesh.SetColors(from.Colours);
        if (from.Uv.Count > 0) mesh.SetUVs(0, from.Uv);
        mesh.SetTriangles(from.Triangles, 0);
        FlatMesh.Weld(mesh);
        mesh.UploadMeshData(true);
        TriangleCount += from.Triangles.Count / 3;
        var piece = Child("Piece");
        piece.SetParent(node, false);
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return renderer;
    }

    void Update()
    {
        foreach (var mover in _movers) mover.Pose(Time.time);
        if (_falls != null) _falls.SetTextureOffset("_BaseMap", new Vector2(0f, Time.time * FallsSpeed % 1f));
    }

    void OnDestroy()
    {
        foreach (var item in _owned) if (item != null) Destroy(item);
    }

    Transform Child(string name)
    {
        var child = new GameObject(name) { layer = gameObject.layer }.transform;
        child.SetParent(transform, false);
        return child;
    }

    T Own<T>(T item) where T : Object
    {
        _owned.Add(item);
        return item;
    }

    static Vector3 Vec(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}
