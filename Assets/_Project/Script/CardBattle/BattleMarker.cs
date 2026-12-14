using UnityEngine;

public enum BattleMarkerKind
{
    PlayerBase, EnemyBase, EnemyBarracks, EnemyStorage, EnemyDefender,
    ManaNode, SteelNode, SpiritNode, EnemyTower, EnemyRangedDefender,
}

// Placed on a card-battle map prefab: where each structure, node and defender goes.
// The match builds the actual entities from these on load.
public class BattleMarker : MonoBehaviour
{
    public BattleMarkerKind kind;

    [Tooltip("Node: how close an extractor snaps to it.")]
    [Min(0f)] public float radius = 1f;

    [Tooltip("Node: how many extractors the deposit has room for.")]
    [Min(1)] public int slots = 1;

    public Vector3 Position => transform.position;

    void OnDrawGizmos()
    {
        Gizmos.color = kind switch
        {
            BattleMarkerKind.PlayerBase => Color.cyan,
            BattleMarkerKind.ManaNode => new Color(0.7f, 0.3f, 1f),
            BattleMarkerKind.SteelNode => new Color(1f, 0.6f, 0.3f),
            BattleMarkerKind.SpiritNode => new Color(0.3f, 1f, 0.9f),
            _ => Color.red,
        };
        const int seg = 32;
        Vector3 c = transform.position;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius,
                            c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius);
        }
    }
}
