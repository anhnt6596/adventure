using UnityEngine;

public static class BattleColors
{
    public static readonly Color PlayerStructure = new Color(0.2f, 0.5f, 0.95f);
    public static readonly Color EnemyStructure = new Color(0.85f, 0.25f, 0.2f);
    public static readonly Color HealthPlayer = new Color(0.3f, 0.9f, 0.35f);
    public static readonly Color HealthEnemy = new Color(0.95f, 0.25f, 0.2f);
    public static readonly Color HealthTrail = new Color(0.75f, 0.55f, 0.45f);
    public static readonly Color HealthBack = new Color(0.08f, 0.08f, 0.08f, 0.85f);
    public static readonly Color Valid = new Color(0.2f, 1f, 0.3f, 0.35f);
    public static readonly Color ManaStorage = new Color(0.55f, 0.8f, 1f);
    public static readonly Color Forbidden = new Color(1f, 0.15f, 0.15f, 0.18f);
    public static readonly Color Invalid = new Color(1f, 0.2f, 0.2f, 0.35f);

    public static Color Of(ResourceKind kind) => kind switch
    {
        ResourceKind.Mana => new Color(0.65f, 0.3f, 1f),
        ResourceKind.Steel => new Color(0.75f, 0.6f, 0.45f),
        _ => new Color(0.25f, 0.95f, 0.85f),
    };
}
