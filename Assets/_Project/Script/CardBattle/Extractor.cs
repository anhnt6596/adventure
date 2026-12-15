using UnityEngine;

// Holds one slot of the gold deposit it stands on and is a gold well (see GoldWell), making gold every so often
// for as long as it stands.
public class Extractor : MonoBehaviour
{
    ResourceNode _node;
    Damageable _health;

    // Still holding its slot: alive. A killed extractor frees its cell at once, not when its body is cleaned up.
    public bool Standing => this != null && _health != null && _health.IsAlive;

    public static void Attach(BattleStructure structure, ResourceNode node, int slot, BattleWorld world,
                              float goldInterval, int gold)
    {
        var e = structure.gameObject.AddComponent<Extractor>();
        e._node = node;
        e._health = structure.Health;
        node.Occupy(slot, e);
        GoldWell.Attach(structure, world, goldInterval, gold);
    }

    void OnDestroy()
    {
        if (_node != null) _node.Release(this);
    }
}
