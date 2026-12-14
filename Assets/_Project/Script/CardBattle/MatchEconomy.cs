using UnityEngine;

public enum ResourceKind { Gold, Steel, Spirit }

// Gold is what everything is bought with: a purse to start, a bounty for each enemy killed, and a steady trickle
// from the extractors on gold deposits. Steel and spirit stone come only from extraction.
public class MatchEconomy
{
    public float Gold { get; private set; }
    public float GoldRate { get; set; }   // gold per second from the extractors working gold deposits
    public float Steel { get; private set; }
    public float Spirit { get; private set; }

    public MatchEconomy(float startGold) => Gold = startGold;

    public void Tick(float dt) => Gold += GoldRate * dt;

    public bool CanAfford(int gold) => Gold >= gold;

    public bool TrySpend(int gold)
    {
        if (!CanAfford(gold)) return false;
        Gold -= gold;
        return true;
    }

    public void Add(ResourceKind kind, float amount)
    {
        switch (kind)
        {
            case ResourceKind.Gold: Gold += amount; break;
            case ResourceKind.Steel: Steel += amount; break;
            case ResourceKind.Spirit: Spirit += amount; break;
        }
    }
}
