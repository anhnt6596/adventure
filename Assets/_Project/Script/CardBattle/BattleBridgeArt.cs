using UnityEngine;

// The look of a battle bridge, built from its walkable deck so the two always agree: a stone deck the size of
// the Bridge's DeckRect, laid with planks, low parapets down both long sides over the water (and a little past it
// onto each bank) and piers standing in the water. At
// each end a pair of bastions flanks the deck, built into its parapets: the tower seats of the crossing (see
// Bastions; the battle puts pedestals and towers on them). Rebuilt whenever it is enabled, in the editor too; the
// pieces are never saved, only the deck size is.
[ExecuteAlways]
[RequireComponent(typeof(Bridge))]
public class BattleBridgeArt : MonoBehaviour
{
    const float DeckThickness = 0.35f;
    // Just over the ground tiles, so where the deck lies on the bank it does not fight them, and under the ground
    // shadows (drawn 0.02 up, see GroundShadow's _Lift), so troops on the deck still cast onto it.
    const float DeckTop = 0.012f;
    const float PlankEvery = 0.9f;
    const float ParapetWidth = 0.3f, ParapetHeight = 0.45f;
    const float RailPast = 0.5f;       // tiles the parapets run on past the water's edge onto each bank
    const float PierEvery = 3f, PierDepth = 1.2f;
    public const float BastionSize = 2.2f;
    const float BastionHeight = 0.1f, MerlonSize = 0.35f;

    static readonly Color Deck = new Color(0.62f, 0.6f, 0.56f);
    static readonly Color Plank = new Color(0.52f, 0.5f, 0.47f);
    static readonly Color Parapet = new Color(0.72f, 0.7f, 0.66f);
    static readonly Color Pier = new Color(0.45f, 0.43f, 0.41f);

    [Tooltip("The tower seats at the bridge's ends; off for a bare crossing.")]
    [SerializeField] bool bastions = true;

    Transform _art;

    // The middle of each bastion's top, in world space: two at each end of the deck, one either side.
    public Vector3[] Bastions
    {
        get
        {
            if (!bastions || !(GetComponent<Bridge>().Shape is DeckRect deck)) return new Vector3[0];
            var at = new Vector3[4];
            int i = 0;
            foreach (float end in new[] { -1f, 1f })
                foreach (float side in new[] { -1f, 1f })
                    at[i++] = transform.TransformPoint(BastionLocal(deck, end, side)) + Vector3.up * BastionHeight;
            return at;
        }
    }

    static Vector3 BastionLocal(DeckRect deck, float end, float side) =>
        new Vector3(side * (deck.width * 0.5f + BastionSize * 0.5f - ParapetWidth * 0.5f), 0f,
                    end * (deck.length * 0.5f - BastionSize * 0.5f));

    void OnEnable() => Build();

    void OnDisable()
    {
        if (_art != null) Kill(_art.gameObject);
        _art = null;
    }

    void Build()
    {
        if (_art != null) Kill(_art.gameObject);
        if (!(GetComponent<Bridge>().Shape is DeckRect deck)) return;

        var root = new GameObject("BridgeArt") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
        _art = root.transform;
        _art.SetParent(transform, false);
        float w = deck.width, l = deck.length;

        Block(new Vector3(0f, DeckTop - DeckThickness * 0.5f, 0f), new Vector3(w, DeckThickness, l), Deck);
        for (float z = -l * 0.5f + PlankEvery * 0.5f; z < l * 0.5f; z += PlankEvery)
            Block(new Vector3(0f, DeckTop + 0.002f, z), new Vector3(w - ParapetWidth * 2f, 0.004f, 0.08f), Plank);
        var (railFrom, railTo) = RailSpan(l);
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * (w - ParapetWidth) * 0.5f;
            Block(new Vector3(x, DeckTop + ParapetHeight * 0.5f, (railFrom + railTo) * 0.5f),
                  new Vector3(ParapetWidth, ParapetHeight, railTo - railFrom), Parapet);
            for (float z = -l * 0.5f + PierEvery * 0.5f; z < l * 0.5f; z += PierEvery)
                Block(new Vector3(x, -DeckThickness - PierDepth * 0.5f, z),
                      new Vector3(ParapetWidth * 1.6f, PierDepth, ParapetWidth * 1.6f), Pier);
        }

        if (bastions)
        {
            foreach (float end in new[] { -1f, 1f })
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = BastionLocal(deck, end, side);
                    // The footing stops a little under the top slab and inside it, so no two faces share a plane.
                    float depth = DeckThickness + PierDepth;
                    Block(c + new Vector3(0f, -0.01f - depth * 0.5f, 0f), new Vector3(BastionSize - 0.04f, depth, BastionSize - 0.04f), Pier);
                    Block(c + new Vector3(0f, BastionHeight * 0.5f, 0f), new Vector3(BastionSize, BastionHeight, BastionSize), Parapet);
                    float m = (BastionSize - MerlonSize) * 0.5f;
                    foreach (var (mx, mz) in new[] { (-m, -m), (-m, m), (m, -m), (m, m) })
                        Block(c + new Vector3(mx, BastionHeight + MerlonSize * 0.5f, mz), Vector3.one * MerlonSize, Parapet);
                }
        }
    }

    // Along the deck's length, in local z: the stretch over water down its middle, carried RailPast tiles on
    // onto each bank. The whole length when there is no terrain to ask or no water under it.
    (float from, float to) RailSpan(float l)
    {
        float half = l * 0.5f;
        var terrain = FindTerrain();
        if (terrain == null) return (-half, half);
        float lo = float.MaxValue, hi = float.MinValue;
        for (float z = -half; z <= half; z += terrain.CellSize * 0.1f)
        {
            if (!terrain.WorldToCell(transform.TransformPoint(new Vector3(0f, 0f, z)), out int x, out int y)
                || terrain.IsWalkable(x, y)) continue;
            lo = Mathf.Min(lo, z);
            hi = Mathf.Max(hi, z);
        }
        if (lo > hi) return (-half, half);
        float past = RailPast * terrain.CellSize;
        return (Mathf.Max(-half, lo - past), Mathf.Min(half, hi + past));
    }

    // The map's terrain: the nearest one under any of the bridge's parents.
    TerrainGrid FindTerrain()
    {
        for (var t = transform.parent; t != null; t = t.parent)
        {
            var grid = t.GetComponentInChildren<TerrainGrid>();
            if (grid != null) return grid;
        }
        return null;
    }

    void Block(Vector3 at, Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        Kill(go.GetComponent<Collider>());
        go.layer = gameObject.layer;
        go.transform.SetParent(_art, false);
        go.transform.localPosition = at;
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        var block = new MaterialPropertyBlock();
        r.sharedMaterial = Shared;
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        r.SetPropertyBlock(block);
    }

    static Material _shared;
    static Material Shared
    {
        get
        {
            if (_shared != null) return _shared;
            var shader = Shader.Find("Battle/BandedLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            _shared = new Material(shader) { hideFlags = HideFlags.DontSave };
            return _shared;
        }
    }

    static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
