using UnityEngine;
using UnityEngine.Rendering;

// What the admirals' skill effects share (ported from Docs/ui-mockups/dragon-palm.js): the mockup's easing and hash,
// flat unlit materials (blended or glowing), a few small meshes, and many copies of one mesh drawn in one call.
static class SkillFx
{
    public static float Smooth(float a, float b, float t)
    {
        float x = Mathf.Clamp01((t - a) / (b - a));
        return x * x * (3f - 2f * x);
    }

    public static float Hash(float n)
    {
        double x = System.Math.Sin(n * 127.1) * 43758.5453;
        return (float)(x - System.Math.Floor(x));
    }

    public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float u)
    {
        float v = 1f - u;
        return v * v * a + 2f * v * u * b + u * u * c;
    }

    // Unlit, see-through; glow: added onto what is behind it.
    public static Material Unlit(Color color, bool glow = false, Texture picture = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", color);
        if (picture != null) m.SetTexture("_BaseMap", picture);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", glow ? 2f : 0f);
        m.SetFloat("_Cull", 0f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)(glow ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.enableInstancing = true;
        return m;
    }

    public static Color Hex(int rgb, float alpha = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    static Mesh _octahedron, _heptagon, _disc, _ring;
    static Texture2D _glow;

    public static Mesh Sphere => Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
    public static Mesh Cube => Resources.GetBuiltinResource<Mesh>("Cube.fbx");
    public static Mesh Quad => Resources.GetBuiltinResource<Mesh>("Quad.fbx");

    // Radius 1, points on the axes. Its faces share them, so it has no flat shading: for unlit materials.
    public static Mesh Octahedron
    {
        get
        {
            if (_octahedron != null) return _octahedron;
            var p = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[] faces = { 2, 4, 0, 2, 0, 5, 2, 5, 1, 2, 1, 4, 3, 0, 4, 3, 5, 0, 3, 1, 5, 3, 4, 1 };
            _octahedron = new Mesh { name = "Octahedron", vertices = p, triangles = faces };
            _octahedron.RecalculateNormals();
            _octahedron.RecalculateBounds();
            return _octahedron;
        }
    }

    // Flat on the ground (facing up), radius 1.
    public static Mesh Heptagon => _heptagon ??= Fan(7, "Heptagon");
    public static Mesh Disc => _disc ??= Fan(40, "Disc");

    // A hoop lying flat, radius 1, a tenth of that thick to each side.
    static Mesh _hoop;
    public static Mesh Hoop
    {
        get
        {
            if (_hoop != null) return _hoop;
            const int Round = 28, Sides = 4;
            var v = new Vector3[Round * Sides];
            var tris = new int[Round * Sides * 6];
            for (int i = 0; i < Round; i++)
            for (int j = 0; j < Sides; j++)
            {
                float a = Mathf.PI * 2f * i / Round, b = Mathf.PI * 2f * j / Sides, r = 1f + .1f * Mathf.Cos(b);
                int n = i * Sides + j, next = i * Sides + (j + 1) % Sides, on = (i + 1) % Round * Sides, t = n * 6;
                v[n] = new Vector3(Mathf.Cos(a) * r, .1f * Mathf.Sin(b), Mathf.Sin(a) * r);
                (tris[t], tris[t + 1], tris[t + 2]) = (n, next, on + j);
                (tris[t + 3], tris[t + 4], tris[t + 5]) = (on + j, next, on + (j + 1) % Sides);
            }
            _hoop = new Mesh { name = "Hoop", vertices = v, triangles = tris };
            _hoop.RecalculateNormals();
            _hoop.RecalculateBounds();
            return _hoop;
        }
    }

    // A thin ring flat on the ground, radius 1.
    public static Mesh Ring
    {
        get
        {
            if (_ring != null) return _ring;
            const int Sides = 64;
            var v = new Vector3[Sides * 2];
            var tris = new int[Sides * 6];
            for (int i = 0; i < Sides; i++)
            {
                float a = Mathf.PI * 2f * i / Sides;
                v[i * 2] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2 + 1] = v[i * 2] * .946f;
                int j = i * 2, k = (i + 1) % Sides * 2, t = i * 6;
                (tris[t], tris[t + 1], tris[t + 2]) = (j, j + 1, k);
                (tris[t + 3], tris[t + 4], tris[t + 5]) = (k, j + 1, k + 1);
            }
            _ring = new Mesh { name = "Ring", vertices = v, triangles = tris };
            _ring.RecalculateNormals();
            _ring.RecalculateBounds();
            return _ring;
        }
    }

    static Mesh Fan(int sides, string name)
    {
        var v = new Vector3[sides + 1];
        var tris = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * i / sides;
            v[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            tris[i * 3] = 0;
            tris[i * 3 + 1] = (i + 1) % sides + 1;
            tris[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh { name = name, vertices = v, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // A soft round light: white-blue at the middle, gone at the edge.
    public static Texture2D Glow
    {
        get
        {
            if (_glow != null) return _glow;
            const int Size = 64;
            _glow = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var a = new Color(220 / 255f, 245 / 255f, 1f, 1f);
            var b = new Color(140 / 255f, 210 / 255f, 1f, .45f);
            var c = new Color(120 / 255f, 200 / 255f, 1f, 0f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = Mathf.Min(1f, new Vector2(x + .5f - Size / 2f, y + .5f - Size / 2f).magnitude / (Size / 2f));
                    _glow.SetPixel(x, y, r < .4f ? Color.Lerp(a, b, r / .4f) : Color.Lerp(b, c, (r - .4f) / .6f));
                }
            _glow.Apply();
            return _glow;
        }
    }

    // One object of a mesh, on its own material, under parent; no shadows.
    public static Transform Piece(string name, Transform parent, Mesh mesh, Material material)
    {
        var go = new GameObject(name) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    public static Light Lamp(string name, Transform parent, Color color, float range)
    {
        var light = new GameObject(name) { layer = parent.gameObject.layer }.AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = 0f;
        light.shadows = LightShadows.None;
        return light;
    }

    // Many copies of one mesh in one draw, placed in frame's space, rebuilt every frame.
    public sealed class Batch
    {
        readonly Mesh _mesh;
        readonly Material _material;
        readonly Matrix4x4[] _matrices;
        readonly Transform _frame;
        int _count;

        public Batch(Mesh mesh, Material material, int capacity, Transform frame)
        {
            _mesh = mesh;
            _material = material;
            _matrices = new Matrix4x4[capacity];
            _frame = frame;
        }

        public void Clear() => _count = 0;

        public void Add(Vector3 at, Quaternion turn, Vector3 size)
        {
            if (_count < _matrices.Length) _matrices[_count++] = _frame.localToWorldMatrix * Matrix4x4.TRS(at, turn, size);
        }

        // As the mockup's put(): turned by spin about x and 1.3 spin about y, 1.6 times as tall as wide.
        public void Spark(Vector3 at, float size, float spin)
        {
            if (size > 0f)
                Add(at, Quaternion.Euler(spin * Mathf.Rad2Deg, spin * 1.3f * Mathf.Rad2Deg, 0f), new Vector3(size, size * 1.6f, size));
        }

        public void Draw()
        {
            if (_count == 0) return;
            var settings = new RenderParams(_material)
            {
                layer = _frame.gameObject.layer,
                worldBounds = new Bounds(_frame.position, Vector3.one * 2000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderMeshInstanced(settings, _mesh, 0, _matrices, _count);
        }
    }
}
