using System.Collections.Generic;
using UnityEngine;

// A treasure chest on a bridge: a wooden box on iron feet with a rounded lid, iron bands over both, a gold lock on the
// front. The lid sits a little ajar on a heap of coins that glints through the gap. When it is broken it bursts into
// planks and coins.
//
// Built in footprint widths (the box is 0.8 wide) and scaled to the structure's footprint.
public class GoldChest : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float Ajar = 14f;            // degrees the lid stands open
    const float GlintEvery = 1.6f;
    const float GlintTime = 0.25f;
    const int Bits = 16;
    const float BitSpeed = 2.6f;
    const float BitLife = 0.7f;
    const float Gravity = 9f;

    const float W = 0.8f, D = 0.56f, H = 0.38f;   // the box
    const float LidH = 0.2f;

    static readonly Color Wood = new Color(0.58f, 0.35f, 0.18f);
    static readonly Color WoodDark = new Color(0.45f, 0.26f, 0.13f);
    static readonly Color Iron = new Color(0.32f, 0.33f, 0.37f);
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);
    static readonly Color GoldShine = new Color(1f, 0.95f, 0.7f);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    Transform _glint;
    float _flash, _glintAt;

    public float Height { get; private set; }

    public static GoldChest Build(BattleStructure structure, float width)
    {
        var root = new GameObject("GoldChest") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        root.localScale = Vector3.one * width;
        // Turned a little off the grid so it reads as dropped there, not placed.
        root.localRotation = Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f);

        var chest = root.gameObject.AddComponent<GoldChest>();
        BlockBake.Begin("GoldChest", root, BlockBake.NoSide);
        chest.Body(root);
        chest.Lid(root);
        chest._glintAt = Random.value * GlintEvery;
        chest.Height = (H + LidH + 0.06f) * width;
        chest._model = BlockBake.End();
        structure.Health.Damaged += _ => chest.Flash();
        return chest;
    }

    // Planked box on four iron feet, a darker rim round the top, two iron bands and iron corners, the lock plate.
    void Body(Transform root)
    {
        const float foot = 0.05f, y0 = foot;
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(root, new Vector3(x * (W * 0.5f - 0.05f), foot * 0.5f, z * (D * 0.5f - 0.05f)), new Vector3(0.1f, foot, 0.1f), Iron);
        Part(root, new Vector3(0f, y0 + H * 0.5f, 0f), new Vector3(W, H, D), Wood);
        // Plank seams: thin darker strips standing just proud of the front and back.
        for (int i = 1; i <= 2; i++)
        for (int z = -1; z <= 1; z += 2)
            Part(root, new Vector3(0f, y0 + i * H / 3f, z * (D * 0.5f + 0.004f)), new Vector3(W - 0.02f, 0.015f, 0.008f), WoodDark);
        Part(root, new Vector3(0f, y0 + H - 0.025f, 0f), new Vector3(W + 0.03f, 0.05f, D + 0.03f), WoodDark);
        foreach (float x in new[] { -0.24f, 0.24f })
            Part(root, new Vector3(x, y0 + H * 0.5f, 0f), new Vector3(0.07f, H + 0.012f, D + 0.04f), Iron);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(root, new Vector3(x * W * 0.5f, y0 + H * 0.5f, z * D * 0.5f), new Vector3(0.06f, H + 0.02f, 0.06f), Iron);
        // The lock: a gold plate on the front rim with a dark keyhole.
        Part(root, new Vector3(0f, y0 + H - 0.04f, -D * 0.5f - 0.03f), new Vector3(0.14f, 0.16f, 0.03f), Gold);
        Part(root, new Vector3(0f, y0 + H - 0.06f, -D * 0.5f - 0.047f), new Vector3(0.03f, 0.06f, 0.006f), Iron);
        // The coins heaped inside, peeping out under the lid.
        Part(root, new Vector3(0f, y0 + H + 0.02f, -0.02f), new Vector3(W - 0.12f, 0.06f, D - 0.12f), Gold);
        foreach (var (x, z) in new[] { (-0.2f, -0.12f), (0.05f, -0.16f), (0.22f, -0.1f) })
            Part(root, new Vector3(x, y0 + H + 0.05f, z), new Vector3(0.08f, 0.04f, 0.08f), Gold, new Vector3(0f, 45f, 0f));
        _glint = new GameObject("Glint") { layer = root.gameObject.layer }.transform;
        _glint.SetParent(root, false);
        _glint.localPosition = new Vector3(0.05f, y0 + H + 0.08f, -0.17f);
        Part(_glint, Vector3.zero, new Vector3(0.06f, 0.012f, 0.012f), GoldShine);
        Part(_glint, Vector3.zero, new Vector3(0.012f, 0.06f, 0.012f), GoldShine);
        _glint.localScale = Vector3.zero;
    }

    // Hinged at the back of the top: a rounded top from stepped slabs, iron bands over it, open a little.
    void Lid(Transform root)
    {
        var lid = new GameObject("Lid") { layer = root.gameObject.layer }.transform;
        lid.SetParent(root, false);
        lid.localPosition = new Vector3(0f, 0.05f + H, D * 0.5f + 0.015f);
        lid.localRotation = Quaternion.Euler(-Ajar, 0f, 0f);
        float z = -(D + 0.03f) * 0.5f;
        Part(lid, new Vector3(0f, LidH * 0.25f, z), new Vector3(W + 0.03f, LidH * 0.5f, D + 0.03f), Wood);
        Part(lid, new Vector3(0f, LidH * 0.62f, z), new Vector3(W + 0.03f, LidH * 0.25f, D * 0.8f), Wood);
        Part(lid, new Vector3(0f, LidH * 0.85f, z), new Vector3(W + 0.03f, LidH * 0.2f, D * 0.45f), Wood);
        foreach (float x in new[] { -0.24f, 0.24f })
        {
            Part(lid, new Vector3(x, LidH * 0.25f, z), new Vector3(0.07f, LidH * 0.5f + 0.012f, D + 0.05f), Iron);
            Part(lid, new Vector3(x, LidH * 0.62f, z), new Vector3(0.07f, LidH * 0.25f + 0.012f, D * 0.8f + 0.02f), Iron);
            Part(lid, new Vector3(x, LidH * 0.85f, z), new Vector3(0.07f, LidH * 0.2f + 0.012f, D * 0.45f + 0.02f), Iron);
        }
        // The hasp hanging down the front to the lock.
        Part(lid, new Vector3(0f, 0f, -D - 0.06f), new Vector3(0.06f, 0.08f, 0.02f), Gold);
    }

    // Bursts into planks, iron and coins, left in the world so they outlive the structure.
    public void Shatter()
    {
        var burst = Spray.Create(BitLife, Gravity);
        float size = transform.lossyScale.x;
        Vector3 mid = transform.position + Vector3.up * (0.3f * size);
        for (int i = 0; i < Bits; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.8f;
            Color c = i % 2 == 0 ? Gold : (i % 3 == 0 ? Iron : Wood);
            burst.Add(mid, dir.normalized * BitSpeed * Random.Range(0.6f, 1.2f), size * Random.Range(0.06f, 0.12f), c);
        }
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        if (_model != null) _model.Flash = 1f;
        for (int i = 0; i < _parts.Count; i++) _parts[i].sharedMaterial = BlockFigure.Material(Color.white, false);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f)
        {
            if (_model != null) _model.Flash = 0f;
            for (int i = 0; i < _parts.Count; i++) _parts[i].sharedMaterial = _paint[i];
        }

        // A sparkle on the coins now and then: swells and shrinks away, turning.
        _glintAt -= dt;
        if (_glintAt <= -GlintTime) _glintAt += GlintEvery;
        float k = _glintAt < 0f ? Mathf.Sin(-_glintAt / GlintTime * Mathf.PI) : 0f;
        _glint.localScale = Vector3.one * k;
        _glint.localRotation = Quaternion.Euler(0f, 0f, k * 45f);
    }
}
