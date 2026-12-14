using UnityEngine;

public enum ResourceKind { Mana, Steel, Spirit }

// Mana regenerates up to its cap; steel and spirit stone only come from extraction and raids.
public class MatchEconomy
{
    readonly float _cap;
    readonly float _baseRate;

    public float Mana { get; private set; }
    public float ManaCap => _cap;
    public float ManaBonusRate { get; set; }
    public float Steel { get; private set; }
    public float Spirit { get; private set; }

    public MatchEconomy(float cap, float baseRate, float start)
    {
        _cap = cap;
        _baseRate = baseRate;
        Mana = Mathf.Min(start, cap);
    }

    public void Tick(float dt) => Mana = Mathf.Min(_cap, Mana + (_baseRate + ManaBonusRate) * dt);

    public bool CanAfford(int mana) => Mana >= mana;

    public bool TrySpend(int mana)
    {
        if (!CanAfford(mana)) return false;
        Mana -= mana;
        return true;
    }

    public void Add(ResourceKind kind, float amount)
    {
        switch (kind)
        {
            case ResourceKind.Mana: Mana = Mathf.Min(_cap, Mana + amount); break;
            case ResourceKind.Steel: Steel += amount; break;
            case ResourceKind.Spirit: Spirit += amount; break;
        }
    }
}
