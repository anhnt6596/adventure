using System;
using UnityEngine;

public enum CardKind { Troop, Extractor, Wall, Camp }

public enum TowerKind { Arrow, Mortar, Beam }

// Which hostile a troop goes for when several are in sight.
public enum TargetPriority { Nearest, UnitsFirst, StructuresFirst }

// The beats of one attack: how long the swing takes before the blow lands, and how fast its shot flies
// (0 = a melee blow that lands at the end of the swing).
[Serializable]
public class AttackTiming
{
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
    [Tooltip("Reach from body edge to target edge, in tiles.")]
    [Min(0f)] public float range = 0.25f;
    [Tooltip("How far it notices hostiles, in tiles. Capped by the combat index cell (4 tiles).")]
    [Range(0.25f, 4f)] public float sight = 2f;
    [Min(0f)] public float speed = 1f;
    [Min(0.05f)] public float bodyRadius = 0.28f;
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
    [Tooltip("Gold.")]
    [Min(0)] public int cost = 30;
    [Tooltip("Seconds before the card can be played again.")]
    [Min(0f)] public float cooldown = 1f;
    [Tooltip("Seconds into the match before the card can first be played.")]
    [Min(0f)] public float startCooldown = 1f;
    public CardKind kind = CardKind.Troop;
    public TroopStats troop = new TroopStats();
    public StructureStats wall = new StructureStats { hp = 80f, radius = 0.5f };   // each of a card's four blocks
    public CampStats camp = new CampStats();
}

// A building that turns out a troop of another card's kind on a timer for as long as it stands.
[Serializable]
public class CampStats
{
    public StructureStats structure = new StructureStats { hp = 250f, radius = 0.3f };
    public TroopStats troop = new TroopStats
    {
        hp = 30f, damage = 10f, attackInterval = 0.6f, range = 0.1f, sight = 2f, speed = 1.5f,
        bodyRadius = 0.1f, priority = TargetPriority.UnitsFirst, color = new Color(0.5f, 0.75f, 1f),
        timing = new AttackTiming { windup = 0.25f },
    };
    [Min(0.1f)] public float interval = 5f;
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
    [Tooltip("Arrow: one shot at one target. Mortar: a lobbed shell that bursts where it lands, hurting all " +
             "round it. Beam: a ray held on one target, hurting it the whole time.")]
    public TowerKind kind = TowerKind.Arrow;
    public StructureStats structure = new StructureStats { hp = 250f, radius = 0.4f };
    [Tooltip("In tiles.")]
    [Min(0.1f)] public float range = 4f;
    [Tooltip("Per shot; per second for a beam.")]
    [Min(0f)] public float damage = 56f;
    [Min(0.05f)] public float attackInterval = 1f;
    [Tooltip("Mortar: the burst's radius, in tiles.")]
    [Min(0f)] public float splash = 0f;
    [Tooltip("Mortar: seconds a shell is in the air, the same however far it goes.")]
    [Min(0.05f)] public float flightTime = 0.6f;
    public AttackTiming timing = new AttackTiming { windup = 0.45f, projectileSpeed = 12f };
}

// A tower the player can put up on a pedestal: tap the pedestal and pick it.
[Serializable]
public class TowerDef
{
    public string id;
    public string displayName;
    [Tooltip("Gold.")]
    [Min(0)] public int cost = 50;
    public TowerStats stats = new TowerStats();
    [Tooltip("Bought one after another on a standing tower; each replaces its range, damage and interval.")]
    public TowerUpgrade[] upgrades = new TowerUpgrade[0];
}

[Serializable]
public class TowerUpgrade
{
    [Tooltip("Gold.")]
    [Min(0)] public int cost = 50;
    [Tooltip("In tiles.")]
    [Min(0.1f)] public float range = 2.5f;
    [Tooltip("Per shot; per second for a beam.")]
    [Min(0f)] public float damage = 50f;
    [Min(0.05f)] public float attackInterval = 1f;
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
    public float cameraDistance = 50f;
    public float cameraMinDistance = 25f;
    public float cameraMaxDistance = 50f;
    [Tooltip("How far up-map from the player base the camera centres at the start.")]
    public float cameraLead = 6f;

    [Tooltip("Seconds a placed or produced troop stands still before it moves or attacks.")]
    [Min(0f)] public float deployTime = 0f;

    [Header("Gold")]
    public float startGold = 100f;
    [Tooltip("Gold for each enemy troop killed.")]
    public float killBounty = 5f;
    [Tooltip("Gold for an enemy brute killed.")]
    public float bruteBounty = 20f;

    [Header("Deck")]
    [Tooltip("Up to 8 cards.")]
    public CardDef[] deck =
    {
        new CardDef { id = "melee", displayName = "Melee", cost = 20, troop = new TroopStats
        {
            count = 2, hp = 100f, damage = 30f, attackInterval = 1f, range = 0.1f, sight = 2f, speed = 1f,
            bodyRadius = 0.14f, priority = TargetPriority.UnitsFirst, color = new Color(0.3f, 0.6f, 1f),
        } },
        new CardDef { id = "ranged", displayName = "Ranged", cost = 20, troop = new TroopStats
        {
            count = 2, hp = 50f, damage = 20f, attackInterval = 1.1f, range = 1.5f, sight = 2.5f, speed = 1f,
            bodyRadius = 0.12f, priority = TargetPriority.Nearest, color = new Color(0.4f, 0.9f, 1f),
            timing = new AttackTiming { windup = 0.45f, projectileSpeed = 12f },
        } },
        new CardDef { id = "guardian", displayName = "Guardian", cost = 50, troop = new TroopStats
        {
            count = 1, hp = 450f, damage = 50f, attackInterval = 1.5f, range = 0.125f, sight = 2f, speed = 1f,
            bodyRadius = 0.2f, mass = 2.5f, priority = TargetPriority.UnitsFirst, color = new Color(0.2f, 0.35f, 0.9f),
            timing = new AttackTiming { windup = 0.6f },
        } },
        new CardDef { id = "extractor", displayName = "Extractor", cost = 30, kind = CardKind.Extractor,
            cooldown = 5f, startCooldown = 0f },
        new CardDef { id = "wall", displayName = "Wall", cost = 20, kind = CardKind.Wall },
        new CardDef { id = "mobcamp", displayName = "Mob Camp", cost = 50, kind = CardKind.Camp },
    };

    [Header("Towers")]
    public TowerDef[] towers =
    {
        new TowerDef { id = "arrow", displayName = "Arrow", cost = 50, stats = new TowerStats
        {
            kind = TowerKind.Arrow, structure = new StructureStats { hp = 200f, radius = 0.4f },
            range = 2.5f, damage = 35f, attackInterval = 1f,
        }, upgrades = new[]
        {
            new TowerUpgrade { cost = 40, range = 2.75f, damage = 50f, attackInterval = 0.9f },
            new TowerUpgrade { cost = 70, range = 3f, damage = 70f, attackInterval = 0.8f },
        } },
        new TowerDef { id = "mortar", displayName = "Mortar", cost = 80, stats = new TowerStats
        {
            kind = TowerKind.Mortar, structure = new StructureStats { hp = 200f, radius = 0.4f },
            range = 3f, damage = 40f, attackInterval = 2.5f, splash = 0.75f, flightTime = 0.6f,
            timing = new AttackTiming { windup = 0.3f },
        }, upgrades = new[]
        {
            new TowerUpgrade { cost = 60, range = 3.25f, damage = 60f, attackInterval = 2.3f },
            new TowerUpgrade { cost = 100, range = 3.5f, damage = 85f, attackInterval = 2.1f },
        } },
        new TowerDef { id = "beam", displayName = "Laser", cost = 70, stats = new TowerStats
        {
            kind = TowerKind.Beam, structure = new StructureStats { hp = 200f, radius = 0.4f },
            range = 2f, damage = 30f,
        }, upgrades = new[]
        {
            new TowerUpgrade { cost = 50, range = 2.25f, damage = 45f },
            new TowerUpgrade { cost = 90, range = 2.5f, damage = 65f },
        } },
    };

    [Tooltip("A fallen tower leaves a ruin on its pedestal; rebuilding it as it was costs this share of all the gold " +
             "put into it, build and upgrades.")]
    [Range(0f, 1f)] public float repairShare = 0.1f;

    [Header("Structures")]
    public StructureStats playerBase = new StructureStats { hp = 1000f, radius = 1f };
    public StructureStats enemyBase = new StructureStats { hp = 1000f, radius = 1.6f };
    public StructureStats barracks = new StructureStats { hp = 300f, radius = 1.2f };
    public StructureStats extractor = new StructureStats { hp = 200f, radius = 0.7f };

    [Header("Enemy waves")]
    [Tooltip("Seconds into the match of the first wave.")]
    [Min(0f)] public float firstWaveAt = 0f;
    [Tooltip("Waves in a round; the last of them is the big one.")]
    [Min(2)] public int wavesPerRound = 3;
    [Tooltip("Seconds between waves.")]
    [Min(1f)] public float waveInterval = 10f;
    [Tooltip("Raiders in the opening wave of the first round, all bridges together.")]
    [Min(1)] public int waveStartSize = 1;
    [Tooltip("Raiders added to a round's opening wave with each round.")]
    [Min(0)] public int waveGrowth = 1;
    [Tooltip("Most raiders in one wave, all barracks together.")]
    [Min(1)] public int waveMaxSize = 8;
    [Tooltip("The round from which the other bridges join in, a troop a wave each.")]
    [Min(1)] public int secondBridgeFromRound = 3;
    [Tooltip("The round from which every wave is split evenly between the bridges.")]
    [Min(1)] public int bothBridgesFromRound = 4;
    [Tooltip("The first round whose big wave a brute leads.")]
    [Min(1)] public int bruteFromRound = 2;
    [Tooltip("Every this many troops a barracks lets out, one is an archer (the archer card); 0 for none.")]
    [Min(0)] public int archerEvery = 3;

    [Header("Enemy")]
    // The enemy fields the same units as the player: each is a deck card's stats, by card id, so a card's numbers
    // are the same on both sides.
    public string raiderCard = "melee";
    public string bruteCard = "guardian";
    public string defenderCard = "melee";
    public string archerCard = "ranged";
    [Tooltip("The enemy's towers, by tower id.")]
    public string enemyTower = "arrow";

    [Header("Resource nodes")]
    [Tooltip("Shared by every extractor on the deposit.")]
    public float nodeStock = 400f;
    [Tooltip("Steel / spirit stone gained per second by one extractor.")]
    public float extractPerSecond = 2f;
    [Tooltip("Gold per second from each extractor on a gold deposit.")]
    public float goldPerExtractor = 0.5f;
}
