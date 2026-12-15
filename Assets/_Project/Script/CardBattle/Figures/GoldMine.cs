using System.Collections.Generic;
using UnityEngine;

// The extractor on a gold deposit: a raised square of ground with a rocky outcrop on it, veined with gold, and three
// dogs. One swings a pickaxe at the rock over and over, chips flying at every blow, while the gold it has broken off
// heaps up in a cart beside it; when the gold is made a burst of nuggets jumps out of the rock and the cart is empty
// again. One stands beside the miner fanning it, one keeps watch, looking this way and that.
//
// Laid out for the battle camera's default view, from the front right: the miner side-on to the camera at the rock's
// right, the fanner just behind it, the cart in front of it and the watcher at the left, none of them in front
// of the rock.
//
// Built in footprint widths (the ground is a square one wide) and scaled to the structure's footprint, so it
// covers exactly the ground the extractor blocks.
public class GoldMine : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float Ground = 0.09f;        // top of the raised ground
    const float DogHeight = 0.5f;
    const float SwingEvery = 0.9f;     // one blow of the pickaxe in this many seconds
    const float WindUpTime = 0.45f;
    const float HeapHigh = 0.1f;       // the cart's heap at its fullest

    static readonly Vector3 RockAt = new Vector3(-0.15f, Ground, 0.1f);
    static readonly Vector3 MinerAt = new Vector3(0.2f, Ground, 0.38f);

    static readonly Color Earth = new Color(0.52f, 0.4f, 0.28f);
    static readonly Color Grass = new Color(0.45f, 0.68f, 0.32f);
    static readonly Color Stone = new Color(0.58f, 0.57f, 0.6f);
    static readonly Color StoneDark = new Color(0.45f, 0.44f, 0.48f);
    static readonly Color StoneLight = new Color(0.68f, 0.67f, 0.7f);
    static readonly Color Wood = new Color(0.62f, 0.44f, 0.27f);
    static readonly Color WoodDark = new Color(0.42f, 0.28f, 0.16f);
    static readonly Color Iron = new Color(0.4f, 0.42f, 0.46f);
    static readonly Color Leaf = new Color(0.35f, 0.65f, 0.3f);
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);
    static readonly Color GoldShine = new Color(1f, 0.95f, 0.6f);

    readonly List<Renderer> _parts = new List<Renderer>();
    readonly List<Material> _paint = new List<Material>();
    readonly List<BlockFigure> _dogs = new List<BlockFigure>();

    GoldWell _well;
    BlockFigure _miner;
    Transform _heap, _face;
    float _flash, _seed, _swing;
    bool _struck;

    public float Height { get; private set; }

    public static GoldMine Build(BattleStructure structure, float width, Color side)
    {
        var root = new GameObject("GoldMine") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        root.localScale = Vector3.one * width;

        var mine = root.gameObject.AddComponent<GoldMine>();
        mine._seed = Random.value * 10f;
        mine._swing = Random.value * SwingEvery;
        mine.Yard(root, side);
        mine.Rock(root);
        mine.Cart(root);
        mine.Dogs(root);
        mine.Height = 0.6f * width;
        structure.Health.Damaged += _ => mine.Flash();
        return mine;
    }

    // The gold is made by the well attached after the body is built, so it is looked up once both are in place.
    void Start()
    {
        _well = GetComponentInParent<GoldWell>();
        if (_well != null) _well.Made += Payout;
    }

    void OnDestroy()
    {
        if (_well != null) _well.Made -= Payout;
    }

    void Yard(Transform root, Color side)
    {
        Part(root, new Vector3(0f, 0.04f, 0f), new Vector3(1f, 0.08f, 1f), Earth);
        Part(root, new Vector3(0f, 0.08f, 0f), new Vector3(0.96f, 0.02f, 0.96f), Grass);
        // Stones set along the edge of the bank.
        foreach (var (x, z, s) in new[] { (-0.46f, -0.2f, 0.07f), (0.12f, -0.47f, 0.06f), (0.47f, 0.1f, 0.08f), (-0.2f, 0.47f, 0.06f) })
            Part(root, new Vector3(x, 0.05f, z), new Vector3(s, 0.06f, s), StoneDark);
        // The side's flag in the back corner.
        Part(root, new Vector3(-0.4f, Ground + 0.22f, 0.4f), new Vector3(0.02f, 0.44f, 0.02f), WoodDark);
        Part(root, new Vector3(-0.33f, Ground + 0.39f, 0.4f), new Vector3(0.13f, 0.09f, 0.01f), side);
    }

    // Boulders heaped into an outcrop, gold bulging out of them, the most on the face the miner works.
    void Rock(Transform root)
    {
        var rock = Pivot("Rock", root, RockAt);
        Part(rock, new Vector3(0f, 0.17f, 0f), new Vector3(0.42f, 0.34f, 0.38f), Stone, new Vector3(0f, 20f, 0f));
        Part(rock, new Vector3(-0.17f, 0.1f, -0.1f), new Vector3(0.24f, 0.2f, 0.26f), StoneDark, new Vector3(0f, -25f, 0f));
        Part(rock, new Vector3(0.06f, 0.38f, 0.04f), new Vector3(0.24f, 0.14f, 0.22f), StoneLight, new Vector3(0f, 45f, 0f));
        Part(rock, new Vector3(0.12f, 0.08f, -0.18f), new Vector3(0.2f, 0.16f, 0.16f), StoneDark, new Vector3(0f, 10f, 0f));
        foreach (var (at, s) in new[]
                 {
                     (new Vector3(0.17f, 0.22f, 0.12f), 0.08f), (new Vector3(0.1f, 0.12f, 0.2f), 0.06f),
                     (new Vector3(-0.05f, 0.27f, -0.19f), 0.07f), (new Vector3(-0.27f, 0.12f, -0.12f), 0.06f),
                     (new Vector3(0.06f, 0.46f, 0.05f), 0.06f),
                 })
        {
            Part(rock, at, Vector3.one * s, Gold, new Vector3(20f, 45f, 15f));
            Part(rock, at + Vector3.up * s * 0.45f, new Vector3(s * 0.45f, s * 0.2f, s * 0.45f), GoldShine, new Vector3(20f, 45f, 15f));
        }
        // Where the pickaxe lands: the rock's face toward the miner.
        _face = Pivot("Face", rock, new Vector3(0.17f, 0.22f, 0.13f));
    }

    // A wooden cart past the miner, the heap of gold in it growing as the next payout comes.
    void Cart(Transform root)
    {
        var cart = Pivot("Cart", root, new Vector3(0.35f, Ground, 0.03f), new Vector3(0f, 45f, 0f));
        Part(cart, new Vector3(0f, 0.09f, 0f), new Vector3(0.22f, 0.1f, 0.15f), Wood);
        Part(cart, new Vector3(0f, 0.145f, 0f), new Vector3(0.23f, 0.015f, 0.16f), WoodDark);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(cart, new Vector3(x * 0.075f, 0.03f, z * 0.08f), new Vector3(0.05f, 0.05f, 0.02f), Iron);
        _heap = Pivot("Heap", cart, new Vector3(0f, 0.14f, 0f));
        Part(_heap, new Vector3(0f, 0.5f, 0f), Vector3.one, Gold, shadow: false);
    }

    void Dogs(Transform root)
    {
        // Side-on to the camera, facing the rock's face, a pickaxe in its paws.
        Vector3 toRock = (RockAt + new Vector3(0.17f, 0f, 0.13f)) - MinerAt;
        toRock.y = 0f;
        _miner = Dog(root, MinerAt, toRock);
        var pick = _miner.Grip;
        _miner.Box(pick, new Vector3(0f, -0.15f, 0f), new Vector3(0.035f, 0.36f, 0.035f), Wood);
        _miner.Box(pick, new Vector3(0f, -0.32f, 0f), new Vector3(0.05f, 0.05f, 0.26f), Iron);
        _miner.Box(pick, new Vector3(0f, -0.32f, 0.15f), new Vector3(0.03f, 0.03f, 0.05f), Iron);
        _miner.Box(pick, new Vector3(0f, -0.32f, -0.15f), new Vector3(0.03f, 0.03f, 0.05f), Iron);

        // Just behind the miner as the camera sees it, turned to it, fanning it with a leaf.
        Vector3 fanAt = new Vector3(0.04f, Ground, 0.45f);
        var fanner = Dog(root, fanAt, MinerAt - fanAt);
        fanner.Box(fanner.Grip, new Vector3(0f, -0.06f, 0f), new Vector3(0.02f, 0.12f, 0.02f), WoodDark);
        fanner.Box(fanner.Grip, new Vector3(0f, -0.17f, 0f), new Vector3(0.16f, 0.14f, 0.02f), Leaf);
        fanner.Posing = f =>
            f.ArmR.localRotation = Quaternion.Euler(-60f + Mathf.Sin((Time.time + _seed) * 12f) * 25f, 0f, 0f);

        // At the left, level with the rock, facing the camera, keeping watch: turns its head to one side, holds,
        // then the other.
        var watcher = Dog(root, new Vector3(-0.38f, Ground, -0.12f), new Vector3(1f, 0f, -1f));
        watcher.Posing = f =>
        {
            float look = Mathf.Clamp(Mathf.Sin((Time.time + _seed) * 0.9f) * 1.6f, -1f, 1f);
            f.Head.localRotation = Quaternion.Euler(0f, look * 55f, 0f);
        };
    }

    BlockFigure Dog(Transform root, Vector3 at, Vector3 facing)
    {
        var spot = Pivot("Spot", root, at);
        var dog = BlockFigure.Create(TroopFigure.PlainDog, spot, DogHeight);
        Vector3 world = root.TransformDirection(facing).normalized;
        dog.Aim(world);
        dog.transform.rotation = Quaternion.LookRotation(world);
        _dogs.Add(dog);
        return dog;
    }

    // Gold made: a burst of nuggets jumps out of the rock, and the cart is emptied.
    void Payout() => Chips(10, true);

    // Bits knocked off the rock's face; gold among them, all gold for a payout.
    void Chips(int count, bool payout)
    {
        var chips = Spray.Create(0.5f, 8f);
        float size = transform.lossyScale.x;
        Vector3 at = _face.position;
        Vector3 away = (_miner.transform.position - at).normalized;
        for (int i = 0; i < count; i++)
        {
            var v = (away + Random.insideUnitSphere * 0.7f) * (payout ? 1.4f : 0.9f) + Vector3.up * 1.2f;
            bool gold = payout || i % 3 == 0;
            chips.Add(at, v * size, size * Random.Range(0.025f, payout ? 0.06f : 0.04f), gold ? Gold : Stone);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);

        // Raise the pick, bring it down, chips fly; again.
        Vector3 toRock = _face.position - _miner.transform.position;
        _swing += dt;
        if (_swing >= SwingEvery)
        {
            _swing -= SwingEvery;
            _struck = false;
            _miner.WindUp(toRock, WindUpTime);
        }
        if (!_struck && _swing >= WindUpTime)
        {
            _struck = true;
            _miner.Strike(toRock);
            Chips(4, false);
        }

        float full = _well != null ? _well.Progress : 0f;
        _heap.localScale = new Vector3(0.18f, Mathf.Max(0.001f, full * HeapHigh), 0.12f);
    }

    Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default, bool shadow = true)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler, shadow);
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
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white) : _paint[i];
    }
}
