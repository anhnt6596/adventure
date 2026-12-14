using UnityEngine;

// A deposit of mana, steel or spirit stone: a rectangle of ground with room for several extractors in a tight grid.
// They all draw on the same stock, so more extractors empty it faster. A card dropped anywhere on it takes the
// next free slot.
public class ResourceNode : MonoBehaviour
{
    Vector3[] _slots;
    Extractor[] _occupants;

    public ResourceKind Kind { get; private set; }
    public float Stock { get; private set; }
    public Vector2 Size { get; private set; }
    public int SlotCount => _slots.Length;

    public int Used
    {
        get
        {
            int n = 0;
            foreach (var o in _occupants) if (o != null) n++;
            return n;
        }
    }

    public bool Free => Stock > 0f && Used < SlotCount;

    public static ResourceNode Build(ResourceKind kind, float stock, int slots, Vector3 at, Vector2 size,
                                     Transform parent)
    {
        var go = new GameObject($"{kind}Node");
        go.transform.SetParent(parent, false);
        go.transform.position = at;

        var node = go.AddComponent<ResourceNode>();
        node.Kind = kind;
        node.Stock = stock;
        node.Size = size;
        int n = Mathf.Max(1, slots);
        node._slots = new Vector3[n];
        node._occupants = new Extractor[n];

        var color = BattleColors.Of(kind);
        BattleVisual.Plate(go.transform, size, color * new Color(1f, 1f, 1f, 0.35f));

        // A grid shaped like the ground: a square takes rows and columns alike, a tall strip stacks front to back.
        int cols = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(n * size.x / size.y)));
        int rows = Mathf.CeilToInt(n / (float)cols);
        float cell = Mathf.Min(size.x / cols, size.y / rows);
        for (int i = 0; i < n; i++)
        {
            int r = i / cols, c = i % cols;
            var local = new Vector3((c - (cols - 1) * 0.5f) * cell, 0f, ((rows - 1) * 0.5f - r) * cell);
            node._slots[i] = go.transform.position + local;
            var pad = BattleVisual.Disc(go.transform, 0.4f, color * new Color(0.6f, 0.6f, 0.6f, 0.6f));
            pad.transform.position = node._slots[i] + Vector3.up * 0.01f;
        }
        return node;
    }

    public bool Contains(Vector3 world)
    {
        Vector3 d = world - transform.position;
        return Mathf.Abs(d.x) <= Size.x * 0.5f && Mathf.Abs(d.z) <= Size.y * 0.5f;
    }

    // The first empty slot, or -1 when every slot is taken.
    public int FirstFreeSlot()
    {
        for (int i = 0; i < _occupants.Length; i++)
            if (_occupants[i] == null) return i;
        return -1;
    }

    public Vector3 SlotPosition(int slot) => _slots[slot];

    public void Occupy(int slot, Extractor extractor) => _occupants[slot] = extractor;

    public void Release(Extractor extractor)
    {
        for (int i = 0; i < _occupants.Length; i++)
            if (_occupants[i] == extractor) _occupants[i] = null;
    }

    public float Take(float amount)
    {
        float taken = Mathf.Min(amount, Stock);
        Stock -= taken;
        return taken;
    }
}
