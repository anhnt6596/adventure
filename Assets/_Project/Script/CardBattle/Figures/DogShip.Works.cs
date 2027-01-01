using System.Collections.Generic;
using UnityEngine;

// What moves of the ship as she lands and as she puts to sea, as Docs/ui-mockups/ship-tile.js moves it, its numbers the
// mockup's: squares, and seconds of her own time. The sails roll up into their yards, the yards fold down along the
// masts, the masts sink through the deck and the lids close over them; meanwhile the plank runs out from under the deck, its
// head, which stood across the bow as her front rail, falls onto the quay with a thump, and the anchors go down. Put to sea it all
// plays back, but the plank is drawn in flat and its head folds up last.
public partial class DogShip
{
    const float AtSea = 1.9f, Ashore = AtSea + LandTime;   // her own time: all sail set; landed
    const float Unit = ModelWidth * Square;                // a square, in the model's units

    // The masts: across and along, in the mockup's squares, and their height; and the two yards on each: how far up it,
    // how long to one side and how deep the sail, for the tallest mast.
    static readonly (float x, float z, float high)[] Masts = { (-2f, -3f, 5f), (2f, -3f, 5f), (-2.5f, -7f, 6.25f), (2.5f, -7f, 6.25f) };
    static readonly (float up, float wide, float deep)[] Yards = { (0.66f, 1.4f, 1.7f), (0.93f, 0.95f, 1f) };
    const float Tallest = 6.25f, YardHinge = 0.24f;
    const int SailRows = 10, FreeRows = 5;   // the cloth in strips; the lower ones are those that wind round the roll

    // Masts, yards and sails are one mesh, bent afresh as they move: it hangs on the first mast, the model's other parts of them
    // are only read. Its points are in the model's units, from the model's middle.
    sealed class Rigged
    {
        public Transform At;
        public Mesh Mesh;
        public readonly List<Vector3> Points = new(), Normals = new();
        public readonly List<Vector2> Uv = new();
        public readonly List<int> Triangles = new();
        public float Was = -1f;
    }

    // A part of it, from First on: its points at rest in squares from its own pivot (z toward the bow's other way, as Unity
    // has it), and where the pivot is.
    sealed class Bent
    {
        public int First;
        public Vector3 Pivot;
        public Vector3[] Rest, Normals;
    }

    sealed class Tier
    {
        public Bent Yard, Sail;
        public Rect Picture;
        public float At, Wide, Deep;
        public bool Top;
    }

    sealed class Rig
    {
        public Transform Lid;
        public Bent Shaft;
        public float X, Z, High;
        public readonly Tier[] Tiers = new Tier[Yards.Length];
    }

    sealed class Anchor
    {
        public Transform Body;
        public Vector3 Rest;
        public BlockMesh Chain;
        public Transform ChainAt;
        public int Links = -1;
        public bool? Wet;
        public float? Bed;   // the seabed's level under it, hold widths, where it is known (AnchorOn)
    }

    readonly List<Rig> _rigs = new List<Rig>();
    readonly Rigged _rigging = new Rigged();
    readonly List<Anchor> _anchors = new List<Anchor>();
    readonly List<Mesh> _bent = new List<Mesh>();   // made here, so destroyed here
    Transform _plank, _plankHead, _wheel, _rudder;
    Vector3 _plankRest;
    bool _leaving, _plankOut, _headDown;

    Vector3 PivotOf(Transform part) => _model.transform.InverseTransformPoint(part.position);

    Bent Bend(Transform part)
    {
        var mesh = part.GetComponent<MeshFilter>().sharedMesh;
        var bent = new Bent { First = _rigging.Points.Count, Pivot = PivotOf(part), Rest = mesh.vertices, Normals = mesh.normals };
        foreach (int i in mesh.triangles) _rigging.Triangles.Add(bent.First + i);
        _rigging.Points.AddRange(bent.Rest);
        _rigging.Normals.AddRange(bent.Normals);
        _rigging.Uv.AddRange(mesh.uv);
        for (int i = 0; i < bent.Rest.Length; i++) bent.Rest[i] /= Unit;
        return bent;
    }

    void Rigging()
    {
        _plank = Part("Plank");
        _plankRest = _plank.localPosition;
        _plankHead = Part("PlankHead");
        _wheel = Part("Wheel");
        _rudder = Part("Rudder");
        var read = new List<GameObject>();
        for (int i = 0; i < Masts.Length; i++)
        {
            var (x, z, high) = Masts[i];
            var mast = Part("Mast" + i);
            if (i == 0) _rigging.At = mast;
            else read.Add(mast.gameObject);
            var rig = new Rig { Lid = Part("Hatch" + i), X = x, Z = z, High = high };
            rig.Shaft = Bend(mast);
            for (int j = 0; j < Yards.Length; j++)
            {
                float scale = high / Tallest;
                var tier = rig.Tiers[j] = new Tier { At = Yards[j].up, Wide = Yards[j].wide * scale, Deep = Yards[j].deep * scale, Top = j > 0 };
                Transform yard = Part($"Mast{i}_Yard{j}"), sail = Part($"Mast{i}_Sail{j}");
                tier.Yard = Bend(yard);
                Cloth(tier, sail);
                if (i == 0) read.AddRange(new[] { yard.gameObject, sail.gameObject });
            }
            _rigs.Add(rig);
        }
        foreach (var part in read) Destroy(part);

        var mesh = _rigging.Mesh = new Mesh { name = "Rigging" };
        mesh.MarkDynamic();
        _bent.Add(mesh);
        mesh.SetVertices(_rigging.Points);
        mesh.SetTriangles(_rigging.Triangles, 0);
        _rigging.At.localPosition = Vector3.zero;
        _rigging.At.GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // The model has a sail's flat sheet, with its place in the picture; the cloth itself is laid here in strips, both its
    // halves, each strip with a front and a back.
    void Cloth(Tier tier, Transform sheet)
    {
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        foreach (var at in sheet.GetComponent<MeshFilter>().sharedMesh.uv) { low = Vector2.Min(low, at); high = Vector2.Max(high, at); }
        tier.Picture = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        int corners = 2 * SailRows * 4;
        tier.Sail = new Bent { First = _rigging.Points.Count, Pivot = PivotOf(sheet) };
        _rigging.Points.AddRange(new Vector3[2 * corners]);
        _rigging.Normals.AddRange(new Vector3[2 * corners]);
        _rigging.Uv.AddRange(new Vector2[2 * corners]);
        for (int i = 0; i < corners; i += 4)
        {
            bool left = i < corners / 2;
            foreach (int back in new[] { 0, 1 })
            {
                int a = tier.Sail.First + i + back * corners;
                _rigging.Triangles.AddRange(left == (back == 0) ? new[] { a, a + 1, a + 2, a, a + 2, a + 3 } : new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
            }
        }
    }

    // The anchors hang from their hawses, as long a chain out as each needs.
    void Anchors()
    {
        for (int i = 0; i < 2; i++)
        {
            var body = Part("Anchor" + i);
            var at = Pivot("Chain", _root, _root.InverseTransformPoint(body.position) + Vector3.down * (HawseDown * Square));
            at.localScale = Vector3.one * Square;
            var chain = new BlockMesh("Chain");
            _bent.Add(chain.Mesh);
            at.gameObject.AddComponent<MeshFilter>().sharedMesh = chain.Mesh;
            var shown = at.gameObject.AddComponent<MeshRenderer>();
            shown.sharedMaterial = AssetService.Get<Material>("Look/FigureNoShadows");
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // as the anchors themselves
            _anchors.Add(new Anchor { Body = body, Rest = body.localPosition, Chain = chain, ChainAt = at });
        }
    }

    const float HawseDown = 0.16f, Hangs = 1.4f;      // squares: where the chain leaves the hull; how far down it goes where the bed is not known
    const float AnchorLow = 1.07f, Bites = 0.35f;     // the anchor's foot under its pivot, and how much of it goes into the bed
    const float Link = 0.1f;

    // Where she lies now her anchors go down to the seabed and a third of the way into it. seabed: its height under a
    // place, both in the world.
    public void AnchorOn(System.Func<Vector3, float> seabed)
    {
        foreach (var anchor in _anchors)
        {
            Vector3 under = anchor.ChainAt.position;
            under.y = seabed(under);
            anchor.Bed = _root.InverseTransformPoint(under).y;
        }
    }

    // Lays everything that moves, for the landing's progress and the time t.
    void Pose(float t)
    {
        if (_ready >= 1f) _leaving = true;
        else if (_ready <= 0f) _leaving = false;   // turned round halfway, she goes back the way she came
        float own = Mathf.Lerp(AtSea, Ashore, _ready);
        float Over(float from, float seconds) => Span(own, from, from + seconds);

        float plank = Mathf.Max(own, Mathf.Lerp(SlideFrom, AtRest, _bow));
        float kept = _leaving ? 1f - Over(3.6f, 1f) : Kept(plank), stands = _leaving ? 1f - Over(3f, 0.5f) : Stands(plank);
        const float Out = 1.3175f;   // how far the plank is drawn in, and under the deck it goes a little lower
        _plank.localPosition = new Vector3(_plankRest.x, -0.05f * Mathf.Clamp01(kept * 5f - 1f), -5.5f + Out * kept) * Unit;
        _plankHead.localRotation = Quaternion.Euler(90f * stands, 0f, 0f);
        bool going = (_ready > 0f && _ready < 1f || _bow > 0f && _bow < 1f) && !_leaving && _root.gameObject.activeInHierarchy;
        bool wasOut = _plankOut, wasDown = _headDown;
        _plankOut = _leaving ? kept < 0.5f : plank >= SlideFrom + Slide;
        _headDown = _leaving ? stands < 0.5f : plank >= FallFrom + Fall;
        if (going && _plankOut && !wasOut) Knock(0.3f);
        if (going && _headDown && !wasDown) Knock(1f);

        float steers = Mathf.Sin(t * 1.6f) * 0.5f * Mathf.Rad2Deg * (1f - Over(2f, 1f));
        _wheel.localRotation = Quaternion.Euler(0f, 0f, steers);
        _rudder.localRotation = Quaternion.Euler(0f, -steers, 0f);

        float roll = Over(2f, 0.7f), fold = Over(2.7f, 0.4f), sink = Over(3.1f, 0.8f), open = 1f - Over(3.9f, 0.23f);
        foreach (var rig in _rigs)
        {
            rig.Lid.localPosition = new Vector3(rig.X - Mathf.Sign(rig.X) * 0.91f * open, -0.022f * Mathf.Min(1f, open * 10f), -(rig.Z + 5.5f)) * Unit;
        }
        _rigging.At.gameObject.SetActive(sink < 1f);
        if (sink < 1f) Lower(roll, fold, sink);
        foreach (var anchor in _anchors) Drop(anchor, Over(3f, 0.7f));
    }

    // The plank runs out gathering speed and is stopped dead at its end; a beat, its head tips over, falls faster and faster, strikes, and
    // hops twice, lower each time. In her own time.
    const float SlideFrom = 3.2f, Slide = 0.5f, FallFrom = 3.95f, Fall = 0.4f, Hop1 = 0.22f, Hop2 = 0.13f, AtRest = FallFrom + Fall + Hop1 + Hop2;

    static float Kept(float own)
    {
        float k = Mathf.Clamp01((own - SlideFrom) / Slide);
        return 1f - k * k;
    }

    static float Stands(float own)
    {
        float k = Mathf.Clamp01((own - FallFrom) / Fall), since = own - FallFrom - Fall;
        static float Hop(float t, float time, float high) => t <= 0f || t >= time ? 0f : 4f * high * (t / time) * (1f - t / time);
        return 1f - k * k + Hop(since, Hop1, 0.1f) + Hop(since - Hop1, Hop2, 0.03f);
    }

    // The plank has struck something: 1 for its head coming down, less for the stop at the end of its run. Whoever has the camera
    // or rocks her listens.
    public event System.Action<float> Struck;

    void Knock(float hard)
    {
        if (hard >= 1f)
        {
            foreach (float x in new[] { -0.5f, -0.3f, -0.1f, 0.1f, 0.3f, 0.5f }) SpawnSmoke.At(_root.TransformPoint(new Vector3(x, Deck, Bow - RampLength)), 1.5f);
            foreach (float x in new[] { -0.4f, 0f, 0.4f }) Spray.Burst(_root.TransformPoint(new Vector3(x, Deck + 0.01f, Bow - RampLength)), 5, 0.07f, Splinter, 2.2f, 0.6f);
        }
        else
            foreach (float x in new[] { -0.5f, 0.5f }) SpawnSmoke.At(_root.TransformPoint(new Vector3(x, Deck, Bow)), 0.8f);
        Struck?.Invoke(hard);
    }
    static readonly Color Splinter = new Color(0.52f, 0.32f, 0.17f);

    // Her plank let down at sea too, all else as it is: room before the bow for a scene on her fore deck.
    public bool BowDown { get; set; }
    float _bow;   // how far along that is

    // The mast goes straight down with all that hangs on it. Whatever of it has passed under the deck is folded flat
    // there, above the plank: the hull is shallower than a mast is tall.
    static float Stow(float y, float origin, float drop)
    {
        float over = y + origin - drop;
        return drop <= 0f || over >= -0.015f ? y : Mathf.Max(-0.061f, -0.015f + (over + 0.015f) * 0.22f) - origin + drop;
    }

    void Lower(float roll, float fold, float sink)
    {
        float now = roll + fold + sink;
        if (now == _rigging.Was) return;
        _rigging.Was = now;
        foreach (var rig in _rigs)
        {
            float drop = (rig.High + 0.24f) * sink;
            var shaft = rig.Shaft;
            var from = shaft.Pivot + Vector3.down * (drop * Unit);
            for (int i = 0; i < shaft.Rest.Length; i++)
            {
                Vector3 p = shaft.Rest[i];
                _rigging.Points[shaft.First + i] = from + new Vector3(p.x, Stow(p.y, 0f, drop), p.z) * Unit;
            }
            foreach (var tier in rig.Tiers) Furl(tier, tier.At * rig.High, roll, fold, drop);
        }
        var mesh = _rigging.Mesh;
        mesh.SetVertices(_rigging.Points);
        mesh.SetNormals(_rigging.Normals);
        mesh.SetUVs(0, _rigging.Uv);
        mesh.RecalculateBounds();
    }

    // Both halves of a yard turn down about its clevis, the sail's with them. The sail winds round a roll that rises from its foot; the
    // printed crest goes into it at its real size. up: the yard's height on the mast.
    void Furl(Tier tier, float up, float roll, float fold, float drop)
    {
        float angle = fold * Mathf.PI / 2f, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
        Vector3 Place(float side, float x, float y, float z) =>
            new Vector3(side * (YardHinge + (x - YardHinge) * cos + y * sin), Stow(y * cos - (x - YardHinge) * sin, up, drop), z) * Unit;

        var (points, normals, uv) = (_rigging.Points, _rigging.Normals, _rigging.Uv);
        var yard = tier.Yard;
        var down = Vector3.down * (drop * Unit);
        for (int i = 0; i < yard.Rest.Length; i++)
        {
            Vector3 p = yard.Rest[i], n = yard.Normals[i];
            float side = p.x < 0f ? -1f : 1f, x = Mathf.Abs(p.x);
            bool lift = p.y > 0.088f;   // the lines to the yard's ends lie down along it before it turns
            points[yard.First + i] = yard.Pivot + down + Place(side, lift ? x + roll * (YardHinge + 0.09f) : x, lift ? p.y + (0.055f - p.y) * roll : p.y, p.z);
            normals[yard.First + i] = new Vector3(n.x * cos + side * n.y * sin, n.y * cos - side * n.x * sin, n.z);
        }

        int first = tier.Sail.First, half = SailRows * 4, corners = 2 * half;
        var hung = tier.Sail.Pivot + down;
        float hangs = 1f - roll, round = 0.062f * roll, tucked = Mathf.Max(0f, roll - 0.9f) * 10f;
        for (int i = 0; i < corners; i++)
        {
            float side = i < half ? -1f : 1f;
            int corner = i % 4, row = i % half / 4 + (corner < 2 ? 1 : 0);
            float u = corner == 1 || corner == 2 ? 1f : 0f;
            float arc = Mathf.Max(0f, row - FreeRows) / (SailRows - FreeRows), v = hangs * Mathf.Min(1f, row / (float)FreeRows);
            float theta = arc * 5.6f, high = tier.Deep * (tier.Top ? 0.68f + 0.32f * u : 1f - 0.12f * u);
            float x = u * tier.Wide * (1f + (tier.Top ? -0.28f : 0.065f) * v) + (1f - u) * YardHinge * tucked;
            float y = -0.07f - high * v - round * (0.85f + Mathf.Sin(theta));
            float z = (Mathf.Sin(Mathf.PI * v) * tier.Deep * 0.2f + 0.045f * v) * Mathf.Min(1f, hangs * 3f) + round * (1f - Mathf.Cos(theta));
            points[first + i] = points[first + i + corners] = hung + Place(side, x, y, -z);
            float along = Mathf.Min(1f, v + theta * round / high);
            uv[first + i] = uv[first + i + corners] =
                new Vector2(Mathf.Lerp(tier.Picture.xMin, tier.Picture.xMax, (side * u + 1f) / 2f), Mathf.Lerp(tier.Picture.yMax, tier.Picture.yMin, along));
        }
        for (int i = 0; i < corners; i += 4)
        {
            int a = first + i;
            var n = Vector3.Cross(points[a + 2] - points[a], points[a + 3] - points[a + 1]).normalized * (i < half ? 1f : -1f);
            for (int k = a; k < a + 4; k++) (normals[k], normals[k + corners]) = (n, -n);
        }
    }

    void Drop(Anchor anchor, float share)
    {
        float deep = anchor.Bed is float bed ? Mathf.Max(0f, (Deck - bed) / Square - AnchorLow + Bites) : Hangs, drop = deep * share;
        anchor.Body.localPosition = anchor.Rest + Vector3.down * (drop * Unit);
        float length = drop + 0.36f - HawseDown;
        int links = Mathf.Max(1, Mathf.CeilToInt(length / Link));
        if (links != anchor.Links)
        {
            anchor.Links = links;
            anchor.Chain.Clear();
            for (int i = 0; i < links; i++)
            {
                float y = -i * Link;
                anchor.Chain.Add(new Vector3(0f, y - 0.07f, 0f), new Vector3(0.05f, 0.06f, 0.05f), Quaternion.identity, ((Color)Iron).linear);
                anchor.Chain.Add(new Vector3(0f, y - 0.02f, 0f), new Vector3(0.086f, 0.04f, 0.08f), Quaternion.identity, ((Color)(i % 4 == 0 ? Brass : Iron)).linear);
            }
            anchor.Chain.Apply();
        }
        anchor.ChainAt.localScale = new Vector3(1f, length / (links * Link), 1f) * Square;
        // Rings where it goes into the water or comes out of it.
        Vector3 at = _root.InverseTransformPoint(anchor.Body.position);
        bool wet = at.y - 0.7f * Square < Waterline;
        if (anchor.Wet.HasValue && wet != anchor.Wet.Value)
            for (int i = 0; i < 3; i++) Ripple(at, i * 0.18f, 0.2f, 1.3f, 0.012f);
        anchor.Wet = wet;
    }
}
