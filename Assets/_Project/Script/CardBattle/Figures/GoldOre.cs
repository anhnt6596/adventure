using System.Collections.Generic;
using UnityEngine;

// The gold ore block: a heap of grey boulders with nuggets of gold bulging out of it. When it is broken the heap
// bursts into flying stone and gold; the gold it gives leaves from where the nuggets were.
//
// Built in footprint widths (the boulders sit on a square one wide) and scaled to the structure's size.
public class GoldOre : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const int Bits = 24;
    const float BitLife = 0.7f;
    const float BitSpeed = 2.2f;        // world units a second, outward and up
    const float Gravity = 9f;

    static readonly Color Stone = new Color(0.55f, 0.54f, 0.56f);
    static readonly Color StoneDark = new Color(0.42f, 0.41f, 0.44f);
    static readonly Color StoneLight = new Color(0.66f, 0.65f, 0.66f);
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);
    static readonly Color GoldShine = new Color(1f, 0.95f, 0.6f);

    // Boulders: centre, size, yaw. The biggest in the middle, the rest leaning on it.
    static readonly (Vector3 at, Vector3 size, float yaw, Color color)[] Boulders =
    {
        (new Vector3(0f, 0.22f, 0f), new Vector3(0.52f, 0.44f, 0.46f), 20f, Stone),
        (new Vector3(0.22f, 0.13f, 0.16f), new Vector3(0.3f, 0.26f, 0.3f), 50f, StoneDark),
        (new Vector3(-0.24f, 0.12f, 0.1f), new Vector3(0.28f, 0.24f, 0.32f), -25f, StoneLight),
        (new Vector3(-0.05f, 0.09f, -0.26f), new Vector3(0.34f, 0.18f, 0.2f), 10f, StoneDark),
        (new Vector3(0.05f, 0.5f, 0.02f), new Vector3(0.3f, 0.16f, 0.28f), 40f, StoneLight),
    };

    // Nuggets: centre, size. Sunk into the boulders' faces toward the camera's side, one on top.
    static readonly (Vector3 at, float size)[] Nuggets =
    {
        (new Vector3(0.12f, 0.28f, -0.22f), 0.12f),
        (new Vector3(-0.18f, 0.2f, -0.17f), 0.09f),
        (new Vector3(0.26f, 0.2f, -0.02f), 0.1f),
        (new Vector3(0.02f, 0.6f, 0f), 0.1f),
        (new Vector3(-0.32f, 0.16f, 0.06f), 0.08f),
        (new Vector3(0.12f, 0.12f, -0.33f), 0.07f),
    };

    readonly List<Renderer> _parts = new List<Renderer>();
    readonly List<Material> _paint = new List<Material>();
    readonly List<Transform> _nuggets = new List<Transform>();
    float _flash;

    public float Height { get; private set; }

    public static GoldOre Build(BattleStructure structure, float width)
    {
        var root = new GameObject("GoldOre") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        root.localScale = Vector3.one * width;

        var ore = root.gameObject.AddComponent<GoldOre>();
        foreach (var b in Boulders) ore.Part(root, b.at, b.size, b.color, new Vector3(0f, b.yaw, 0f));
        foreach (var n in Nuggets)
        {
            // Turned 45 so a corner bulges out, a pale glint on its top.
            var nugget = new GameObject("Nugget") { layer = root.gameObject.layer }.transform;
            nugget.SetParent(root, false);
            nugget.localPosition = n.at;
            nugget.localRotation = Quaternion.Euler(20f, 45f, 15f);
            ore.Part(nugget, Vector3.zero, Vector3.one * n.size, Gold);
            ore.Part(nugget, new Vector3(0f, n.size * 0.45f, 0f), new Vector3(n.size * 0.45f, n.size * 0.2f, n.size * 0.45f), GoldShine);
            ore._nuggets.Add(nugget);
        }
        ore.Height = 0.75f * width;
        structure.Health.Damaged += _ => ore.Flash();
        return ore;
    }

    // Where the nuggets are, for the gold to leave from: one point per nugget, cycled.
    public Vector3 Source(int i) => _nuggets[i % _nuggets.Count].position;

    // Bursts the heap into stone and gold, left in the world so they outlive the structure.
    public void Shatter()
    {
        var burst = Spray.Create(BitLife, Gravity);
        float size = transform.lossyScale.x;
        Vector3 mid = transform.position + Vector3.up * (0.3f * size);
        for (int i = 0; i < Bits; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.8f;
            bool gold = i % 3 == 0;
            burst.Add(mid, dir.normalized * BitSpeed * Random.Range(0.6f, 1.2f), size * Random.Range(0.06f, 0.12f),
                gold ? Gold : (i % 2 == 0 ? Stone : StoneDark));
        }
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler);
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        for (int i = 0; i < _parts.Count; i++) _parts[i].sharedMaterial = BlockFigure.Material(Color.white);
    }

    void Update()
    {
        if (_flash > 0f && (_flash -= Time.deltaTime) <= 0f)
            for (int i = 0; i < _parts.Count; i++) _parts[i].sharedMaterial = _paint[i];
    }
}
