using UnityEngine;

// Works one slot of the deposit it stands on. Steel and spirit stone go straight into the match stock; on a gold
// node it adds to the match's gold income instead, for as long as the extractor stands.
public class Extractor : MonoBehaviour
{
    ResourceNode _node;
    MatchEconomy _economy;
    BattleWorld _world;
    float _rate;
    float _goldRate;
    bool _boosting;
    Damageable _health;

    // Still holding its slot: alive. A killed extractor frees its cell at once, not when its body is cleaned up.
    public bool Standing => this != null && _health != null && _health.IsAlive;

    public static void Attach(BattleStructure structure, ResourceNode node, int slot, BattleWorld world,
                              MatchEconomy economy, float rate, float goldRate)
    {
        var e = structure.gameObject.AddComponent<Extractor>();
        e._node = node;
        e._world = world;
        e._economy = economy;
        e._rate = rate;
        e._goldRate = goldRate;
        e._health = structure.Health;
        node.Occupy(slot, e);
    }

    void Update()
    {
        if (_node == null || !_world.Playing) { SetBoost(false); return; }

        float taken = _node.Take(_rate * Time.deltaTime);
        if (taken <= 0f) { SetBoost(false); return; }

        if (_node.Kind == ResourceKind.Gold) SetBoost(true);
        else _economy.Add(_node.Kind, taken);
    }

    void SetBoost(bool on)
    {
        if (on == _boosting) return;
        _boosting = on;
        _economy.GoldRate += on ? _goldRate : -_goldRate;
    }

    void OnDestroy()
    {
        SetBoost(false);
        if (_node != null) _node.Release(this);
    }
}
