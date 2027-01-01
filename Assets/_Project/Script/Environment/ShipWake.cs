using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The wake a ship leaves on the sea, as Docs/ui-mockups/sea-wake.js draws it: the two arms of her bow wave and the churned water
// astern, strips of foam laid along the way she has come, so they stay where she cut the water, open out, bend with
// her course and break up as they age; and blocks of foam piled up on either side of her bow. The way she has come is
// remembered (Sail), and one mesh of three strips is laid over it again each time. Places are in this object's own frame, on
// the water at y 0: for a sea that runs past a ship standing still, move it along with the sea.
public sealed class ShipWake : MonoBehaviour
{
    // The dogs' ship at her size in battle, from her middle.
    const float HalfWide = 2.6f, Bow = 3.3f, Stern = 3.3f, Nose = .85f;
    const float Big = HalfWide / 1.15f;   // against the boats the foam was first drawn for
    const int Sections = 28, Near = 3;    // Near: how many to each side a fade reaches
    const float Spread = .27f, Arm = .72f, ArmWide = .42f * Big, Lift = .04f, Round = 3f * Big, TurnEase = 7f, Slowest = .08f;
    const float ArmTile = 3.1f * Big, MiddleTile = 3.9f * Big, Repeat = ArmTile * MiddleTile * 10f;

    // Before the bow: out, back, size, in half widths.
    static readonly Vector3[] Lumps =
        { new(0f, 0f, .17f), new(.16f, .16f, .13f), new(.3f, .4f, .15f), new(.44f, .7f, .11f), new(-.14f, -.1f, .1f), new(.56f, 1.05f, .08f) };
    static readonly int LightId = Shader.PropertyToID("_Light"), TileId = Shader.PropertyToID("_Tile");

    struct Laid
    {
        public float Time, X, Z, Yaw, Speed, Turn, Run;   // Yaw, Turn: radians; Run: how far she had come
    }

    readonly List<Laid> _laid = new();
    readonly Vector3[] _points = new Vector3[Sections * 6], _old = new Vector3[Sections * 6];
    readonly float[] _left = new float[Sections], _right = new float[Sections], _low = new float[Sections];
    BlockMesh _lumps;
    Mesh _strips;
    Material _foam;
    MeshRenderer _strip, _heap;
    float _size, _time, _fullSpeed, _life;

    // fullSpeed: units a second at which it is at its strongest; life: seconds the foam lasts; size: of the ship, against
    // hers in battle. All of it is laid at that size and scaled as one.
    public static ShipWake Create(Transform parent, float level, float fullSpeed, float life, float size = 1f)
    {
        var root = new GameObject("Wake") { layer = parent.gameObject.layer };
        root.transform.SetParent(parent, false);
        root.transform.localPosition = Vector3.up * level;
        root.transform.localScale = Vector3.one * size;
        var wake = root.AddComponent<ShipWake>();
        (wake._size, wake._fullSpeed, wake._life) = (size, fullSpeed / size, life);
        wake.Build();
        return wake;
    }

    void Build()
    {
        var across = new Vector2[Sections * 6];
        var triangles = new List<int>();
        for (int strip = 0; strip < 3; strip++)
            for (int i = 0; i < Sections; i++)
            {
                int v = (strip * Sections + i) * 2;
                (across[v], across[v + 1]) = (new Vector2(0f, strip), new Vector2(1f, strip));
                if (i > 0) triangles.AddRange(new[] { v - 2, v, v - 1, v - 1, v, v + 1 });
            }
        _strips = new Mesh { name = "Wake", vertices = _points, uv = across };
        _strips.MarkDynamic();
        _strips.SetTriangles(triangles, 0);
        _foam = new Material(AssetService.Get<Material>("Look/ShipWake"));
        _foam.SetVector(TileId, new Vector4(ArmTile, MiddleTile, 0f, 0f));
        _strip = Show(gameObject, _strips, _foam);
        _lumps = new BlockMesh("Bow foam");
        var heap = new GameObject("Bow foam") { layer = gameObject.layer };
        heap.transform.SetParent(transform, false);
        _heap = Show(heap, _lumps.Mesh, AssetService.Get<Material>("Look/FigureNoShadows"));
        Clear();
    }

    static MeshRenderer Show(GameObject on, Mesh mesh, Material look)
    {
        on.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = on.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = look;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return renderer;
    }

    // What falls on the sea (DepthSea.Lit).
    public void Light(Color lit) => _foam.SetVector(LightId, lit);

    // Every frame. at: the ship's middle; yaw: her way is (sin, cos) of it, in degrees; speed: how fast she goes along it.
    public void Sail(float dt, Vector2 at, float yaw, float speed)
    {
        if (dt <= 0f) return;
        (at, speed) = (at / _size, speed / _size);
        _time += dt;
        yaw *= Mathf.Deg2Rad;
        at += new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * Bow;
        bool moving = speed > Slowest * _fullSpeed;
        if (_laid.Count > 0)
        {
            var last = _laid[^1];
            // What lies too far back, or before she was put elsewhere, is not sewn on.
            if (_time - last.Time >= _life || moving && Vector2.Distance(at, new Vector2(last.X, last.Z)) > HalfWide + 5f * _fullSpeed * dt) _laid.Clear();
        }
        int gone = 0;
        while (_laid.Count - gone > 1 && _time - _laid[gone + 1].Time > _life) gone++;
        if (gone > 0) _laid.RemoveRange(0, gone);
        if (moving) Lay(at, yaw, speed);
        Pile(at, yaw, moving ? Mathf.Min(1f, speed / _fullSpeed) : 0f);
        _strip.enabled = _laid.Count > 1;
        if (_strip.enabled) Draw();
    }

    // Nothing left of it.
    public void Clear()
    {
        _laid.Clear();
        _strip.enabled = _heap.enabled = false;
    }

    void Lay(Vector2 at, float yaw, float speed)
    {
        var now = new Laid { Time = _time, X = at.x, Z = at.y, Yaw = yaw, Speed = speed };
        if (_laid.Count > 0)
        {
            var was = _laid[^1];
            float passed = _time - was.Time, turned = Short(yaw - was.Yaw) / passed;
            now.Run = was.Run + Vector2.Distance(at, new Vector2(was.X, was.Z));
            now.Turn = was.Turn + (turned - was.Turn) * (1f - Mathf.Exp(-passed * TurnEase));
        }
        _laid.Add(now);
    }

    static float Short(float turn) => Mathf.DeltaAngle(0f, turn * Mathf.Rad2Deg) * Mathf.Deg2Rad;

    // It boils a little.
    void Pile(Vector2 at, float yaw, float strong)
    {
        _heap.enabled = strong > .05f;
        if (!_heap.enabled) return;
        _lumps.Clear();
        float s = Mathf.Sin(yaw), c = Mathf.Cos(yaw);
        for (int i = 0; i < Lumps.Length * 2; i++)
        {
            var lump = Lumps[i >> 1];
            float side = (i % 2 > 0 ? -1f : 1f) * HalfWide * (Nose + lump.x * .5f), back = lump.y * HalfWide;
            float size = lump.z * HalfWide * strong * (.85f + .15f * Mathf.Sin(_time * 9f + i * 2.1f));
            _lumps.Add(new Vector3(at.x + c * side - s * back, size * .12f, at.y - s * side - c * back), new Vector3(size, size * .7f, size),
                Quaternion.Euler(0f, (yaw + i) * Mathf.Rad2Deg, 0f), Color.white);
        }
        _lumps.Apply();
    }

    void Draw()
    {
        // On the inside of a hard turn there is no arm.
        for (int i = 0, k = _laid.Count - 1; i < Sections; i++)
        {
            var at = Then(i, ref k, out _);
            float rounding = at.Speed / Mathf.Max(.01f, Mathf.Abs(at.Turn)), left = Smooth(Round, Round * 3f, rounding);
            (_left[i], _right[i]) = (at.Turn > 0f ? left : 1f, at.Turn < 0f ? left : 1f);
        }
        Soften(_left);
        Soften(_right);
        float from = Mathf.Floor(_laid[^1].Run / Repeat) * Repeat;   // small numbers for the shader
        for (int i = 0, k = _laid.Count - 1; i < Sections; i++)
        {
            var at = Then(i, ref k, out float age);
            float strong = Mathf.Min(1f, at.Speed / _fullSpeed), aged = age / _life;
            float wide = strong * ArmWide * (.55f + .75f * Mathf.Min(1f, aged * 3f)), rounding = at.Speed / Mathf.Max(.01f, Mathf.Abs(at.Turn));
            for (int side = 1; side >= -1; side -= 2)
            {
                // In a turn the inner arm cannot go past the middle of the circle: it slows down.
                float room = at.Turn * side > 0f ? Mathf.Max(.1f, rounding * .75f - HalfWide * Arm) : 1000f;
                float off = HalfWide * Arm + room * (1f - Mathf.Exp(-at.Speed * Spread * age / room));
                Put(side > 0 ? 0 : 1, i, at, off * side, wide * (side > 0 ? _left : _right)[i], 0f, from, strong, aged);
            }
            Put(2, i, at, 0f, strong * HalfWide * 1.56f * (1f - .25f * aged), Bow + Stern, from, strong, aged);
        }
        _strips.SetVertices(_points);
        _strips.SetUVs(1, _old);
        _strips.RecalculateBounds();
    }

    // Where she was at a section, the newest first; k: where among the laid, going back from one section to the next.
    Laid Then(int section, ref int k, out float age)
    {
        float head = _time - _laid[^1].Time;
        age = head + (float)section / (Sections - 1) * (_life - head);
        while (k > 0 && _time - _laid[k].Time < age) k--;
        Laid a = _laid[k], b = _laid[Mathf.Min(k + 1, _laid.Count - 1)];
        float u = b.Time > a.Time ? Mathf.Clamp01((_time - age - a.Time) / (b.Time - a.Time)) : 0f;
        return new Laid
        {
            X = Mathf.Lerp(a.X, b.X, u), Z = Mathf.Lerp(a.Z, b.Z, u), Yaw = a.Yaw + Short(b.Yaw - a.Yaw) * u,
            Speed = Mathf.Lerp(a.Speed, b.Speed, u), Turn = Mathf.Lerp(a.Turn, b.Turn, u), Run = Mathf.Lerp(a.Run, b.Run, u)
        };
    }

    void Put(int strip, int section, in Laid at, float off, float wide, float back, float from, float strong, float aged)
    {
        float s = Mathf.Sin(at.Yaw), c = Mathf.Cos(at.Yaw);
        int v = (strip * Sections + section) * 2;
        for (int k = 0; k < 2; k++)
        {
            float o = off + (k - .5f) * wide;
            _points[v + k] = new Vector3(at.X + c * o - s * back, Lift, at.Z - s * o - c * back);
            _old[v + k] = new Vector3(at.Run - from, strong, aged);
        }
    }

    static float Smooth(float from, float to, float v)
    {
        v = Mathf.Clamp01((v - from) / (to - from));
        return v * v * (3f - 2f * v);
    }

    // What is gone fades out to both sides.
    void Soften(float[] v)
    {
        for (int i = 0; i < Sections; i++)
        {
            _low[i] = v[i];
            for (int k = Mathf.Max(0, i - Near); k <= Mathf.Min(Sections - 1, i + Near); k++) _low[i] = Mathf.Min(_low[i], v[k]);
        }
        for (int i = 0; i < Sections; i++)
        {
            int first = Mathf.Max(0, i - Near), last = Mathf.Min(Sections - 1, i + Near);
            float sum = 0f;
            for (int k = first; k <= last; k++) sum += _low[k];
            v[i] = sum / (last - first + 1);
        }
    }

    void OnDestroy()
    {
        Destroy(_strips);
        Destroy(_lumps.Mesh);
        Destroy(_foam);
    }
}
