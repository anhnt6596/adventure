using System.Collections.Generic;
using UnityEngine;

// The player's base: the dogs' castle, over its whole square. A low crenellated wall runs round a cobbled yard,
// with a square tower at each corner (the front pair taller, a sentry dog on each) and a gatehouse in
// the middle of the front wall, a bone over its arch. At the back of the yard stands the hall, its roof in the side's
// colour. Before the hall's door the king, a crowned dog, keeps the treasure chest; when the Fishing Dog lands a catch the
// lid flies open, coins spring out and the king waves. The two sentries defend the base, each throwing bones at a target
// of its own.
//
// Built in footprint widths (the plinth is a square one wide) and scaled to the structure's footprint; the dogs and
// the chest are troop-sized whatever the footprint. Its front is turned square to the grid toward whatever it is
// told to face: the enemy's base.
public class DogKeep : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float KingHeight = 0.6f;
    const float LidOpen = 110f;
    const float OpenTime = 0.9f;       // the lid stands open and the king waves this long after a payout
    const float PennantFlap = 12f;
    const float Floor = 0.024f;        // top of the plinth
    const float Inset = 0.38f;         // the curtain wall's middle line, from the square's middle
    const float WallHeight = 0.06f;    // low, so it hides nothing in the yard or beyond it
    const float WallThick = 0.03f;
    const float GateHeight = 0.12f;
    const float GateGap = 0.18f;       // wide enough for the troops coming out, no more
    const float Pillar = 0.04f;

    static readonly Color Stone = new Color(0.86f, 0.82f, 0.74f);
    static readonly Color StoneDark = new Color(0.62f, 0.6f, 0.56f);
    static readonly Color Cobble = new Color(0.72f, 0.69f, 0.63f);
    static readonly Color Doorway = new Color(0.16f, 0.12f, 0.1f);
    static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Iron = new Color(0.3f, 0.31f, 0.34f);
    static readonly Color Bone = new Color(0.96f, 0.93f, 0.82f);
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    readonly List<Transform> _pennants = new List<Transform>();
    readonly List<BlockFigure> _dogs = new List<BlockFigure>();
    Transform _root, _lid, _coins;
    BlockFigure _king;
    Fisher _fisher;
    float _flash, _open, _width, _guardHeight;

    public float Height { get; private set; }
    public IShooterView[] Guards => _guards.ToArray();
    // Where each guard stands, in the same order: a guard's reach is measured from it, not from the base.
    public Transform[] GuardSpots => _guardBodies.ConvertAll(g => g.transform).ToArray();

    readonly List<IShooterView> _guards = new List<IShooterView>();
    readonly List<BlockFigure> _guardBodies = new List<BlockFigure>();

    // Only so many posts are manned; the dogs on the others are not there at all.
    public void ManGuards(int count)
    {
        for (int i = _guardBodies.Count - 1; i >= Mathf.Max(0, count); i--)
        {
            if (_guardBodies[i] != null) _guardBodies[i].gameObject.SetActive(false);
            _guardBodies.RemoveAt(i);
            _guards.RemoveAt(i);
        }
    }

    public static DogKeep Build(BattleStructure structure, float width, Color side, Vector3 facing, float guardHeight)
    {
        var root = new GameObject("DogKeep") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        root.localScale = Vector3.one * width;
        // The model's front is -z.
        float yaw = Mathf.Round(Mathf.Atan2(-facing.x, -facing.z) * Mathf.Rad2Deg / 90f) * 90f;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);

        var keep = root.gameObject.AddComponent<DogKeep>();
        BlockBake.Begin("DogKeep", root, side);
        keep._root = root;
        keep._width = width;
        keep._guardHeight = guardHeight;
        keep.Ground(root);
        keep.Walls(root);
        for (int x = -1; x <= 1; x += 2)
        {
            keep.Tower(root, new Vector3(x * Inset, 0f, -Inset), 0.15f, 0.14f, side, sentry: true);
            keep.Tower(root, new Vector3(x * Inset, 0f, Inset), 0.13f, 0.17f, side, sentry: false);
        }
        keep.Gate(root, side);
        keep.Hall(root, side);
        keep.Treasure(root);
        keep.Height = 0.5f * width;
        keep._model = BlockBake.End();
        structure.Health.Damaged += _ => keep.Flash();
        return keep;
    }


    void OnDestroy()
    {
        if (_fisher != null) _fisher.Caught -= Payout;
    }

    void Ground(Transform root)
    {
        Part(root, new Vector3(0f, Floor * 0.5f, 0f), new Vector3(1f, Floor, 1f), StoneDark);
        Part(root, new Vector3(0f, Floor + 0.002f, 0f), new Vector3(0.86f, 0.004f, 0.86f), Cobble);
        // A path of paler flags from the gate to the hall's door.
        Part(root, new Vector3(0f, Floor + 0.005f, -0.18f), new Vector3(0.12f, 0.004f, 0.4f), Stone);
    }

    // The four runs of wall between the towers, the front one parted for the gate, merlons along the tops. Each run
    // ends inside a tower or a gate pillar, so no end face lies flush with one of theirs.
    void Walls(Transform root)
    {
        for (int edge = 0; edge < 4; edge++)
        {
            var rot = Quaternion.Euler(0f, edge * 90f, 0f);
            var turn = new Vector3(0f, edge * 90f, 0f);
            var runs = edge == 2   // the front
                ? new[] { (-Inset, -GateGap * 0.5f - Pillar * 0.5f), (GateGap * 0.5f + Pillar * 0.5f, Inset) }
                : new[] { (-Inset, Inset) };
            foreach (var (from, to) in runs)
            {
                float mid = (from + to) * 0.5f, len = to - from;
                Part(root, rot * new Vector3(mid, Floor + WallHeight * 0.5f, Inset), new Vector3(len, WallHeight, WallThick), Stone, turn);
                int slots = Mathf.FloorToInt(len / 0.03f);
                for (int i = 1; i < slots - 1; i += 2)
                    Part(root, rot * new Vector3(from + (i + 0.5f) * len / slots, Floor + WallHeight + 0.01f, Inset),
                        new Vector3(len / slots, 0.02f, WallThick + 0.006f), Stone, turn);
            }
        }
    }

    // Two pillars either side of the gap in the front wall, a lintel with a bone on it, the portcullis drawn up under
    // it and a banner in the side's colour down each pillar.
    void Gate(Transform root, Color side)
    {
        float half = GateGap * 0.5f + Pillar * 0.5f;
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, new Vector3(s * half, Floor + GateHeight * 0.5f, -Inset), new Vector3(Pillar, GateHeight, 0.06f), StoneDark);
            Part(root, new Vector3(s * half, Floor + GateHeight * 0.55f, -Inset - 0.033f), new Vector3(Pillar * 0.7f, GateHeight * 0.6f, 0.004f), side);
        }
        // The lintel overhangs the pillars all round, so its faces stand clear of theirs.
        Part(root, new Vector3(0f, Floor + GateHeight + 0.015f, -Inset), new Vector3(GateGap + Pillar * 2f + 0.02f, 0.03f, 0.07f), StoneDark);
        for (int i = -1; i <= 1; i++)
            Part(root, new Vector3(i * 0.045f, Floor + GateHeight - 0.015f, -Inset), new Vector3(0.01f, 0.03f, 0.01f), Iron);
        Part(root, new Vector3(0f, Floor + GateHeight - 0.027f, -Inset), new Vector3(GateGap, 0.01f, 0.012f), Iron);
        var bone = Pivot("Bone", root, new Vector3(0f, Floor + GateHeight + 0.015f, -Inset - 0.04f), new Vector3(0f, 0f, 90f));
        bone.localScale = Vector3.one * 0.16f;
        BoneProp.Build(bone, Vector3.zero, (p, c, s, col) => Part(p, c, s, Bone));
    }

    // A square tower: a body and a jutting top course with merlons at the corners. A front one is an open lookout
    // with a sentry on it, a bone in its paw; a back one has a stepped roof in the side's colour and a pennant.
    void Tower(Transform root, Vector3 at, float w, float h, Color side, bool sentry)
    {
        var t = Pivot("Tower", root, at);
        Part(t, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), Stone);
        Part(t, new Vector3(0f, h + 0.012f, 0f), new Vector3(w + 0.025f, 0.024f, w + 0.025f), StoneDark);
        float m = (w + 0.025f) * 0.5f - 0.012f;
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(t, new Vector3(x * m, h + 0.024f + 0.0175f, z * m), new Vector3(0.024f, 0.035f, 0.024f), StoneDark);
        if (sentry)
        {
            var dog = Dog(t, new Vector3(0f, h + 0.024f, 0f), Vector3.back, _guardHeight, TroopFigure.ThrowingDog);
            _guards.Add(dog.AsShooter());
            _guardBodies.Add(dog);
            return;
        }

        Part(t, new Vector3(0f, h + 0.06f, 0f), new Vector3(w * 0.8f, 0.05f, w * 0.8f), side);
        Part(t, new Vector3(0f, h + 0.1f, 0f), new Vector3(w * 0.48f, 0.04f, w * 0.48f), side);
        Part(t, new Vector3(0f, h + 0.13f, 0f), new Vector3(w * 0.2f, 0.025f, w * 0.2f), side);
        Part(t, new Vector3(0f, h + 0.19f, 0f), new Vector3(0.006f, 0.1f, 0.006f), Wood);
        var pennant = Pivot("Pennant", t, new Vector3(0f, h + 0.22f, 0f));
        Part(pennant, new Vector3(0.03f, 0f, 0f), new Vector3(0.06f, 0.03f, 0.004f), side);
        Part(pennant, new Vector3(0.068f, 0f, 0f), new Vector3(0.018f, 0.015f, 0.004f), side);
        _pennants.Add(pennant);
    }

    // At the back of the yard: walls, a stepped gable, a roof in the side's colour, an arched door with a bone over
    // it, a window either side of the door, steps before it and a banner pole either side of the steps.
    void Hall(Transform root, Color side)
    {
        float z = 0.17f, front = z - 0.15f;
        Part(root, new Vector3(0f, Floor + 0.12f, z), new Vector3(0.44f, 0.24f, 0.3f), Stone);
        Part(root, new Vector3(0f, Floor + 0.265f, z), new Vector3(0.3f, 0.05f, 0.3f), Stone);
        Part(root, new Vector3(0f, Floor + 0.31f, z), new Vector3(0.16f, 0.04f, 0.3f), Stone);
        Part(root, new Vector3(0f, Floor + 0.34f, z), new Vector3(0.05f, 0.025f, 0.3f), Stone);
        for (int s = -1; s <= 1; s += 2)
            Part(root, new Vector3(s * 0.115f, Floor + 0.3f, z), new Vector3(0.29f, 0.03f, 0.36f), side, new Vector3(0f, 0f, -s * 34f));

        Part(root, new Vector3(0f, Floor + 0.08f, front - 0.003f), new Vector3(0.1f, 0.16f, 0.006f), Doorway);
        Part(root, new Vector3(0f, Floor + 0.165f, front - 0.003f), new Vector3(0.065f, 0.02f, 0.006f), Doorway);
        for (int s = -1; s <= 1; s += 2)
            Part(root, new Vector3(s * 0.14f, Floor + 0.15f, front - 0.003f), new Vector3(0.045f, 0.06f, 0.006f), Doorway);
        var bone = Pivot("Bone", root, new Vector3(0f, Floor + 0.21f, front - 0.008f), new Vector3(0f, 0f, 90f));
        bone.localScale = Vector3.one * 0.3f;
        BoneProp.Build(bone, Vector3.zero, (p, c, s, col) => Part(p, c, s, Bone));
        Part(root, new Vector3(0f, Floor + 0.01f, front - 0.03f), new Vector3(0.16f, 0.02f, 0.06f), StoneDark);

        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, new Vector3(s * 0.12f, Floor + 0.13f, front - 0.08f), new Vector3(0.012f, 0.26f, 0.012f), Wood);
            var flag = Pivot("Pennant", root, new Vector3(s * 0.12f, Floor + 0.23f, front - 0.08f));
            Part(flag, new Vector3(s * 0.03f, -0.02f, 0f), new Vector3(0.06f, 0.08f, 0.004f), side);
            _pennants.Add(flag);
        }
    }

    // The chest before the hall's steps with a heap of gold beside it, and the crowned king standing by it.
    void Treasure(Transform root)
    {
        // Built in world units under a pivot that undoes the footprint's scale.
        var chest = Pivot("Chest", root, new Vector3(0.05f, Floor, -0.12f), new Vector3(0f, -15f, 0f));
        chest.localScale = Vector3.one / _width;
        Part(chest, new Vector3(0f, 0.09f, 0f), new Vector3(0.3f, 0.18f, 0.2f), Wood);
        Part(chest, new Vector3(0f, 0.09f, 0f), new Vector3(0.31f, 0.04f, 0.21f), Gold);
        Part(chest, new Vector3(0f, 0.1f, -0.105f), new Vector3(0.07f, 0.1f, 0.01f), Gold);
        _lid = Pivot("Lid", chest, new Vector3(0f, 0.18f, 0.1f));
        Part(_lid, new Vector3(0f, 0.04f, -0.1f), new Vector3(0.31f, 0.08f, 0.21f), Wood);
        Part(_lid, new Vector3(0f, 0.04f, -0.21f), new Vector3(0.07f, 0.07f, 0.012f), Gold);
        _coins = Pivot("Coins", chest, new Vector3(0f, 0.17f, 0f));
        Part(_coins, Vector3.zero, new Vector3(0.26f, 0.03f, 0.16f), Gold);
        foreach (var (x, z, s) in new[] { (0.3f, 0.05f, 0.12f), (0.26f, -0.1f, 0.09f), (0.4f, -0.05f, 0.07f) })
            Part(chest, new Vector3(x, s * 0.5f, z), new Vector3(s, s, s), Gold, new Vector3(0f, 45f, 0f));

        _king = Dog(root, new Vector3(-0.08f, Floor, -0.1f), new Vector3(0.2f, 0f, -1f), KingHeight);
        // A gold crown: a band round the top of the head and a point at each corner.
        _king.Box(_king.Head, new Vector3(0f, 0.4f, 0.01f), new Vector3(0.3f, 0.07f, 0.26f), Gold);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            _king.Box(_king.Head, new Vector3(x * 0.12f, 0.46f, 0.01f + z * 0.1f), new Vector3(0.05f, 0.06f, 0.05f), Gold);
        _king.Posing = f =>
        {
            if (_open <= 0f) return;
            float wave = Mathf.Sin((1f - _open / OpenTime) * Mathf.PI * 4f);
            f.ArmR.localRotation = Quaternion.Euler(-160f, 0f, 20f + wave * 25f);
        };
    }

    // facing in the keep's frame; height in world units.
    BlockFigure Dog(Transform parent, Vector3 at, Vector3 facing, float height, TroopFigure kind = TroopFigure.PlainDog)
    {
        var spot = Pivot("Spot", parent, at);
        var dog = BlockFigure.Create(kind, spot, height / _width);
        Vector3 world = _root.TransformDirection(facing).normalized;
        dog.Aim(world);
        dog.transform.rotation = Quaternion.LookRotation(world);
        _dogs.Add(dog);
        return dog;
    }

    void Payout()
    {
        _open = OpenTime;
        var coins = Spray.Create(0.7f, 7f);
        for (int i = 0; i < 8; i++)
        {
            var v = Random.insideUnitSphere * 0.6f;
            v.y = Mathf.Abs(v.y) + 1.8f;
            coins.Add(_coins.position, v, 0.07f, Gold);
        }
    }

    void Update()
    {
        // The Fishing Dog's fisher comes to the base after the body is built, if the deck has the card at all.
        if (_fisher == null && (_fisher = GetComponentInParent<Fisher>()) != null) _fisher.Caught += Payout;
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);
        if (_open > 0f) _open -= dt;
        float lid = _open > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (OpenTime - _open) / 0.1f, _open / 0.25f)) : 0f;
        _lid.localRotation = Quaternion.Euler(lid * LidOpen, 0f, 0f);

        float t = Time.time;
        for (int i = 0; i < _pennants.Count; i++)
            _pennants[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 4f + i * 1.3f) * PennantFlap, 0f);
    }

    Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler, takesShadows: true);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        foreach (var dog in _dogs) dog.Flash();
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }
}
