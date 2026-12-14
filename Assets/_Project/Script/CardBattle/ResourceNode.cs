using System.Collections.Generic;
using UnityEngine;

// A deposit of mana, steel or spirit stone over a few cells, one extractor to a cell. They all draw on the same
// stock, so more extractors empty it faster. A card dropped on it takes the free cell nearest the drop.
public class ResourceNode : MonoBehaviour
{
    Vector3[] _slots;              // cell centres
    Extractor[] _occupants;
    float _cell;

    public ResourceKind Kind { get; private set; }
    public float Stock { get; private set; }
    // A mana deposit never runs dry: its extractors speed up mana for as long as they stand.
    public bool Depletes => Kind != ResourceKind.Gold;
    bool HasStock => !Depletes || Stock > 0f;
    public int SlotCount => _slots.Length;
    public IReadOnlyList<Vector3> Cells => _slots;

    public int Used
    {
        get
        {
            int n = 0;
            foreach (var o in _occupants) if (o != null && o.Standing) n++;
            return n;
        }
    }

    public bool Free => HasStock && Used < SlotCount;

    public static ResourceNode Build(ResourceKind kind, float stock, List<Vector3> cells, float cellSize,
                                     Transform parent)
    {
        var go = new GameObject($"{kind}Node");
        go.transform.SetParent(parent, false);
        Vector3 mid = Vector3.zero;
        foreach (var c in cells) mid += c;
        go.transform.position = mid / Mathf.Max(1, cells.Count);

        var node = go.AddComponent<ResourceNode>();
        node.Kind = kind;
        node.Stock = stock;
        node._cell = cellSize;
        node._slots = cells.ToArray();
        node._occupants = new Extractor[cells.Count];

        var color = BattleColors.Of(kind);
        foreach (var c in cells)
        {
            var plate = BattleVisual.Plate(go.transform, Vector2.one * cellSize * 0.94f, color * new Color(1f, 1f, 1f, 0.35f));
            plate.transform.position = c + Vector3.up * 0.02f;
            var pad = BattleVisual.Disc(go.transform, cellSize * 0.3f, color * new Color(0.6f, 0.6f, 0.6f, 0.6f));
            pad.transform.position = c + Vector3.up * 0.03f;
        }
        return node;
    }

    public bool Contains(Vector3 world)
    {
        float half = _cell * 0.5f;
        foreach (var c in _slots)
            if (Mathf.Abs(world.x - c.x) <= half && Mathf.Abs(world.z - c.z) <= half) return true;
        return false;
    }

    // The cell under a point, or -1 off the deposit.
    public int SlotAt(Vector3 world)
    {
        float half = _cell * 0.5f;
        for (int i = 0; i < _slots.Length; i++)
            if (Mathf.Abs(world.x - _slots[i].x) <= half && Mathf.Abs(world.z - _slots[i].z) <= half) return i;
        return -1;
    }

    public bool SlotFree(int slot) => slot >= 0 && slot < _slots.Length && !Taken(slot) && HasStock;

    // The empty cell nearest a point, or -1 when every cell has its extractor.
    public int FreeSlotNear(Vector3 at)
    {
        int best = -1;
        float bestSq = float.MaxValue;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (Taken(i)) continue;
            float sq = (_slots[i] - at).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = i; }
        }
        return best;
    }

    bool Taken(int slot) => _occupants[slot] != null && _occupants[slot].Standing;

    public Vector3 SlotPosition(int slot) => _slots[slot];

    public void Occupy(int slot, Extractor extractor) => _occupants[slot] = extractor;

    public void Release(Extractor extractor)
    {
        for (int i = 0; i < _occupants.Length; i++)
            if (_occupants[i] == extractor) _occupants[i] = null;
    }

    public float Take(float amount)
    {
        if (!Depletes) return amount;
        float taken = Mathf.Min(amount, Stock);
        Stock -= taken;
        return taken;
    }
}
