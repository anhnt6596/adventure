using System;
using UnityEngine;

// Guard: never in the deck or the hand; picked apart, into the base's guard slots, each one there manning a post of
// the keep for the whole match.
public enum CardKind { Troop, Mine, Tower, Camp, Roller, Guard }

public enum TowerKind { Arrow, Mortar, Gatling }

public enum CardRarity { Common, Rare, Epic, Legendary }

// Which hostile a troop goes for when several are in sight. UnitsFirst takes the nearest, building or troop, as
// Nearest does.
public enum TargetPriority { Nearest, UnitsFirst, StructuresFirst }

// What a troop looks like. Capsule is the placeholder every troop falls back to.
public enum TroopFigure { Capsule, StickCat, BoneDog, ThrowingDog, CrossbowDog, PlainDog, FishCat, GuardDog, FatCat, Puppy, BombCat, FlyingCat, CrossbowCat }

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
    [Tooltip("How this card's troops look on the player's side.")]
    public TroopFigure playerFigure = TroopFigure.Capsule;
    [Tooltip("How this card's troops look when the enemy fields them.")]
    public TroopFigure enemyFigure = TroopFigure.Capsule;
    [Tooltip("Flies: drawn up in the air, and out of reach of melee blows and of splash towers' shells.")]
    public bool flying;
    [Tooltip("Damage it does, a moment after it dies, to every hostile within deathBlastRadius; 0 for none.")]
    [Min(0f)] public float deathBlast = 0f;
    [Tooltip("In tiles.")]
    [Min(0f)] public float deathBlastRadius = 1f;
    [Tooltip("A melee blow that lands hard enough to hurt every hostile on the ground within this many tiles of " +
             "where it lands, the one it was aimed at included: in full over the inner half, falling off to half " +
             "at the rim. 0 for one target only.")]
    [Min(0f)] public float splash = 0f;

    // A copy with health and damage scaled, for a card raised above level 1.
    public TroopStats Scaled(float factor)
    {
        var copy = (TroopStats)MemberwiseClone();
        copy.hp *= factor;
        copy.damage *= factor;
        return copy;
    }
}

[Serializable]
public class CardDef
{
    public string id;
    public string displayName;
    [Tooltip("Gold.")]
    [Min(0)] public int cost = 3;
    [Tooltip("Seconds before the card can be played again.")]
    [Min(0f)] public float cooldown = 1f;
    public CardKind kind = CardKind.Troop;
    [Tooltip("How rare the card is: which chest rolls can give it, and its frame's colour in the menus.")]
    public CardRarity rarity = CardRarity.Common;
    [Tooltip("Tower card: the tower it puts up, on a pedestal or the brick. " +
             "Guard card: the tower stats of the sentry it puts on a post of the keep.")]
    public string tower;
    public TroopStats troop = new TroopStats();
    public CampStats camp = new CampStats();
    public RollerStats roller = new RollerStats();
}

// A spiked roller let loose from the base: a wide drum that bounces down the road and over the bridge to its far
// end, hurting each hostile it runs over, once.
[Serializable]
public class RollerStats
{
    [Min(0f)] public float damage = 60f;
    [Tooltip("Tiles per second.")]
    [Min(0.1f)] public float speed = 2f;
    [Tooltip("How wide the drum is across its path, in tiles: the strip it hurts.")]
    [Min(0.1f)] public float width = 2f;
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
        timing = new AttackTiming { windup = 0.25f }, playerFigure = TroopFigure.Puppy,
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
             "round it. Gatling: rounds fired fast and straight, each hurting the first hostile it touches.")]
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

// A tower, put up on a pedestal by its card.
[Serializable]
public class TowerDef
{
    public string id;
    public string displayName;
    public TowerStats stats = new TowerStats();
}

// One level of a stage: what the player has to fight with and how the enemy comes at them.
public enum LevelMode { Siege, Defend }

[Serializable]
public class LevelDef
{
    public string name;
    [Tooltip("Map prefab under Resources/Maps; empty for the config's map.")]
    public string mapId;
    [Tooltip("Whether the guards on the enemy base's towers fight.")]
    public bool enemyBaseGuards = true;
    [Tooltip("A card given the first time this level is won, by id: owned from then on and put straight into the " +
             "deck. Empty for none.")]
    public string unlockCard;
    [Tooltip("A chest given the first time this level is won, by chest id: stored on the home screen until opened. " +
             "Empty for none.")]
    public string rewardChest;
    [Tooltip("Siege: won by bringing the enemy base down. Defend: won by outlasting the listed waves, every enemy " +
             "of them dead, or still by bringing the enemy base down.")]
    public LevelMode mode;
    [Tooltip("The enemy base's health in this level; 0 or less for the config's.")]
    public float enemyBaseHp;
    [Tooltip("Gold chests laid on the bridge at the start; below 0 for the config's Chest Count.")]
    public int chests = -1;
    [Tooltip("Gold in each of those chests; below 0 for the config's Chest Gold.")]
    public int chestGold = -1;
    [Tooltip("Where along the bridge one chest lies, from the player's end (0) to the enemy's (1); below 0 to " +
             "spread them over the deck, each in the middle of its own stretch.")]
    public float chestSpot = -1f;
    [Tooltip("The level's own script, by class name (an ILevelScript), run when the level starts; empty for none.")]
    public string script;
    public WaveSettings waves = new WaveSettings();
}

// How the enemy sends its troops in one level: waves in rounds, each round a few light waves building up to a big
// one, and every so often a troop of a special kind in among the raiders.
[Serializable]
public class WaveSettings
{
    [Tooltip("When set, the waves are exactly these, each at its own time, and then no more; the timing and " +
             "rounds below are not used.")]
    public ScriptedWave[] list = new ScriptedWave[0];
    [Tooltip("Once the list is spent, these beats come in turn and over again for as long as the match lasts, each " +
             "its After seconds behind the one before (the first behind the list's last wave); empty for none, and " +
             "the attack is over after the list.")]
    public SpawnGroup[] loop = new SpawnGroup[0];
    [Tooltip("Small groups that keep coming between the list's waves, every Trickle Every seconds from Trickle " +
             "From until the list is spent; empty for none.")]
    public SpawnGroup[] trickle = new SpawnGroup[0];
    [Min(0f)] public float trickleFrom = 5f;
    [Min(1f)] public float trickleEvery = 8f;
    [Tooltip("Seconds before a big wave that the trickle stops: a lull, then it comes.")]
    [Min(0f)] public float quietBeforeBig = 4f;
    [Tooltip("Seconds into the match of the first wave.")]
    [Min(0f)] public float firstWaveAt = 0f;
    [Tooltip("Waves in a round; the last of them is the big one.")]
    [Min(2)] public int wavesPerRound = 3;
    [Tooltip("Seconds between waves.")]
    [Min(1f)] public float waveInterval = 16f;
    [Tooltip("Raiders in the opening wave of the first round.")]
    [Min(1)] public int waveStartSize = 1;
    [Tooltip("Raiders added to a round's opening wave with each round.")]
    [Min(0)] public int waveGrowth = 1;
    [Tooltip("Most raiders in one wave.")]
    [Min(1)] public int waveMaxSize = 5;
    [Tooltip("The round from which the other bridges join in, a troop a wave each (maps with several).")]
    [Min(1)] public int secondBridgeFromRound = 3;
    [Tooltip("The round from which every wave is split evenly between the bridges (maps with several).")]
    [Min(1)] public int bothBridgesFromRound = 4;
    [Tooltip("The first round whose big wave a brute leads; 0 for none.")]
    [Min(0)] public int bruteFromRound = 3;
    [Tooltip("Every this many troops let out, one is an archer; 0 for none.")]
    [Min(0)] public int archerEvery = 3;
    [Tooltip("Every this many troops let out, one is a bomber; 0 for none. Before the flyer and the archer.")]
    [Min(0)] public int bomberEvery = 5;
    [Tooltip("Every this many troops let out, one is a flyer; 0 for none. Before the archer.")]
    [Min(0)] public int flyerEvery = 4;
}

// One wave of a level's own list: when it comes, and the groups it comes in.
[Serializable]
public struct ScriptedWave
{
    [Tooltip("Seconds into the match.")]
    [Min(0f)] public float at;
    [Tooltip("A huge wave: flagged on the progress bar, and the trickle falls quiet before it.")]
    public bool big;
    public SpawnGroup[] groups;
}

// Troops of a wave that come out together, side by side in a row, so long after the wave begins.
[Serializable]
public struct SpawnGroup
{
    [Tooltip("Seconds after the wave begins; in the loop, after the beat before.")]
    [Min(0f)] public float after;
    [Min(0)] public int raiders;
    [Min(0)] public int brutes;
    [Min(0)] public int flyers;
}

// The shards each level up costs a card of one rarity.
[Serializable]
public struct RarityLevels
{
    public CardRarity rarity;
    public int[] shards;
}

// One rarity a chest can give, and the chance of it.
[Serializable]
public struct RarityChance
{
    public CardRarity rarity;
    [Range(0f, 1f)] public float chance;
}

// A chest in the shop: free to open once every so many hours, or for gems meanwhile; it gives so many cards, each a
// shard of a card of a rarity rolled from its chances.
[Serializable]
public class ChestDef
{
    public string id;
    public string displayName;
    public Color color = new Color(0.6f, 0.4f, 0.2f);
    [Tooltip("Hours between free openings.")]
    [Min(0f)] public float freeEveryHours = 4f;
    [Tooltip("Gems to open it while it is not free; the free timer runs on regardless.")]
    [Min(0)] public int gemPrice = 10;
    [Tooltip("Cards it gives, each one shard of a random card.")]
    [Min(1)] public int cards = 2;
    [Tooltip("The rarities it can give, with their chances; a rarity with no card falls back to Common.")]
    public RarityChance[] rarities = new RarityChance[0];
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
    public float cameraDistance = 30f;
    public float cameraMinDistance = 15f;
    public float cameraMaxDistance = 30f;
    [Tooltip("How far up-map from the player base the camera centres at the start.")]
    public float cameraLead = 6f;

    [Tooltip("Seconds a placed or produced troop stands still before it moves or attacks.")]
    [Min(0f)] public float deployTime = 0f;

    [Header("Gold")]
    public float startGold = 20f;
    [Tooltip("A gold mine makes this much gold every Mine Gold Interval seconds.")]
    [Min(1)] public int mineGold = 1;
    [Min(0.1f)] public float mineGoldInterval = 1f;

    [Header("Collection")]
    [Tooltip("Cards a new player owns, at level 1, and starts with in the deck.")]
    public string[] starterCards = { "melee" };
    [Tooltip("Most cards a deck holds.")]
    [Min(1)] public int deckSize = 8;
    [Tooltip("Card shards to raise a card from each level to the next, by rarity; a rarity left out goes by " +
             "Common's. A card's top level is one more than its rarity's entries.")]
    public RarityLevels[] levelShards = new RarityLevels[0];
    [Tooltip("Coins to raise a card from each level to the next, alongside the shards.")]
    public int[] levelCoins = new int[0];
    [Tooltip("Health and damage a card's troops, walls and wheels gain per level above 1, as a share of the base.")]
    [Min(0f)] public float levelBoost = 0.1f;
    [Tooltip("Dog Coin, the permanent currency, for winning a level again.")]
    public int winDogCoins = 100;
    [Tooltip("Dog Coin for winning a level the first time.")]
    public int firstWinDogCoins = 500;
    [Tooltip("Dog Coin for losing.")]
    public int lossDogCoins = 0;
    [Tooltip("Card shards handed out after a win, each to a card drawn at random from the whole deck list.")]
    public int winShards = 8;
    [Tooltip("What the shop holds, in the order it shows them.")]
    public ChestDef[] chests = new ChestDef[0];
    [Tooltip("A card not had yet is unlocked with this many of its shards...")]
    [Min(1)] public int unlockShards = 10;
    [Tooltip("...and this much Dog Coin.")]
    [Min(0)] public int unlockCoins = 100;
    public int lossShards = 3;

    [Header("Deck")]
    [Tooltip("Up to 10 cards on the bar.")]
    public CardDef[] deck = new CardDef[0];

    [Header("Towers")]
    public TowerDef[] towers = new TowerDef[0];

    [Header("Structures")]
    public StructureStats playerBase = new StructureStats { hp = 500f, radius = 1.6f };   // just clear of the walls the model draws
    public StructureStats enemyBase = new StructureStats { hp = 1000f, radius = 1.6f };
    public StructureStats mine = new StructureStats { hp = 200f, radius = 0.7f };
    [Tooltip("The gold chests laid on the bridge at the start: the enemy leaves them, the player's troops break them " +
             "open when nothing else is in sight, and towers never shoot them.")]
    public StructureStats goldChest = new StructureStats { hp = 80f, radius = 0.25f };
    [Min(0)] public int chestGold = 25;
    [Tooltip("How many chests are laid at the start, spread along the bridge.")]
    [Min(0)] public int chestCount = 2;

    [Header("Levels")]
    [Tooltip("Levels in a stage. This map is one stage: its levels are played in order, each won unlocking the next.")]
    [Min(1)] public int stageSize = 10;
    public LevelDef[] levels = new LevelDef[0];

    [Header("Enemy")]
    // The enemy fields the same units as the player: each is a deck card's stats, by card id, so a card's numbers
    // are the same on both sides.
    public string raiderCard = "melee";
    public string bruteCard = "guardian";
    public string archerCard = "ranged";
    [Tooltip("The enemy's own: no card fields it. Goes off when it dies.")]
    public TroopStats bomber = new TroopStats();
    [Tooltip("The enemy's own: a flying cat that throws fish bones. Only shots and the arrow and gatling towers reach it.")]
    public TroopStats flyer = new TroopStats();
    [Tooltip("The enemy's towers, by tower id.")]
    public string enemyTower = "arrow";
    [Tooltip("How the enemy's base fights back, by tower id: the cats in the fort. The keep's dogs come from the " +
             "player's guard cards.")]
    public string baseGuard = "keeper";
}
