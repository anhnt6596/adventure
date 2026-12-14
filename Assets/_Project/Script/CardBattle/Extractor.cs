using UnityEngine;

// Works one slot of the deposit it stands on. Steel and spirit stone go straight into the match stock; on a mana node it
// speeds up mana regeneration instead, for as long as the node lasts.
public class Extractor : MonoBehaviour
{
    ResourceNode _node;
    MatchEconomy _economy;
    BattleWorld _world;
    float _rate;
    float _manaBonus;
    bool _boosting;

    public static void Attach(BattleStructure structure, ResourceNode node, int slot, BattleWorld world,
                              MatchEconomy economy, float rate, float manaBonus)
    {
        var e = structure.gameObject.AddComponent<Extractor>();
        e._node = node;
        e._world = world;
        e._economy = economy;
        e._rate = rate;
        e._manaBonus = manaBonus;
        node.Occupy(slot, e);
    }

    void Update()
    {
        if (_node == null || !_world.Playing) { SetBoost(false); return; }

        float taken = _node.Take(_rate * Time.deltaTime);
        if (taken <= 0f) { SetBoost(false); return; }

        if (_node.Kind == ResourceKind.Mana) SetBoost(true);
        else _economy.Add(_node.Kind, taken);
    }

    void SetBoost(bool on)
    {
        if (on == _boosting) return;
        _boosting = on;
        _economy.ManaBonusRate += on ? _manaBonus : -_manaBonus;
    }

    void OnDestroy()
    {
        SetBoost(false);
        if (_node != null) _node.Release(this);
    }
}
