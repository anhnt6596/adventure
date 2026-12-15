using System.Collections.Generic;
using UnityEngine;

// An arrow tower, either side's: a small open lookout, a rail in the side's colour round its floor and an archery
// target hung on its front corner to say what it is, with two crossbowmen up on it (dogs, or the enemy's cats; the
// code calls them dogs). The tower shoots as one; the dogs take
// the shots in turn, and each bolt leaves the crossbow of the dog whose turn it is.
//
// What holds the floor up shows the tower's level, rebuilt whenever it is upgraded: bare stilts, then braced, then
// on stone footings, then a hexagonal stone tower. The stone tower carries a hexagonal stone deck with a parapet in
// the side's colour in place of the wooden floor, its rail and corner stilts. The dogs stay on whichever it is.
//
// Built in footprint widths (the stilts stand on a square one wide) and scaled to the structure's size.
public class ArcherHut : MonoBehaviour, IShooterView
{
    const float FlashTime = 0.08f;
    const float Floor = 0.65f;        // top of the floor the dogs stand on, at the first level
    const float LevelRise = 0.2f;     // the floor stands this much higher for each level up
    const float DogHeight = 0.55f;    // shows over the rail from the waist up
    const float StiltTop = 1f;        // the stilts stand up past the rail at the corners
    const float BoltGrow = 2.5f;      // a bolt swells to this many times its size in the crossbow as it flies off
    static readonly Color Trail = new Color(1f, 1f, 1f, 0.6f);
    const float DogSpacing = 0.2f;    // either side of the middle

    static readonly Color Wood = new Color(0.62f, 0.44f, 0.27f);
    static readonly Color WoodDark = new Color(0.42f, 0.28f, 0.16f);
    static readonly Color Shaft = new Color(0.7f, 0.55f, 0.35f);
    static readonly Color Head = new Color(0.45f, 0.48f, 0.52f);
    static readonly Color Fletch = new Color(0.95f, 0.95f, 0.92f);
    static readonly Color TargetRed = new Color(0.85f, 0.2f, 0.18f);
    static readonly Color TargetWhite = new Color(0.96f, 0.94f, 0.88f);
    static readonly Color TargetGold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Stone = new Color(0.66f, 0.66f, 0.7f);
    static readonly Color StoneDark = new Color(0.5f, 0.5f, 0.55f);
    static readonly Color Doorway = new Color(0.18f, 0.14f, 0.12f);

    const int Levels = 4;
    const float Corner = 0.38f;       // stilts stand this far out from the middle, both ways
    const float HexApothem = 0.38f;   // the stone tower, middle to the middle of a face
    const float HexFront = 135f;      // yaw of the face looking out at the front-right corner

    readonly List<Renderer> _parts = new List<Renderer>();
    readonly List<Material> _paint = new List<Material>();
    readonly BlockFigure[] _dogs = new BlockFigure[2];
    readonly List<Renderer> _baseParts = new List<Renderer>();
    readonly List<Material> _basePaint = new List<Material>();
    Transform _base, _deck, _top;
    bool _stoneTop;
    float _floor = Floor;
    Color _side;
    Watchtower _tower;
    int _level = -1;
    BlockFigure _shooter;
    int _turn;
    float _flash;

    // Top of the dogs' heads, in world units above the structure's foot.
    public float Height { get; private set; }

    public static ArcherHut Build(BattleStructure structure, float radius, Color side,
                                  TroopFigure archer = TroopFigure.CrossbowDog)
    {
        var root = new GameObject("ArcherHut") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        float scale = radius * 2f * 0.9f;
        root.localScale = Vector3.one * scale;

        var hut = root.gameObject.AddComponent<ArcherHut>();
        hut._side = side;
        hut._deck = new GameObject("Deck") { layer = root.gameObject.layer }.transform;
        hut._deck.SetParent(root, false);
        hut.Raise(0);
        for (int i = 0; i < hut._dogs.Length; i++)
        {
            var spot = new GameObject("Spot") { layer = root.gameObject.layer }.transform;
            spot.SetParent(hut._deck, false);
            spot.localPosition = new Vector3((i == 0 ? -1f : 1f) * DogSpacing, Floor, 0.05f);
            hut._dogs[i] = BlockFigure.Create(archer, spot, DogHeight);
        }
        hut.Height = Mathf.Max(Floor + DogHeight, StiltTop) * scale;
        structure.Health.Damaged += _ => hut.Flash();
        return hut;
    }

    // The tower is attached after the body is built, so its level is looked up once both are in place.
    void Start() => _tower = GetComponentInParent<Watchtower>();

    // Everything from the floor up but the dogs, built for the first level's floor height and lifted whole with the
    // floor: wooden on stilts, or stone on the stone tower.
    void Frame(bool stone)
    {
        if (_top != null) Destroy(_top.gameObject);
        _parts.Clear();
        _paint.Clear();
        _stoneTop = stone;
        var root = _top = new GameObject("Top") { layer = gameObject.layer }.transform;
        _top.SetParent(_deck, false);
        Color side = _side;

        if (stone)
        {
            // The deck overhangs the tower all round; the parapet stands on its edge.
            HexPart(root, HexApothem + 0.06f, 0f, Floor - 0.07f, 0.07f, StoneDark);
            HexPart(root, HexApothem + 0.05f, HexApothem - 0.01f, Floor, 0.2f, side);
            return;
        }

        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(root, new Vector3(x * Corner, (Floor + StiltTop) * 0.5f, z * Corner),
                new Vector3(0.08f, StiltTop - Floor, 0.08f), WoodDark);
        Part(root, new Vector3(0f, Floor - 0.03f, 0f), new Vector3(0.9f, 0.06f, 0.9f), Wood);

        // The rail: front and back run the full width, the sides fit between them.
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, new Vector3(0f, Floor + 0.1f, s * 0.43f), new Vector3(0.9f, 0.2f, 0.04f), side);
            Part(root, new Vector3(s * 0.43f, Floor + 0.1f, 0f), new Vector3(0.04f, 0.2f, 0.82f), side);
        }
    }

    // Puts up what holds the floor at the given level (0 to Levels - 1), in place of what was there.
    void Raise(int level)
    {
        _level = level;
        float lift = Floor + level * LevelRise - _floor;
        _floor += lift;
        _deck.localPosition = new Vector3(0f, _floor - Floor, 0f);
        Height += lift * transform.localScale.y;
        var structure = GetComponentInParent<BattleStructure>();
        if (structure != null && lift != 0f) structure.Grow(lift * transform.localScale.y);

        if (_top == null || _stoneTop != level >= 3) Frame(level >= 3);
        if (_base != null) Destroy(_base.gameObject);
        _baseParts.Clear();
        _basePaint.Clear();
        _base = new GameObject("Base") { layer = gameObject.layer }.transform;
        _base.SetParent(transform, false);

        if (level < 3)
        {
            float thick = level >= 2 ? 0.11f : 0.08f;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                BasePart(new Vector3(x * Corner, _floor * 0.5f, z * Corner), new Vector3(thick, _floor, thick), WoodDark);
                if (level >= 2)
                    BasePart(new Vector3(x * Corner, 0.06f, z * Corner), new Vector3(0.17f, 0.12f, 0.17f), StoneDark);
            }
            // Level 1 on: an X of braces across each side, the front and back in front of the side ones.
            if (level >= 1)
            {
                float rise = Mathf.Atan2(_floor - 0.15f, Corner * 2f) * Mathf.Rad2Deg;
                float span = Mathf.Sqrt(Corner * 2f * Corner * 2f + (_floor - 0.15f) * (_floor - 0.15f));
                for (int s = -1; s <= 1; s += 2)
                for (int d = -1; d <= 1; d += 2)
                {
                    BasePart(new Vector3(0f, _floor * 0.5f, s * (Corner + 0.03f)), new Vector3(span, 0.035f, 0.025f), Wood,
                        new Vector3(0f, 0f, d * rise));
                    BasePart(new Vector3(s * (Corner + 0.015f), _floor * 0.5f, 0f), new Vector3(span, 0.035f, 0.025f), Wood,
                        new Vector3(0f, 90f, d * rise));
                }
            }
        }
        else
        {
            // A hexagonal stone tower up to under the deck, a wider dark course round its foot, turned so one face
            // looks out at the front-right corner where the target hangs. The doorway is on the face to its left
            // and the side's banner on the face to its right.
            HexPart(_base, HexApothem, 0f, 0f, _floor - 0.07f, Stone);
            HexPart(_base, HexApothem + 0.025f, 0f, 0f, 0.1f, StoneDark);
            OnFace(HexFront + 60f, new Vector3(0f, 0.15f, 0f), new Vector3(0.16f, 0.24f, 0.02f), Doorway);
            OnFace(HexFront - 60f, new Vector3(0f, _floor - 0.26f, 0f), new Vector3(0.14f, 0.24f, 0.02f), _side);
        }
        // The stilts stand at the corners; the tower's front face is nearer the middle than they are.
        Target(level >= 3 ? HexApothem + 0.03f - Corner * Mathf.Sqrt(2f) : 0.06f);
    }

    // A hexagonal prism, faces turned to HexFront, standing from y over height: solid when inner is 0, else a ring
    // with walls inside as well. Goes on the base's parts when parent is the base, else on the frame's.
    void HexPart(Transform parent, float apothem, float inner, float y, float height, Color color)
    {
        var go = new GameObject("Hex") { layer = gameObject.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, y, 0f);
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = HexMesh(apothem, inner, height);
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = BlockFigure.Material(color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        MeshShadow.Attach(filter);
        (parent == _base ? _baseParts : _parts).Add(r);
        (parent == _base ? _basePaint : _paint).Add(r.sharedMaterial);
    }

    static readonly Dictionary<(float, float, float), Mesh> HexMeshes = new Dictionary<(float, float, float), Mesh>();

    // Flat-shaded: each wall its own quad, the top a fan (solid) or a band of quads (ring). No bottom.
    static Mesh HexMesh(float apothem, float inner, float height)
    {
        if (HexMeshes.TryGetValue((apothem, inner, height), out var cached)) return cached;
        var v = new List<Vector3>();
        var tris = new List<int>();
        Vector3 Vertex(float a, int i, float y)
        {
            float yaw = (HexFront + 30f + i * 60f) * Mathf.Deg2Rad;
            float r = a / Mathf.Cos(30f * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(yaw) * r, y, Mathf.Cos(yaw) * r);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)   // clockwise seen from the front
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
        for (int i = 0; i < 6; i++)
        {
            int j = (i + 1) % 6;
            Quad(Vertex(apothem, j, 0f), Vertex(apothem, j, height), Vertex(apothem, i, height), Vertex(apothem, i, 0f));
            if (inner > 0f)
            {
                Quad(Vertex(inner, i, 0f), Vertex(inner, i, height), Vertex(inner, j, height), Vertex(inner, j, 0f));
                Quad(Vertex(inner, i, height), Vertex(apothem, i, height), Vertex(apothem, j, height), Vertex(inner, j, height));
            }
        }
        if (inner <= 0f)
        {
            int c = v.Count;
            v.Add(new Vector3(0f, height, 0f));
            for (int i = 0; i < 6; i++) v.Add(Vertex(apothem, i, height));
            for (int i = 0; i < 6; i++) tris.AddRange(new[] { c, c + 1 + i, c + 1 + (i + 1) % 6 });
        }
        var mesh = new Mesh { name = "Hex" };
        mesh.SetVertices(v);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        HexMeshes[(apothem, inner, height)] = mesh;
        return mesh;
    }

    // A flat piece laid on the tower's face that looks out at yaw degrees.
    void OnFace(float yaw, Vector3 at, Vector3 size, Color color)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f);
        BasePart(at + rot * Vector3.forward * (HexApothem + size.z * 0.5f), size, color, new Vector3(0f, yaw, 0f));
    }

    // Hung below the floor on the front-right corner, facing out of it and a little askew: square rings stepping
    // out toward the gold, each one standing proud of the one behind it. standOff: how far from the stilt's middle the
    // board hangs, clear of whatever is at the corner.
    void Target(float standOff)
    {
        var hang = new GameObject("Target") { layer = gameObject.layer }.transform;
        hang.SetParent(_base, false);
        hang.localPosition = new Vector3(Corner, _floor * 0.6f, -Corner);
        hang.localRotation = Quaternion.Euler(0f, -45f, 6f);

        BasePart(new Vector3(0f, 0.17f, 0.01f - standOff), new Vector3(0.02f, 0.03f, 0.02f), WoodDark, parent: hang);   // the nail
        var rings = new[] { (0.28f, TargetRed), (0.21f, TargetWhite), (0.14f, TargetRed), (0.06f, TargetGold) };
        for (int i = 0; i < rings.Length; i++)
        {
            var (width, color) = rings[i];
            BasePart(new Vector3(0f, 0f, -standOff - i * 0.008f), new Vector3(width, width, 0.02f), color, parent: hang);
        }
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color)
    {
        var r = BlockFigure.Cube(parent, center, size, color);
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void BasePart(Vector3 center, Vector3 size, Color color, Vector3 euler = default, Transform parent = null)
    {
        var r = BlockFigure.Cube(parent != null ? parent : _base, center, size, color, euler);
        _baseParts.Add(r);
        _basePaint.Add(r.sharedMaterial);
    }

    // The next dog in turn draws the shot; both turn to the target.
    public void WindUp(Vector3 direction, float duration)
    {
        _shooter = _dogs[_turn];
        _turn = (_turn + 1) % _dogs.Length;
        foreach (var dog in _dogs) dog.Aim(direction);
        _shooter.WindUp(direction, duration);
    }

    public void Strike(Vector3 direction)
    {
        if (_shooter != null) _shooter.Strike(direction);
    }

    // A bolt from the shooting dog's crossbow: leaves it at the crossbow's size, swells as it flies and draws a trail,
    // so it reads from the camera's distance.
    public void Shoot(IDamageable target, float speed, float damage, object source)
    {
        var dog = _shooter != null ? _shooter : _dogs[0];
        ThrownProp.Launch(dog.Muzzle.position, target, speed, damage, source, Bolt, dog.transform.lossyScale.x,
            tumble: false, grow: BoltGrow, trail: Trail);
    }

    // Point along +z, in the dog's body heights: a shaft, a metal head and a cross of white flights.
    static void Bolt(Transform root)
    {
        BlockFigure.Cube(root, Vector3.zero, new Vector3(0.025f, 0.025f, 0.3f), Shaft);
        BlockFigure.Cube(root, new Vector3(0f, 0f, 0.16f), new Vector3(0.045f, 0.045f, 0.05f), Head, shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.07f, 0.008f, 0.06f), Fletch, shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.008f, 0.07f, 0.06f), Fletch, shadow: false);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        foreach (var dog in _dogs) dog.Flash();
    }

    void Update()
    {
        if (_flash > 0f && (_flash -= Time.deltaTime) <= 0f) Paint(false);
        if (_tower != null)
        {
            int level = Mathf.Min(_tower.Level, Levels - 1);
            if (level != _level) Raise(level);
        }
    }

    void Paint(bool white)
    {
        Paint(_parts, _paint, white);
        Paint(_baseParts, _basePaint, white);
    }

    static void Paint(List<Renderer> parts, List<Material> paint, bool white)
    {
        for (int i = 0; i < parts.Count; i++)
            if (parts[i] != null) parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white) : paint[i];
    }
}
