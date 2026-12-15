using UnityEngine;

public enum BattleMarkerKind
{
    PlayerBase, EnemyBase, EnemyTower,
}

// Placed on a card-battle map prefab: where each structure goes.
// The match builds the actual entities from these on load.
public class BattleMarker : MonoBehaviour
{
    public BattleMarkerKind kind;

    [Tooltip("The size of the marker's circle in the scene view.")]
    [Min(0f)] public float radius = 1f;

    public Vector3 Position => transform.position;

    void OnDrawGizmos()
    {
        Gizmos.color = kind switch
        {
            BattleMarkerKind.PlayerBase => Color.cyan,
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
