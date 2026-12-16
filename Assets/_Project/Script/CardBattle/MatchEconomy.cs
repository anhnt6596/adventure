using UnityEngine;

public enum ResourceKind { Gold }

// Gold buys everything and has no ceiling: the level hands some out at the start, and more comes from gold mines
// and from chests broken open.
public class MatchEconomy
{
    public float Gold { get; private set; }

    public MatchEconomy(float start) => Gold = start;

    public bool CanAfford(int gold) => Gold >= gold;

    public bool TrySpend(int gold)
    {
        if (!CanAfford(gold)) return false;
        Gold -= gold;
        return true;
    }

    public void Add(ResourceKind kind, float amount) => Gold += amount;
}
