using System.Collections.Generic;
using UnityEngine;

// What moves of the ship as she lands and as she puts to sea, as Docs/ui-mockups/ship-tile.js moves it, its numbers the
// mockup's: squares, and seconds of her own time. The sails roll up into their yards, the yards fold down along the
// masts, the masts sink through the deck and the lids close over them; meanwhile the plank slides out under the deck, its
// head, which stood across the bow as her front rail, drops onto the quay, and the anchors go down. Put to sea it all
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

    // A mesh of the model's bent afresh as the rig moves: a copy, its points at rest in squares from its part's pivot (z
    // toward the bow's other way, as Unity has it).
    sealed class Bent
    {
        public Mesh Mesh;
        public Vector3[] Rest, Points, Normals, Turned;
    }

    sealed class Tier
    {
        public Bent Yard, Sail;
        public Vector2[] Uv;
        public Rect Picture;
        public float At, Wide, Deep;
        public bool Top;
    }

    sealed class Rig
    {
        public Transform Root, Lid;
        public Bent Shaft;
        public float X, Z, High, Was = -1f;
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
    readonly List<Anchor> _anchors = new List<Anchor>();
    readonly List<Mesh> _bent = new List<Mesh>();   // made here, so destroyed here
    Transform _plank, _plankHead, _wheel, _rudder;
    Vector3 _plankRest;
    bool _leaving, _headDown;

    Bent Bend(Transform part)
    {
        var filter = part.GetComponent<MeshFilter>();
        var mesh = Instantiate(filter.sharedMesh);
        filter.sharedMesh = mesh;
        mesh.MarkDynamic();
        _bent.Add(mesh);
        var rest = mesh.vertices;
        for (int i = 0; i < rest.Length; i++) rest[i] /= Unit;
        var normals = mesh.normals;
        return new Bent { Mesh = mesh, Rest = rest, Points = new Vector3[rest.Length], Normals = normals, Turned = (Vector3[])normals.Clone() };
    }

    void Rigging()
    {
        _plank = Part("Plank");
        _plankRest = _plank.localPosition;
        _plankHead = Part("PlankHead");
        _wheel = Part("Wheel");
        _rudder = Part("Rudder");
        for (int i = 0; i < Masts.Length; i++)
        {
            var (x, z, high) = Masts[i];
            var rig = new Rig { Root = Part("Mast" + i), Lid = Part("Hatch" + i), X = x, Z = z, High = high };
            rig.Shaft = Bend(rig.Root);
            for (int j = 0; j < Yards.Length; j++)
            {
                float scale = high / Tallest;
                var tier = rig.Tiers[j] = new Tier { At = Yards[j].up, Wide = Yards[j].wide * scale, Deep = Yards[j].deep * scale, Top = j > 0 };
                tier.Yard = Bend(Part($"Mast{i}_Yard{j}"));
                Cloth(tier, Part($"Mast{i}_Sail{j}"));
            }
            _rigs.Add(rig);
        }
    }

    // The model has a sail's flat sheet, with its place in the picture; the cloth itself is laid here in strips, both its
    // halves, each strip with a front and a back.
    void Cloth(Tier tier, Transform sheet)
    {
        var filter = sheet.GetComponent<MeshFilter>();
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        foreach (var at in filter.sharedMesh.uv) { low = Vector2.Min(low, at); high = Vector2.Max(high, at); }
        tier.Picture = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        int corners = 2 * SailRows * 4;
        var mesh = new Mesh { name = sheet.name };
        mesh.MarkDynamic();
        filter.sharedMesh = mesh;
        _bent.Add(mesh);
        tier.Uv = new Vector2[2 * corners];
        tier.Sail = new Bent { Mesh = mesh, Points = new Vector3[2 * corners] };
        var triangles = new List<int>();
        for (int i = 0; i < corners; i += 4)
        {
            bool left = i < corners / 2;
            foreach (int back in new[] { 0, 1 })
            {
                int a = i + back * corners;
                triangles.AddRange(left == (back == 0) ? new[] { a, a + 1, a + 2, a, a + 2, a + 3 } : new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
            }
        }
        mesh.vertices = tier.Sail.Points;
        mesh.SetTriangles(triangles, 0);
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
            at.gameObject.AddComponent<MeshRenderer>().sharedMaterial = AssetService.Get<Material>("Look/FigureNoShadows");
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

        float kept = 1f - Over(_leaving ? 3.6f : 3.2f, 1f), stands = 1f - Over(_leaving ? 3f : 4.1f, 0.5f);
        const float Out = 1.3175f;   // how far the plank is drawn in, and under the deck it goes a little lower
        _plank.localPosition = new Vector3(_plankRest.x, -0.05f * Mathf.Clamp01(kept * 5f - 1f), -5.5f + Out * kept) * Unit;
        _plankHead.localRotation = Quaternion.Euler(90f * stands, 0f, 0f);
        bool down = stands < 0.02f;
        if (down && !_headDown && _target > 0.5f && _ready < 1f && _root.gameObject.activeInHierarchy)
            foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f }) SpawnSmoke.At(_root.TransformPoint(new Vector3(x, Deck, Bow - RampLength)));
        _headDown = down;

        float steers = Mathf.Sin(t * 1.6f) * 0.5f * Mathf.Rad2Deg * (1f - Over(2f, 1f));
        _wheel.localRotation = Quaternion.Euler(0f, 0f, steers);
        _rudder.localRotation = Quaternion.Euler(0f, -steers, 0f);

        float roll = Over(2f, 0.7f), fold = Over(2.7f, 0.4f), sink = Over(3.1f, 0.8f), open = 1f - Over(3.9f, 0.23f);
        foreach (var rig in _rigs)
        {
            rig.Lid.localPosition = new Vector3(rig.X - Mathf.Sign(rig.X) * 0.91f * open, -0.022f * Mathf.Min(1f, open * 10f), -(rig.Z + 5.5f)) * Unit;
            rig.Root.gameObject.SetActive(sink < 1f);
            if (sink < 1f) Lower(rig, roll, fold, sink);
        }
        foreach (var anchor in _anchors) Drop(anchor, Over(3f, 0.7f));
    }

    // The mast goes straight down with all that hangs on it. Whatever of it has passed under the deck is folded flat
    // there, above the plank: the hull is shallower than a mast is tall.
    static float Stow(float y, float origin, float drop)
    {
        float over = y + origin - drop;
        return drop <= 0f || over >= -0.015f ? y : Mathf.Max(-0.061f, -0.015f + (over + 0.015f) * 0.22f) - origin + drop;
    }

    void Lower(Rig rig, float roll, float fold, float sink)
    {
        float now = roll + fold + sink;
        if (now == rig.Was) return;
        rig.Was = now;
        float drop = (rig.High + 0.24f) * sink;
        var at = rig.Root.localPosition;
        rig.Root.localPosition = new Vector3(at.x, -drop * Unit, at.z);
        var shaft = rig.Shaft;
        for (int i = 0; i < shaft.Rest.Length; i++)
        {
            Vector3 p = shaft.Rest[i];
            shaft.Points[i] = new Vector3(p.x, Stow(p.y, 0f, drop), p.z) * Unit;
        }
        shaft.Mesh.vertices = shaft.Points;
        shaft.Mesh.RecalculateBounds();
        foreach (var tier in rig.Tiers) Furl(tier, tier.At * rig.High, roll, fold, drop);
    }

    // Both halves of a yard turn down about its clevis, the sail's with them. The sail winds round a roll that rises from its foot; the
    // printed crest goes into it at its real size. up: the yard's height on the mast.
    static void Furl(Tier tier, float up, float roll, float fold, float drop)
    {
        float angle = fold * Mathf.PI / 2f, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
        Vector3 Place(float side, float x, float y, float z) =>
            new Vector3(side * (YardHinge + (x - YardHinge) * cos + y * sin), Stow(y * cos - (x - YardHinge) * sin, up, drop), z) * Unit;

        var yard = tier.Yard;
        for (int i = 0; i < yard.Rest.Length; i++)
        {
            Vector3 p = yard.Rest[i], n = yard.Normals[i];
            float side = p.x < 0f ? -1f : 1f, x = Mathf.Abs(p.x);
            bool lift = p.y > 0.088f;   // the lines to the yard's ends lie down along it before it turns
            yard.Points[i] = Place(side, lift ? x + roll * (YardHinge + 0.09f) : x, lift ? p.y + (0.055f - p.y) * roll : p.y, p.z);
            yard.Turned[i] = new Vector3(n.x * cos + side * n.y * sin, n.y * cos - side * n.x * sin, n.z);
        }
        yard.Mesh.vertices = yard.Points;
        yard.Mesh.normals = yard.Turned;
        yard.Mesh.RecalculateBounds();

        var points = tier.Sail.Points;
        int corners = points.Length / 2;
        float hangs = 1f - roll, round = 0.062f * roll, tucked = Mathf.Max(0f, roll - 0.9f) * 10f;
        for (int i = 0; i < corners; i++)
        {
            float side = i < corners / 2 ? -1f : 1f;
            int corner = i % 4, row = i % (corners / 2) / 4 + (corner < 2 ? 1 : 0);
            float u = corner == 1 || corner == 2 ? 1f : 0f;
            float arc = Mathf.Max(0f, row - FreeRows) / (SailRows - FreeRows), v = hangs * Mathf.Min(1f, row / (float)FreeRows);
            float theta = arc * 5.6f, high = tier.Deep * (tier.Top ? 0.68f + 0.32f * u : 1f - 0.12f * u);
            float x = u * tier.Wide * (1f + (tier.Top ? -0.28f : 0.065f) * v) + (1f - u) * YardHinge * tucked;
            float y = -0.07f - high * v - round * (0.85f + Mathf.Sin(theta));
            float z = (Mathf.Sin(Mathf.PI * v) * tier.Deep * 0.2f + 0.045f * v) * Mathf.Min(1f, hangs * 3f) + round * (1f - Mathf.Cos(theta));
            points[i] = points[i + corners] = Place(side, x, y, -z);
            float down = Mathf.Min(1f, v + theta * round / high);
            tier.Uv[i] = tier.Uv[i + corners] =
                new Vector2(Mathf.Lerp(tier.Picture.xMin, tier.Picture.xMax, (side * u + 1f) / 2f), Mathf.Lerp(tier.Picture.yMax, tier.Picture.yMin, down));
        }
        var cloth = tier.Sail.Mesh;
        cloth.vertices = points;
        cloth.uv = tier.Uv;
        cloth.RecalculateNormals();
        cloth.RecalculateBounds();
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
