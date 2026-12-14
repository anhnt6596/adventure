using System;
using UnityEngine;

public enum CardKind { Troop, Extractor, Tower, Wall }

// Which hostile a troop goes for when several are in sight.
public enum TargetPriority { Nearest, UnitsFirst, StructuresFirst }

// The beats of one attack: how long it takes to lock on to a new target, how long the swing takes before the
// blow lands, and how fast its shot flies (0 = a melee blow that lands at the end of the swing).
[Serializable]
public class AttackTiming
{
    [Min(0f)] public float aimTime = 0.15f;
    [Min(0f)] public float windup = 0.4f;
    [Min(0f)] public float projectileSpeed = 0f;
}

[Serializable]
public class TroopStats
{
    [Min(1)] public int count = 1;
    [Min(1f)] public float hp = 100f;
    [Min(0f)] public float damage = 10f;
    [Tooltip("Seconds between blows.")]
    [Min(0.05f)] public float attackInterval = 1f;
    [Tooltip("Reach from body edge to target edge, in world units.")]
    [Min(0f)] public float range = 0.5f;
    [Tooltip("How far it notices hostiles. Capped by the combat index cell (8).")]
    [Range(0.5f, 8f)] public float sight = 5f;
    [Min(0f)] public float speed = 1f;
    [Min(0.05f)] public float bodyRadius = 0.35f;
    [Min(0f)] public float mass = 1f;
    public TargetPriority priority = TargetPriority.Nearest;
    public Color color = Color.white;
    public AttackTiming timing = new AttackTiming();
}

[Serializable]
public class CardDef
{
    public string id;
    public string displayName;
    [Min(0)] public int manaCost = 3;
    public CardKind kind = CardKind.Troop;
    public TroopStats troop = new TroopStats();
    public TowerStats tower = new TowerStats();
    public StructureStats wall = new StructureStats { hp = 80f, radius = 0.5f };   // each of a card's four blocks
}

[Serializable]
public class StructureStats
{
    [Min(1f)] public float hp = 1000f;
    [Min(0.1f)] public float radius = 1.5f;
}

// A structure that shoots the nearest hostile in range, one at a time.
[System.Serializable]
public class TowerStats
{
    public StructureStats structure = new StructureStats { hp = 250f, radius = 0.8f };
    [Min(0.1f)] public float range = 8f;
    [Min(0f)] public float damage = 56f;
    [Min(0.05f)] public float attackInterval = 1f;
    public AttackTiming timing = new AttackTiming { aimTime = 0.6f, windup = 0.45f, projectileSpeed = 12f };
}

// Everything one card-battle match is tuned by. Plain data: behaviour lives in code.
[CreateAssetMenu(menuName = "Card Battle/Config", fileName = "CardBattleConfig")]
public class CardBattleConfig : ScriptableObject
{
    [Tooltip("Map prefab under Resources/Maps.")]
    public string mapId = "CardBattle_1";

    [Tooltip("Fixed time of day the match is lit at.")]
    [Range(0f, 24f)] public float hour = 11f;

    [Header("Camera")]
    [Range(5f, 89f)] public float cameraPitch = 30f;
    [Tooltip("Turn about the vertical axis at the start, degrees. 0 looks straight up the map; Q/E turn from here.")]
    public float cameraYaw = -45f;
    [Range(5f, 90f)] public float cameraFov = 20f;
    public float cameraDistance = 87f;
    public float cameraMinDistance = 41f;
    public float cameraMaxDistance = 145f;
    [Tooltip("How far up-map from the player base the camera centres at the start.")]
    public float cameraLead = 6f;

    [Tooltip("Seconds a placed or produced troop stands still before it moves or attacks.")]
    [Min(0f)] public float deployTime = 0f;

    [Header("Mana")]
    public float manaCap = 10f;
    public float manaPerSecond = 1f / 3f;
    public float startMana = 2f;
    [Tooltip("The manual hand cycle: hidden from the HUD and its key while off.")]
    public bool cycleEnabled = false;
    public int cycleCost = 1;

    [Header("Deck")]
    [Min(1)] public int handSize = 4;
    [Tooltip("Up to 8 cards.")]
    public CardDef[] deck =
    {
        new CardDef { id = "melee", displayName = "Melee", manaCost = 4, troop = new TroopStats
        {
            count = 3, hp = 140f, damage = 30f, attackInterval = 1f, range = 0.9f, sight = 5f, speed = 1f,
            bodyRadius = 0.35f, priority = TargetPriority.UnitsFirst, color = new Color(0.3f, 0.6f, 1f),
        } },
        new CardDef { id = "ranged", displayName = "Ranged", manaCost = 4, troop = new TroopStats
        {
            count = 2, hp = 70f, damage = 14f, attackInterval = 1.1f, range = 4.5f, sight = 5.5f, speed = 1f,
            bodyRadius = 0.3f, priority = TargetPriority.Nearest, color = new Color(0.4f, 0.9f, 1f),
            timing = new AttackTiming { aimTime = 0.25f, windup = 0.45f, projectileSpeed = 12f },
        } },
        new CardDef { id = "guardian", displayName = "Guardian", manaCost = 7, troop = new TroopStats
        {
            count = 1, hp = 600f, damage = 60f, attackInterval = 1.5f, range = 1f, sight = 5f, speed = 1f,
            bodyRadius = 0.525f, mass = 2.5f, priority = TargetPriority.UnitsFirst, color = new Color(0.2f, 0.35f, 0.9f),
            timing = new AttackTiming { aimTime = 0.2f, windup = 0.6f },
        } },
        new CardDef { id = "mob", displayName = "Mob", manaCost = 4, troop = new TroopStats
        {
            count = 5, hp = 30f, damage = 10f, attackInterval = 0.6f, range = 0.7f, sight = 5f, speed = 1.5f,
            bodyRadius = 0.25f, priority = TargetPriority.UnitsFirst, color = new Color(0.5f, 0.75f, 1f),
            timing = new AttackTiming { aimTime = 0.1f, windup = 0.25f },
        } },
        new CardDef { id = "extractor", displayName = "Extractor", manaCost = 3, kind = CardKind.Extractor },
        new CardDef { id = "wall", displayName = "Wall", manaCost = 2, kind = CardKind.Wall },
        new CardDef { id = "tower", displayName = "Tower", manaCost = 8, kind = CardKind.Tower, tower = new TowerStats
        {
            structure = new StructureStats { hp = 200f, radius = 0.8f }, range = 7f, damage = 22f, attackInterval = 1f,
        } },
    };

    [Header("Structures")]
    public StructureStats playerBase = new StructureStats { hp = 1000f, radius = 1.6f };
    public StructureStats enemyBase = new StructureStats { hp = 1000f, radius = 1.6f };
    public StructureStats barracks = new StructureStats { hp = 300f, radius = 1.2f };
    public StructureStats storage = new StructureStats { hp = 70f, radius = 0.55f };
    public StructureStats extractor = new StructureStats { hp = 200f, radius = 0.7f };
    public TowerStats watchtower = new TowerStats();

    [Header("Enemy")]
    public float barracksInterval = 10f;
    public int barracksCap = 5;
    public TroopStats enemyOffensive = new TroopStats
    {
        hp = 110f, damage = 30f, attackInterval = 1f, range = 0.9f, sight = 5f, speed = 1f,
        priority = TargetPriority.UnitsFirst, color = new Color(1f, 0.35f, 0.25f),
        timing = new AttackTiming { aimTime = 0.15f, windup = 0.4f },
    };
    public TroopStats enemyDefender = new TroopStats
    {
        hp = 180f, damage = 35f, attackInterval = 1f, range = 0.9f, sight = 5f, speed = 1f,
        priority = TargetPriority.UnitsFirst, color = new Color(1f, 0.6f, 0.2f),
        timing = new AttackTiming { aimTime = 0.15f, windup = 0.4f },
    };
    [Tooltip("After this many raiders a barracks sends one brute.")]
    [Min(1)] public int bruteEvery = 5;
    public TroopStats enemyBrute = new TroopStats
    {
        hp = 600f, damage = 60f, attackInterval = 1.5f, range = 1f, sight = 5f, speed = 1f, bodyRadius = 0.525f,
        mass = 2.5f, priority = TargetPriority.UnitsFirst, color = new Color(0.75f, 0.15f, 0.1f),
        timing = new AttackTiming { aimTime = 0.2f, windup = 0.6f },
    };
    public TroopStats enemyRangedDefender = new TroopStats
    {
        hp = 80f, damage = 25f, attackInterval = 1.1f, range = 4.5f, sight = 5.5f, speed = 1f, bodyRadius = 0.3f,
        priority = TargetPriority.Nearest, color = new Color(1f, 0.8f, 0.3f),
        timing = new AttackTiming { aimTime = 0.25f, windup = 0.45f, projectileSpeed = 12f },
    };
    [Tooltip("Mana paid out at once when a mana storage is destroyed.")]
    public float storageMana = 5f;

    [Header("Resource nodes")]
    [Tooltip("Shared by every extractor on the deposit.")]
    public float nodeStock = 400f;
    [Tooltip("Steel / spirit stone gained per second by one extractor.")]
    public float extractPerSecond = 2f;
    [Tooltip("Extra mana per second while an extractor works a mana node.")]
    public float manaNodeBonus = 0.1f;
}
