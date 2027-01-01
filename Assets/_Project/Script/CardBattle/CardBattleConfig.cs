using System;
using UnityEngine;

// Guard: never played, like a passive card; it sits in the deck (two at most, one to each post of the keep) and mans
// a post of the keep for the whole match.
// Passive: never played; it sits in the deck and does its part from the start of the match.
// Fishing: never in battle; it fishes near the home island, filling a bucket the player empties (the card's fishing stats).
// DragonPalm: the Guild Master's skill, a dragon flown from the ship to any spot (the card's artillery stats).
// IceRain: Lady Frost's skill, her umbrella flown over the lane, freezing whoever its rain touches (the card's frost stats).
// Wheel: never in battle; it is the lucky wheel on the home island, open once the card is had.
// Hounds: the Chieftain's skill, a pack of troops called up on the ship's deck (the card's troop stats, three at most).
public enum CardKind { Troop, Mine, Camp = 3, Roller, Passive = 6, Shooter, Wind, Barrier, Artillery, Admiral, Fishing, DragonPalm, IceRain, Hounds, Haggler, Wheel }

// The lists the player sees the cards in: those who lead, those who go into battle, those who work at home.
public enum CardGroup { Admiral, FrontLine, HomeFront }

public enum TowerKind { Arrow, Mortar, Gatling }

// What a troop looks like. Capsule is the placeholder every troop falls back to.
public enum TroopFigure { Capsule, StickCat, BoneDog, ThrowingDog, CrossbowDog, PlainDog, GuardDog = 7, FatCat, Puppy, BombCat, FlyingCat, CrossbowCat, BombDog, AnnouncerDog, PeaDog, ArmoredCat, ArmoredFatCat, WizardDog, WizardCat = 21, FlyingWizardCat, PersianCat, MonkCat = 25, ZitherCat, NinjaCat = 28, SamuraiCat, RecklessCat, HeraldDog, Hound, SleeperDog, LadyDog, JellyDog, JellyPup, SwordDog, ChefDog, MedicDog, BalloonCat, SiameseCat, BlackCat, StrawDoll, Beaver, Frog, ReaperDog, ShieldSteelCat, DaggerDog, PegDog = 50, MortarDog, SnackDog, HagglerDog, MunCat, AdmiralBang, ShieldWoodCat, BarrelDog }

// The beats of one attack: how long the swing takes before the blow lands, and how fast its shot flies
// (0 = a melee blow that lands at the end of the swing).
[Serializable]
public class AttackTiming
{
    [Min(0f)] public float windup = 0.4f;
    [Min(0f)] public float projectileSpeed = 0f;
}

// What a troop is, which sets how it fills with mana (CardBattleConfig.mana).
public enum TroopClass { Fighter, Tank, Shooter, Mage }

// Whether a battle is fought by day or at night.
public enum BattleHour { Day, Night, Always }

// The mana a class of troop gains from each blow of its own that lands, and from losing health: perLife for all of it, and
// for less its share, in one blow or in many.
[Serializable]
public struct ManaRate
{
    public TroopClass troop;
    [Min(0f)] public float perHit;
    [Min(0f)] public float perLife;
}

// What a troop's skill is. HeavyBlow: its next blow, much heavier, on all it falls across. Feast: a flurry of blows on whoever is before it, food
// flying out round about that heals the first hurt friend it hits, or who comes to where it lies; it eats too.
// Growth: as soon as its mana is full, it is bigger for the rest of the battle, with more health and harder blows. Pierce: one great throw, long in the drawing, through whoever it is aimed at and all those
// behind. Bounce: its next throw, harder, that leaps on from whoever it hits onto the heads of others beside them, or onto
// the bare ground. SlipAway: with its mana full, the next blow it takes hardly hurts: it is standing by whoever struck it,
// with a doll left in its place for its foes to go on at. Swallow: a great lash of the tongue; whoever has little life left
// after it is swallowed. Whirl: round and round, each cut hurting every foe round about. Stomp: a leap, and down with all its
// weight, hurting every foe round about, the near ones most. Meal: as soon as its mana is full, foes near or not, it stands and eats, gets much of its health back bite by bite, and its next blow is a critical one. Feast, Growth, Pierce, Swallow, Whirl, Stomp and Meal take a figure with that move, Bounce one that throws what it holds. Bulwark: for a while it neither leaves its
// spot nor strikes, behind a see-through wall as wide as several of it, which cuts the blows of foes beyond it on all of its side behind.
// HalfMoon: one sweep from side to side, hurting every foe in the half circle before it; takes a figure with that move.
// DragonPalm: the Guild Master's on his feet: as soon as its mana is full, wherever his foes are, the same palm he casts from his chair (the card's artillery).
// PierceShot: its next shot, harder and trailing far behind it, through whoever it hits and on, less to each than to the one before; it may be a critical one. Takes a figure with a crossbow.
// Rift: its next blow brought down into the ground, which splits straight ahead as far as Reach: every foe on the split is struck, as the
// Guild Master's ordinary blow strikes all in its way; the look of the split is the figure's (BlockFigure.Gale).
// FireBomb: its next shell bursts as ever and leaves the ground burning (Blaze) Reach squares round for Seconds: every troop of the
// other side on it loses Damage times its attack a second; neither flyers nor buildings burn. Takes a troop that lobs shells.
public enum SkillKind { HeavyBlow, Feast, Growth, Pierce, Bounce, SlipAway, Swallow, Whirl, Bulwark, Stomp, Meal, HalfMoon, DragonPalm, PierceShot, Rift, FireBomb }

// A troop's skill, used by itself once its mana is full, with a foe in reach.
[Serializable]
public class TroopSkill
{
    public SkillKind kind;
    [Tooltip("The mana it takes; 0 for no skill, and then no mana either.")]
    [Min(0f)] public float mana;
    [Tooltip("The mana it comes into the battle with.")]
    [Min(0f)] public float startMana;
    [Tooltip("The mana it gains from losing all its health, in place of its class's; 0 for its class's.")]
    [Min(0f)] public float manaPerLife;
    [Tooltip("The color it opens at, for one that opens later than the rest (Skill Grade): 2 blue, 3 purple, 4 orange. 0 for with the rest.")]
    [Range(0, 4)] public int grade;
    [Tooltip("Times its ordinary blow's damage: the heavy blow's, each blow's of the flurry, each cut's of the whirl, the stomp's, its blows' while it is grown, or the great throw's to each it goes through.")]
    [Min(0f)] public float damage = 2.5f;
    [Tooltip("Heavy blow and Bounce: seconds from the arm going up, over the pause at the top, to the blow landing.")]
    [Min(0.1f)] public float windup = 0.9f;
    [Tooltip("Feast: bites of food thrown.")]
    [Min(0)] public int food = 5;
    [Tooltip("Feast: how far the food is thrown, in tiles. Pierce, PierceShot: how far it flies. Bounce: how far off the next one may stand; 0: anywhere. SlipAway: how far it may get. Whirl, Stomp: how far it hurts, from its body. Bulwark: how far its wall goes to each side. HalfMoon: how far it hurts, from its middle.")]
    [Min(0f)] public float reach = 1.5f;
    [Tooltip("Feast: health a bite gives back, in times its ordinary blow's damage.")]
    [Min(0f)] public float heal = 2f;
    [Tooltip("Feast: health it gives itself back over the whole of it, in the same.")]
    [Min(0f)] public float selfHeal = 3f;
    [Tooltip("Growth: times its full health; what it gains is given to it at once.")]
    [Min(1f)] public float health = 1.5f;
    [Tooltip("Bulwark: seconds it lasts.")]
    [Min(0f)] public float seconds = 6f;
    [Tooltip("Bulwark: the share of a blow it keeps off.")]
    [Range(0f, 1f)] public float block = 0.5f;
    [Tooltip("Bounce: how many more it leaps on to at most.")]
    [Min(0)] public int bounces = 2;
    [Tooltip("Bounce: what it does to each of those, in times what it did to the one before.")]
    [Min(0f)] public float bounceDamage = 1f;
    [Tooltip("SlipAway: the creature (its id in Troops) that stands for it where it was.")]
    public string doll;
    [Tooltip("SlipAway: that one's health, as a share of its own full health.")]
    [Range(0f, 1f)] public float dollHealth = 0.1f;
    [Tooltip("Swallow: a troop left with less than this share of its full health is swallowed.")]
    [Range(0f, 1f)] public float swallow = 0.2f;
    [Tooltip("Swallow: health it gets back for finishing its foe, as a share of its own full health.")]
    [Range(0f, 1f)] public float swallowHeal = 0.2f;
    [Tooltip("Meal: health it gets back over the whole of it, as a share of its own full health.")]
    [Range(0f, 1f)] public float mealHeal = 0.4f;
    [Tooltip("PierceShot: the share of its damage it loses with each it goes through.")]
    [Range(0f, 1f)] public float pierceLoss;
    [Tooltip("PierceShot: the most it loses in all.")]
    [Range(0f, 1f)] public float pierceLossMost = 1f;

    [Header("Better from a later color on")]
    [Tooltip("The color all of these open at: 2 blue, 3 purple, 4 orange.")]
    [Range(0, 4)] public int betterGrade = 2;
    [Tooltip("Bounce: how many more it leaps on to, on top of its Bounces.")]
    [Min(0)] public int moreBounces;
    [Tooltip("Feast: bites of food thrown, on top of its Food.")]
    [Min(0)] public int moreFood;
    [Tooltip("Feast: health a bite gives back on top of its Heal, as a share of what whoever eats it has lost.")]
    [Range(0f, 1f)] public float healLost;
    [Tooltip("Meal: the share of every blow it is spared while it eats.")]
    [Range(0f, 1f)] public float mealGuard;
    [Tooltip("Growth: armor on top of its own while it is grown.")]
    [Min(0f)] public float grownArmor;
    [Tooltip("Growth: magic resistance on top of its own while it is grown.")]
    [Min(0f)] public float grownMagicResist;

    // What it is at a color, its better part closed until its own.
    public TroopSkill At(int color)
    {
        if (color >= betterGrade || moreBounces == 0 && moreFood == 0 && healLost == 0f && mealGuard == 0f && grownArmor == 0f && grownMagicResist == 0f) return this;
        var copy = (TroopSkill)MemberwiseClone();
        copy.moreBounces = copy.moreFood = 0;
        copy.healLost = copy.mealGuard = copy.grownArmor = copy.grownMagicResist = 0f;
        return copy;
    }
}

[Serializable]
public class TroopStats
{
    public TroopClass troopClass = TroopClass.Fighter;
    [Tooltip("A creature's own skill. A card's troops get theirs from the card instead (Troop Skill).")]
    public TroopSkill skill = new TroopSkill();
    [Min(1)] public int count = 1;
    [Min(1f)] public float hp = 100f;
    [Tooltip("Cuts physical blows: 100 halves them, 200 leaves a third.")]
    [Min(0f)] public float armor = 0f;
    [Tooltip("Cuts magic blows, as armor does physical ones.")]
    [Min(0f)] public float magicResist = 0f;
    [Tooltip("Passive: armor on top of its own.")]
    [Min(0f)] public float passiveArmor;
    [Min(0f)] public float damage = 10f;
    [Tooltip("Which defence its blows, and its death blast, are cut by.")]
    public DamageKind damageKind = DamageKind.Physical;
    [Tooltip("Blows a second.")]
    [Min(0.05f)] public float attackSpeed = 1f;
    [Tooltip("How far it strikes, in squares of the board, from the middle of its own to the middle of its foe's, rounded to the nearest whole one. 1 for hand to hand: the eight round it.")]
    [Min(1f)] public float range = 1f;
    [Tooltip("Hand to hand: the room left between the two bodies as it strikes, in metres.")]
    [Min(0f)] public float strikeGap = 0.2f;
    [Tooltip("How far it notices hostiles, in tiles. Not in a formation battle: there it sees the whole field.")]
    [Range(0.25f, 4f)] public float sight = 2f;
    [Min(0f)] public float speed = 1f;
    [Min(0.05f)] public float bodyRadius = 0.28f;
    [Tooltip("How well it stands against the wind. Troops do not push each other.")]
    [Min(0f)] public float mass = 1f;
    public Color color = Color.white;
    public AttackTiming timing = new AttackTiming();
    [Tooltip("What it throws flies on this far, in tiles, through all in its way, and it must fetch it back before it can attack again. 0 for an ordinary throw. Takes a figure with such a thing.")]
    [Min(0f)] public float throwLength;
    [Tooltip("Its blow is a wind that goes straight ahead this far from its middle, in tiles, whoever it was aimed at. 0 for an ordinary blow. Takes a figure with such a wind, and a projectile speed.")]
    [Min(0f)] public float gale;
    [Tooltip("That wind goes on through all it meets; off, the first stops it.")]
    public bool galeThrough;
    [Tooltip("A boss or an admiral: its health bar is bigger.")]
    public bool chief;
    [Tooltip("How this card's troops look on the player's side.")]
    public TroopFigure playerFigure = TroopFigure.Capsule;
    [Tooltip("How this card's troops look when the enemy fields them.")]
    public TroopFigure enemyFigure = TroopFigure.Capsule;
    [Tooltip("Seconds of fighting it stays for, then it is gone in a puff of smoke; 0 for as long as it lives.")]
    [Min(0f)] public float life;
    [Tooltip("Flies: drawn up in the air, and out of reach of melee blows and of splash towers' shells.")]
    public bool flying;
    [Tooltip("Damage it does, a moment after it dies, to every hostile within deathBlastRadius; 0 for none.")]
    [Min(0f)] public float deathBlast = 0f;
    [Tooltip("In tiles.")]
    [Min(0f)] public float deathBlastRadius = 1f;
    [Tooltip("The creature (its id in Troops) it leaves when it dies; empty for none. A card's go at the card's strength.")]
    public string leaves;
    [Tooltip("How many of them.")]
    [Min(1)] public int leavesCount = 2;
    // More mana from every blow landed or taken, as a share: its card's gear's.
    [NonSerialized] public float manaUp;
    // More mana it comes into the battle with: its admirals'.
    [NonSerialized] public float startManaUp;
    // Those creatures' numbers when they are not the creature's own: a card's, raised with it.
    [NonSerialized] public TroopStats young;
    [Tooltip("A melee blow that lands hard enough to hurt every hostile on the ground within this many tiles of " +
             "where it lands, the one it was aimed at included: in full over the inner half, falling off to half " +
             "at the rim. For one that shoots: it lobs a shell at the spot its target will be at, which hurts all within this many tiles. " +
             "0 for one target only.")]
    [Min(0f)] public float splash = 0f;
    [Tooltip("With a foe this near, in tiles from body to body, it cowers and does nothing else. 0 for one that is not afraid.")]
    [Min(0f)] public float cowers = 0f;
    [Tooltip("A melee blow that mows: it hurts every hostile on the ground before it, within this many tiles of its body. " +
             "0 for one target only.")]
    [Min(0f)] public float sweep = 0f;
    [Tooltip("Its splash and its death blast reach up to what is in the air (flyers) as well as the ground.")]
    public bool hitsAir;
    [Tooltip("Passive: how often an ordinary blow is a critical one.")]
    [Range(0f, 1f)] public float critChance;
    [Tooltip("Times its ordinary blow's damage a critical one does.")]
    [Min(1f)] public float critDamage = 1.5f;
    [Tooltip("Passive: the worse it is hurt, the faster it strikes: by this share more with no health left, half that at half.")]
    [Min(0f)] public float frenzy;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int frenzyGrade = 2;
    [Tooltip("Passive: strikes faster by this share in a battle at its hour.")]
    [Min(0f)] public float hourSpeed;
    [Tooltip("Passive: strikes harder by this share in a battle at its hour, its skill too.")]
    [Min(0f)] public float hourDamage;
    [Tooltip("That hour. Rain and snow are by day, unless the scene is one at night (Battle Lights). Always: in every battle.")]
    public BattleHour hour;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int hourGrade = 2;
    [Tooltip("Passive: the worse whoever it strikes is hurt, the harder the blow: by this share more with no health left, half that at half.")]
    [Min(0f)] public float cruelty;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int crueltyGrade = 3;
    [Tooltip("Passive: brought down, it gets up again, once, with this share of its full health; 0 for one that stays down.")]
    [Range(0f, 1f)] public float revive;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int reviveGrade = 3;
    [Tooltip("Armor a shell it hides in gives it (a barrel). Down to Shell Left of its health the shell breaks: the blow that gets it there " +
             "takes it no lower, whoever was after it loses it, and that armor is gone until the round ends, whatever it heals. 0 for none.")]
    [Min(0f)] public float shell;
    [Range(0f, 1f)] public float shellLeft = 0.25f;
    [Tooltip("Passive: armor and magic resist both, more while its shell holds.")]
    [Min(0f)] public float shellGuard;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int shellGuardGrade = 2;
    [Tooltip("Passive: whoever its blows land on is poisoned for Poison Seconds, each second losing this share of its full health; " +
             "poisoned again, only its seconds start over. 0 for none.")]
    [Range(0f, 1f)] public float poison;
    [Min(0f)] public float poisonSeconds = 3f;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int poisonGrade = 1;
    [Tooltip("Passive: its shells burst this share wider, and the ground they set burning with them (Fire Bomb). 0 for none.")]
    [Min(0f)] public float wideBlast;
    [Tooltip("The color that passive opens at.")]
    [Range(0, 4)] public int wideBlastGrade = 2;
    [Tooltip("Times its damage it does to buildings.")]
    [Min(0f)] public float structureDamage = 1f;

    public TroopStats Copy() => (TroopStats)MemberwiseClone();

    // A copy with neither its skill nor its passive (what it leaves when it dies, its critical blows and the like): one of too low a color.
    public TroopStats Unskilled()
    {
        var copy = Copy();
        copy.skill = new TroopSkill();
        copy.leaves = null;
        copy.critChance = copy.passiveArmor = copy.frenzy = copy.hourSpeed = copy.hourDamage = copy.cruelty = copy.revive = copy.poison = copy.shellGuard = copy.wideBlast = 0f;
        return copy;
    }

    // What of its skill and passive that color opens, usual being the one most open at: itself when all of it is.
    public TroopStats Opened(int color, int usual)
    {
        if (color < usual) return Unskilled();
        bool skilled = color >= skill.grade, frenzied = color >= frenzyGrade, timely = color >= hourGrade, rises = color >= reviveGrade, cruel = color >= crueltyGrade, venomous = color >= poisonGrade, guarded = color >= shellGuardGrade, wide = color >= wideBlastGrade;
        var at = skilled ? skill.At(color) : new TroopSkill();
        if (at == skill && (frenzied || frenzy == 0f) && (timely || hourSpeed == 0f && hourDamage == 0f) && (cruel || cruelty == 0f) && (rises || revive == 0f) && (venomous || poison == 0f) && (guarded || shellGuard == 0f) && (wide || wideBlast == 0f)) return this;
        var copy = Copy();
        copy.skill = at;
        if (!frenzied) copy.frenzy = 0f;
        if (!timely) copy.hourSpeed = copy.hourDamage = 0f;
        if (!cruel) copy.cruelty = 0f;
        if (!rises) copy.revive = 0f;
        if (!venomous) copy.poison = 0f;
        if (!guarded) copy.shellGuard = 0f;
        if (!wide) copy.wideBlast = 0f;
        return copy;
    }

    // A copy with health and damage scaled, for a card raised above level 1.
    public TroopStats Scaled(float factor)
    {
        var copy = (TroopStats)MemberwiseClone();
        copy.hp *= factor;
        copy.damage *= factor;
        return copy;
    }

    // Adds what its card's gear gives, on top of its level's and stars'.
    public void Wear(GearGain gear)
    {
        hp *= 1f + gear.health;
        damage *= 1f + gear.damage;
        armor += gear.armor;
        attackSpeed *= 1f + gear.attackSpeed;
        manaUp += gear.mana;
    }

    // Adds what the admirals aboard give every troop of theirs, on top of all else.
    public void Follow(TeamGain team)
    {
        hp *= 1f + team.health;
        damage *= 1f + team.damage;
        startManaUp += team.mana;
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
    [Tooltip("Its rarity: the star it is unlocked at, its lowest. Unlocking costs that star's entry in Star Shards; " +
             "chest rolls go by it, and so does its frame's colour in the menus.")]
    [Min(1)] public int startStars = 1;
    [Tooltip("In the common pool every chest draws from by default. Off for a card that only a chest naming it in " +
             "its Include gives, or none.")]
    public bool inChests = true;
    [Tooltip("The player level from which chests and the lucky wheel can give it; -1 for never. Not shown to the " +
             "player. Cards had any other way (a level's reward, a quest, the login board) ignore it.")]
    public int chestLevel = 1;

    // Whether chests and the wheel can give it to a player of this level.
    public bool RollableAt(int playerLevel) => chestLevel >= 1 && chestLevel <= playerLevel;
    public TroopStats troop = new TroopStats();
    [Tooltip("Its troops' skill, had from the config's Skill Grade on.")]
    public TroopSkill troopSkill = new TroopSkill();
    [Tooltip("How much of the ship's capacity one of its troops takes up in a formation battle.")]
    [Min(1)] public int load = 1;
    public CampStats camp = new CampStats();
    public RollerStats roller = new RollerStats();
    public ShooterStats shooter = new ShooterStats();
    public WindStats wind = new WindStats();
    public BarrierStats barrier = new BarrierStats();
    public ArtilleryStats artillery = new ArtilleryStats();
    public FrostStats frost = new FrostStats();
    public FishingStats fishing = new FishingStats();
    [Tooltip("Admiral card: its one skill, played as a card of this kind (with this card's stats) from the deck's " +
             "admiral slot. A deck holds exactly one admiral.")]
    public CardKind skill = CardKind.Artillery;
    [Tooltip("Passive card: gold added to the player's at the start of a match, at level 1.")]
    [Min(0)] public int startGold;
    [Tooltip("Passive card: chance each bone the player's troops throw flies giant, at level 1.")]
    [Range(0f, 1f)] public float giantBone;
    [Tooltip("Times an ordinary bone's damage a giant bone does, at level 1.")]
    [Min(1f)] public float giantBoneDamage = 2f;
    [Tooltip("Passive card: the id of the troop card whose troop, at that card's level, the player's base turns out " +
             "one at a time every Camp interval; empty for none.")]
    public string baseCamp;
    [Tooltip("Passive card: the troop cards, by id, whose troops go out armored, with Armor Up more armor than " +
             "their own at level 1.")]
    public string[] armorFor = new string[0];
    [Min(0f)] public float armorUp;
    [Tooltip("Passive card: a treasure chest falls on a random spot of a bridge every this many seconds of play, " +
             "at level 1.")]
    [Min(0f)] public float treasureEvery;
    [Tooltip("Gold in each treasure chest, picked between these, at level 1.")]
    [Min(0)] public int treasureGoldMin, treasureGoldMax;
    [Tooltip("Passive card: the player's arrows poison the troops they hit for Poison Seconds, each second taking " +
             "this share of the troop's full health, at level 1.")]
    [Min(0f)] public float poison;
    [Min(0f)] public float poisonSeconds = 5f;
    [Tooltip("Passive card: troops of this card (by card id, at the player's level of it) sent out of the base the " +
             "first time its health falls below each of Garrison At.")]
    public string garrison;
    [Min(0)] public int garrisonCount;
    [Tooltip("Shares of the base's full health, e.g. 0.7 and 0.4.")]
    public float[] garrisonAt = new float[0];
    [Tooltip("What each level above 1 brings, each from its level on, adding up.")]
    public LevelPerk[] perks = new LevelPerk[0];
    [Tooltip("What its stars bring besides stats, each from its star on, adding up.")]
    public StarPerk[] starPerks = new StarPerk[0];
    [Tooltip("Its color steps past white, in order: the main color each belongs to, the four items slotted to " +
             "reach it, and what reaching it brings. Steps after a color's first are its sub-steps (Blue +1). " +
             "Empty for a card with no colors.")]
    public ColorStep[] colors = new ColorStep[0];

    // The main color a card is at after some steps: 0 white, then 1 green on.
    public int Grade(int step) => step <= 0 || colors.Length == 0 ? 0 : colors[Mathf.Min(step, colors.Length) - 1].grade;

    // How far a step is through its main color, toward the next one: 0 at its first, always short of 1.
    public float ThroughGrade(int step)
    {
        int grade = Grade(step);
        return grade == 0 ? 0f : SubStep(step) / (float)Array.FindAll(colors, c => c.grade == grade).Length;
    }

    // A step's name: its main color, and its place among that color's sub-steps (Blue, Blue +1).
    public string ColorName(int step)
    {
        int sub = SubStep(step);
        string name = GradeName(step);
        return sub == 0 ? name : $"{name} +{sub}";
    }

    // The short code the card face shows: the main color's initial and the sub-step (B, B1, B2).
    public string ColorCode(int step)
    {
        int sub = SubStep(step);
        return GradeName(step).Substring(0, 1) + (sub == 0 ? "" : sub.ToString());
    }

    string GradeName(int step) =>
        CardCollection.ColorNames[Mathf.Clamp(Grade(step), 0, CardCollection.ColorNames.Length - 1)];

    int SubStep(int step)
    {
        int grade = Grade(step), sub = 0;
        for (int s = step - 2; s >= 0 && colors[s].grade == grade; s--) sub++;
        return sub;
    }

    // The sum of one kind of perk the color steps reached so far bring (step 0 is white: nothing yet).
    public float ColorPerk(int color, PerkKind kind)
    {
        float sum = 0f;
        for (int c = 0; c < color && c < colors.Length; c++)
            if (colors[c].perks != null)
                foreach (var p in colors[c].perks)
                    if (p.kind == kind) sum += p.value;
        return sum;
    }

    // The sum of one kind of perk the card has at a level.
    public float Perk(int level, PerkKind kind)
    {
        float sum = 0f;
        if (perks != null)
            foreach (var p in perks)
                if (p.kind == kind && p.level <= level) sum += p.value;
        return sum;
    }

    // The sum of one kind of perk its stars bring.
    public float PerkOfStars(int stars, PerkKind kind)
    {
        float sum = 0f;
        foreach (var p in starPerks)
            if (p.kind == kind && p.star <= stars) sum += p.value;
        return sum;
    }

    // One with no levels grows by its stars alone; one with no colors takes no gear.
    public bool HasLevels => kind is not (CardKind.Haggler or CardKind.Wheel);
    public bool HasGear => colors.Length > 0;

    // How much stronger what it fields is at a level: each Stats perk reached multiplies on top of the ones before
    // (0.4 at every level is 1.4x, 1.96x, 2.74x...).
    public float StatsAt(int level)
    {
        float k = 1f;
        if (perks != null)
            foreach (var p in perks)
                if (p.kind == PerkKind.Stats && p.level <= level) k *= 1f + p.value;
        return k;
    }

    // Its cost and cooldown at a level, after the perks that change them.
    public int CostAt(int level) => Mathf.Max(0, cost + Mathf.RoundToInt(Perk(level, PerkKind.Cost)));
    public float CooldownAt(int level) => Mathf.Max(0f, cooldown + Perk(level, PerkKind.Cooldown));

    public CardGroup Group => kind switch
    {
        CardKind.Admiral => CardGroup.Admiral,
        CardKind.Fishing or CardKind.Haggler or CardKind.Wheel => CardGroup.HomeFront,
        _ => CardGroup.FrontLine
    };

    // Called down on any spot of the field.
    public bool Strikes => kind == CardKind.Artillery || kind == CardKind.DragonPalm;

    // An admiral as it plays in battle: the same card, its kind its skill's.
    public CardDef AsSkill()
    {
        var card = (CardDef)MemberwiseClone();
        card.kind = skill;
        return card;
    }

    public int StartGoldAt(int level) => Mathf.Max(0, startGold + Mathf.RoundToInt(Perk(level, PerkKind.StartGold)));
    public float GiantBoneAt(int level) => Mathf.Clamp01(giantBone + Perk(level, PerkKind.GiantBone));
    public float GiantBoneDamageAt(int level) => giantBoneDamage + Perk(level, PerkKind.GiantBoneDamage);
    public float ArmorUpAt(int level) => armorFor.Length > 0 ? armorUp + Perk(level, PerkKind.Armor) : 0f;
    public float TreasureEveryAt(int level) => treasureEvery * Mathf.Max(0.1f, 1f - Perk(level, PerkKind.Interval));
    public int TreasureGoldAt(int level) => Mathf.RoundToInt(Perk(level, PerkKind.TreasureGold));
    public float PoisonAt(int level) => poison > 0f ? Mathf.Max(0f, poison + Perk(level, PerkKind.Poison)) : 0f;
    // A passive card's extra health for the player's base, as a share of its own.
    public float BaseHealthAt(int level) => Perk(level, PerkKind.BaseHealth);
    public int GarrisonAt(int level) => string.IsNullOrEmpty(garrison) ? 0
        : Mathf.Max(0, garrisonCount + Mathf.RoundToInt(Perk(level, PerkKind.Garrison)));
}

// One color step up, within a main color (1 green, 2 blue, 3 purple, 4 orange): the items to slot, one to each of a card's slots, and what reaching the color brings. Armor: armor
// added to its troops. StructureDamage: share more damage its troops do to buildings. Cost and Cooldown: added to
// the card's, as a level's are. FreeSpins: turns of the lucky wheel more a day. TeamHealth, TeamDamage: an admiral's, a share more for every troop of the player's side. TeamMana: mana each comes into the battle with. Shrapnel: pieces an artillery shell throws off to burst again. Smoke: seconds of
// smoke an artillery shell leaves on its spot.
[Serializable]
public class ColorStep
{
    [Min(1)] public int grade = 1;
    public string[] items = new string[0];
    public ColorPerk[] perks = new ColorPerk[0];
}

[Serializable]
public struct ColorPerk
{
    public PerkKind kind;
    public float value;
}

// What the admirals aboard give every troop of the player's side, by the colors they have reached.
public struct TeamGain
{
    public float health, damage, mana;

    public void Add(CardDef admiral, int color)
    {
        health += admiral.ColorPerk(color, PerkKind.TeamHealth);
        damage += admiral.ColorPerk(color, PerkKind.TeamDamage);
        mana += admiral.ColorPerk(color, PerkKind.TeamMana);
    }
}

// What items add to a card's troops: shares of what they have, but armor, which is points.
[Serializable]
public struct GearGain
{
    public float health, damage, armor, attackSpeed;
    [Tooltip("More mana from every blow landed or taken.")]
    public float mana;

    public static GearGain operator +(GearGain a, GearGain b) => new GearGain
    {
        health = a.health + b.health, damage = a.damage + b.damage, armor = a.armor + b.armor,
        attackSpeed = a.attackSpeed + b.attackSpeed, mana = a.mana + b.mana
    };
}

// An item a card's slot takes on the way to its next color. What it gives the card's troops stays with them for good;
// one of a higher tier is crafted out of lower ones and some Dog Coin, or found as a level's drop.
[Serializable]
public class ItemDef
{
    public string id;
    public string displayName;
    [Tooltip("Its 2D icon; empty shows a placeholder.")]
    public Sprite icon;
    [Tooltip("1 green, 2 blue, 3 purple, 4 orange: the color it leads to.")]
    [Range(1, 5)] public int tier = 1;
    public GearGain gain;
    [Tooltip("What crafting one takes; empty when it cannot be crafted.")]
    public ItemPart[] recipe = new ItemPart[0];
    [Min(0)] public int recipeCoins;
}

[Serializable]
public struct ItemPart
{
    public string item;
    [Min(1)] public int count;
}

// What a card's level brings. Cost: gold added (negative is cheaper). Cooldown: seconds added. Stats: health and
// damage of what it fields, a share more than the level before (compounding). DoubleYield: chance a gold making
// gives twice. Interval: share cut off the time between gold makings. StartGold: gold added to what a passive card
// gives at the start. GiantBone: chance added to a passive card's giant bones.
// GiantBoneDamage: added to the times an ordinary bone's damage a giant one does. Interval also cuts the time
// between treasure chests and a home fisher's between catches. BucketSize: catches more its bucket holds.
// TreasureGold: gold added to both ends of a treasure chest's range.
public enum PerkKind { Cost, Cooldown, Stats, DoubleYield, Interval, StartGold, GiantBone, Poison, Garrison, BaseHealth, GiantBoneDamage, TreasureGold, Armor = 14, StructureDamage, Shrapnel, Smoke, BucketSize, ChestDiscount, ChestBuys, FreeSpins, TeamHealth, TeamDamage, TeamMana }

// What a card's star brings, on top of the stars before it. ChestDiscount: share off every shop chest's price. ChestBuys:
// times more each shop chest can be bought a day.
[Serializable]
public struct StarPerk
{
    [Min(1)] public int star;
    public PerkKind kind;
    public float value;
}

[Serializable]
public struct LevelPerk
{
    [Min(2)] public int level;
    public PerkKind kind;
    public float value;
}

// A shooter planted on the road or the player's half of a bridge: it swells for Charge seconds, then spits one
// shot at the nearest enemy on the ground in Range. The shot flies straight on and hits the first enemy on the
// ground it meets, or is gone after Reach.
[Serializable]
public class ShooterStats
{
    public StructureStats structure = new StructureStats { hp = 150f, radius = 0.3f };
    [Min(0f)] public float damage = 20f;
    [Tooltip("Seconds it swells before each shot.")]
    [Min(0.1f)] public float charge = 2f;
    [Tooltip("Tiles: how near an enemy must be for it to shoot.")]
    [Min(0.1f)] public float range = 3.5f;
    [Tooltip("Tiles per second.")]
    [Min(0.1f)] public float shotSpeed = 5f;
    [Tooltip("Tiles a shot flies before it is gone.")]
    [Min(0.1f)] public float reach = 5f;

    // The same with health and damage this many times over.
    public ShooterStats Scaled(float by)
    {
        var copy = (ShooterStats)MemberwiseClone();
        copy.structure = structure.WithHp(structure.hp * by);
        copy.damage = damage * by;
        return copy;
    }
}


// A shell called down out of the sky onto any spot: it bursts there, flyers caught too.
[Serializable]
public class ArtilleryStats
{
    [Tooltip("The Guild Master's, his shrapnel's too: times his ordinary blow's.")]
    [Min(0f)] public float damage = 45f;
    [Tooltip("Tiles.")]
    [Min(0.1f)] public float radius = 0.8f;
    [Tooltip("The Guild Master's dragon: the share of the radius within which it does its whole damage; from there it " +
             "fades to half at the rim. 1 for no fading.")]
    [Range(0f, 1f)] public float fullDamageWithin = 1f;
    [Tooltip("Seconds from the call to the burst, the ring on the ground showing where.")]
    [Min(0.1f)] public float fallTime = 0.8f;
    [Tooltip("Each piece of shrapnel's burst, when its colors add some.")]
    [Min(0f)] public float shrapnelDamage = 15f;
    [Tooltip("Tiles.")]
    [Min(0.05f)] public float shrapnelRadius = 0.4f;
    [Min(0.05f)] public float shrapnelFlight = 0.5f;
    [Tooltip("Damage a second to whatever stands in the smoke, when its colors leave some.")]
    [Min(0f)] public float smokeDps = 8f;
}

// Lady Frost's ice: whoever it freezes stands still, and every blow it takes meanwhile hurts it more. Her level and gear
// lengthen the freezing.
[Serializable]
public class FrostStats
{
    [Tooltip("Seconds an enemy the ice rain touches stays frozen, one of her own level or below.")]
    [Min(0f)] public float freeze = 2.5f;
    [Tooltip("Share of the time, the rain's and the beam's, taken off for every level the frozen one is above her.")]
    [Range(0f, 1f)] public float lessPerLevel = 0.1f;
    [Tooltip("Share of the time that is left however far above her it is.")]
    [Range(0f, 1f)] public float leastShare = 0.2f;
    [Tooltip("Share of damage a frozen enemy takes on top of the usual: 1 for twice as much.")]
    [Min(0f)] public float extraDamage = 1f;
    [Tooltip("Passive: seconds from one ice beam to the next.")]
    [Min(1f)] public float beamEvery = 4f;
    [Tooltip("Passive: seconds the enemy it strikes stays frozen.")]
    [Min(0f)] public float beamFreeze = 2f;
}

// A wall set across the road or the player's half of a bridge, one row of build slots, in pieces a slot each with
// health of their own. It stops the enemy only: an enemy goes round it when it can and bites it only when held up
// by it; the player's troops climb over it, and fight across it. Flyers pass over.
[Serializable]
public class BarrierStats
{
    [Tooltip("Each piece's.")]
    public StructureStats structure = new StructureStats { hp = 350f, radius = 0.3f };
    [Tooltip("Build slots across the way: its pieces.")]
    [Min(1)] public int length = 3;
    [Tooltip("How much of its slot, along the way, the wall itself takes.")]
    [Range(0.05f, 1f)] public float wall = 0.3f;
}

// A wind blowing from the player's base toward the enemy's for a while: every enemy is pushed back along its way at
// Strength over its mass, so a light one is blown back and a heavy one only held up. The player's own are spared.
[Serializable]
public class WindStats
{
    [Min(0.1f)] public float seconds = 5f;
    [Tooltip("How fast it pushes an enemy of mass 1, in the units of a troop's speed; a heavier one is pushed this " +
             "over its mass.")]
    [Min(0f)] public float strength = 1.5f;
}

// A spiked roller let loose from the base: a wide drum that bounces down the road and over the bridge to its far
// end, hurting each hostile it runs over, once.
[Serializable]
public class RollerStats
{
    [Min(0f)] public float damage = 60f;
    public DamageKind damageKind = DamageKind.Physical;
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
        hp = 30f, damage = 10f, attackSpeed = 1.67f, range = 0.1f, sight = 2f, speed = 1.5f,
        bodyRadius = 0.1f, color = new Color(0.5f, 0.75f, 1f),
        timing = new AttackTiming { windup = 0.25f }, playerFigure = TroopFigure.Puppy,
    };
    [Min(0.1f)] public float interval = 5f;
}

[Serializable]
public class StructureStats
{
    [Min(1f)] public float hp = 1000f;
    [Min(0.1f)] public float radius = 1.5f;

    // The same with this much more health.
    public StructureStats WithHp(float hp)
    {
        var copy = (StructureStats)MemberwiseClone();
        copy.hp = hp;
        return copy;
    }

    [Tooltip("Cuts physical blows: 100 halves them, 200 leaves a third.")]
    [Min(0f)] public float armor = 0f;
    [Tooltip("Cuts magic blows, as armor does physical ones.")]
    [Min(0f)] public float magicResist = 0f;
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
    public DamageKind damageKind = DamageKind.Physical;
    [Tooltip("Volleys a second, from the start of one's last shot to the next.")]
    [Min(0.05f)] public float attackSpeed = 1f;
    [Tooltip("Shots in a volley, fired one right after another before the rest.")]
    [Min(1)] public int burst = 1;
    [Tooltip("Seconds between the shots of a volley.")]
    [Min(0.05f)] public float burstGap = 0.15f;
    [Tooltip("Mortar: the burst's radius, in tiles.")]
    [Min(0f)] public float splash = 0f;
    [Tooltip("Mortar: its burst reaches up to what is in the air (flyers) as well as the ground.")]
    public bool hitsAir;
    [Tooltip("Mortar: seconds a shell is in the air, the same however far it goes.")]
    [Min(0.05f)] public float flightTime = 0.6f;
    public AttackTiming timing = new AttackTiming { windup = 0.45f, projectileSpeed = 12f };

    public TowerStats Copy() => (TowerStats)MemberwiseClone();
}

// A tower the battle puts up, by its id.
[Serializable]
public class TowerDef
{
    public string id;
    public string displayName;
    public TowerStats stats = new TowerStats();
}

// One creature, by id: its look and its own numbers. Whoever sends it out names the id.
[Serializable]
public class TroopDef
{
    public string id;
    public string displayName;
    [Tooltip("At level 1.")]
    public TroopStats stats = new TroopStats();
}

// One level of a stage: what the player has to fight with and how the enemy comes at them. Boss: the enemy base is
// the boss (see BossCat), won by bringing it down. Formation: both sides are drawn up before the fight, then all charge;
// the player loses with nobody left standing, and wins by bringing down every enemy, whose base then blows up.
public enum LevelMode { Siege, Defend, Boss, Formation }

// One enemy in its place in a formation battle: the row from the front (0 to 2,
// all on the bridge; below 0 for one sent ahead, out on the plank; 3 for one off the board, right behind the last row), the column from the left as the enemy looks.
[Serializable]
public struct FormationSpot
{
    [Tooltip("A creature, by its id in the config's Troops.")]
    public string id;
    [Range(-2, 3)] public int row;
    [Min(0)] public int column;
    [Tooltip("Its own level; 0 for the enemy's in this stage level.")]
    [Min(0)] public int level;
}

// The enemy of one more round of a formation battle.
[Serializable]
public class FormationRound
{
    public FormationSpot[] formation = new FormationSpot[0];
    [Tooltip("The level's boss, one of these, comes down from its throne for it, and the player's admiral from his chair.")]
    public bool duel;
}

// A few lines the two sides say in a level: the first time only, but every time before a duel and once it is won.
[Serializable]
public class LevelTalk
{
    [Tooltip("As this round is drawn up, 0 the first.")]
    [Min(0)] public int round;
    [Tooltip("When the level is won, not at a round.")]
    public bool won;
    [Tooltip("Before that round is drawn up, a duel's: the camera goes to whoever speaks, and then they come down.")]
    public bool before;
    [Tooltip("The camera is on the cats' throne meanwhile.")]
    public bool throne;
    public TalkLine[] lines = new TalkLine[0];
}

[Serializable]
public struct TalkLine
{
    public const string Boss = "boss", Admiral = "admiral";
    [Tooltip("Who says it: a card, creature or SpeakerArt id, 'boss' for the enemy leader, or 'admiral' for the player's.")]
    public string who;
    [Tooltip("The text's key.")]
    public string text;
}

// The boss that stands in for the enemy base in a boss level: the Persian cat on its flying carpet.
[Serializable]
public class BossDef
{
    [Tooltip("Its health and body; a boss level's Enemy Base Hp, when set, is its health instead.")]
    public StructureStats body = new StructureStats { hp = 6000f, radius = 0.6f };
    [Tooltip("Shares of its full health: falling through each, it calls the next wave out early.")]
    public float[] hurryAt = { 0.7f, 0.4f };
    [Tooltip("Tiles a second, flying to the player's base once the last wave is out.")]
    [Min(0f)] public float flySpeed = 0.6f;
    [Tooltip("In tiles: how far its hairballs reach, and how near the player's things must be for it to stop and fight.")]
    [Min(0.5f)] public float range = 3f;
    [Header("Hairball")]
    [Min(0f)] public float hairballDamage = 40f;
    [Min(0.1f)] public float hairballEvery = 2f;
    [Tooltip("The burst where it lands, in tiles.")]
    [Min(0f)] public float hairballSplash = 0.6f;
    [Min(0.1f)] public float hairballFlight = 0.8f;
    [Header("Gust")]
    [Tooltip("Seconds between gusts off the front of the carpet, flying only; 0 for none.")]
    [Min(0f)] public float gustEvery = 10f;
    [Min(0f)] public float gustDamage = 20f;
    [Tooltip("In tiles: how far in front it reaches, and how far it throws back what it hits.")]
    [Min(0f)] public float gustReach = 1.5f;
    [Min(0f)] public float gustPush = 1f;
    [Tooltip("Seconds its mark shows on the ground before it blows.")]
    [Min(0f)] public float gustWarning = 0.6f;
    [Header("Servants")]
    [Tooltip("Seconds between calls for servants (raiders) round it, flying only; 0 for none.")]
    [Min(0f)] public float summonEvery = 15f;
    [Min(0)] public int summonCount = 2;
    [Header("Rage")]
    [Tooltip("Share of its full health below which it rages: attacks and flies faster.")]
    [Range(0f, 1f)] public float rageAt = 0.3f;
    [Min(1f)] public float rageSpeed = 1.5f;
}

[Serializable]
public class LevelDef
{
    [Tooltip("What chapters and saves know it by. Never changed once players have it: its place in a chapter may be.")]
    public string id;
    public string name;
    [Tooltip("Gold the player starts this level with; below 0 for the config's Start Gold.")]
    public int startGold = -1;
    [Tooltip("Map prefab under Resources/Maps; empty for the config's map.")]
    public string mapId;
    [Tooltip("The cats' island of this level, by its shape's name in the island kit: bay, cove, ridge, chain, boss, dream, " +
             "magic, cube, karst, tiny, halong, mekong, basalt.")]
    public string island = "bay";
    [Range(0f, 12f), Tooltip("Where the sun stands round the island, as on a clock face: 12 behind the cats' base, 6 behind the dogs' ship. 0: where it is in every other battle.")]
    public float sunAt;
    [Tooltip("The level of every enemy troop here.")]
    [Min(1)] public int enemyLevel = 1;
    [Tooltip("The main color of every enemy troop here, which opens their skills as it does the dogs': 0 white, 1 green, 2 blue, 3 purple, 4 orange.")]
    [Range(0, 4)] public int enemyColor;
    [Tooltip("Whether the guards on the enemy base's towers fight.")]
    public bool enemyBaseGuards = true;
    [Tooltip("Items a win of this level may give, by id: the first of them on the first win, after that any of them, by Item Chance.")]
    public string[] itemDrops = new string[0];
    [Tooltip("The chance of each item a win may give, once the level has been won before.")]
    [Range(0f, 1f)] public float itemChance = 0.5f;
    [Tooltip("The most items one win gives.")]
    [Min(1)] public int itemsPerWin = 1;
    [Tooltip("Cards a win of this level may give one shard of: the first win always, every later one at its chance.")]
    public string[] shardDrops = new string[0];
    [Tooltip("That chance in this level; 0 for the usual one of the card's star (Shard Chances).")]
    [Range(0f, 1f)] public float shardChance;
    [Tooltip("A card given the first time this level is won, by id: owned from then on and put straight into the " +
             "deck. Empty for none.")]
    public string unlockCard;
    [Tooltip("A card, by id: with this level won, home teaches putting items on it and raising its color, unless it has been raised. Empty for none.")]
    public string outfit;
    [Tooltip("A card, by id: with this level won, home teaches raising its level once and putting on the items there are for it. Empty for none.")]
    public string train;
    [Tooltip("With this level won, home teaches claiming a daily quest, unless one has been claimed.")]
    public bool teachQuests;
    [Tooltip("Prizes given the first time this level is won, besides the card above.")]
    public Prize[] firstWinPrizes = new Prize[0];
    [Tooltip("Siege: won by bringing the enemy base down. Defend: won by outlasting the listed waves, every enemy " +
             "of them dead, or still by bringing the enemy base down. Formation: won by bringing down every enemy drawn up.")]
    public LevelMode mode;
    [Tooltip("Formation: the enemy, drawn up on the shore.")]
    public FormationSpot[] formation = new FormationSpot[0];
    [Tooltip("Formation: the rounds after the first, each with its own enemies. Between two the player's troops still " +
             "standing recover and are drawn up again; the fallen are out for the rest of the battle.")]
    public FormationRound[] laterRounds = new FormationRound[0];
    [Tooltip("The cats' base here, by its number among the 18 (CatFort01...); 0 for the island's own.")]
    [Range(0, 18)] public int fort;
    [Tooltip("How big that base stands, in times its own size: the throne of a boss as big as an admiral takes about twice.")]
    [Min(0.1f)] public float fortSize = 1f;
    [Tooltip("The creature (its id in Troops) that sits on its throne; empty for the base's own.")]
    public string boss;
    [Tooltip("The boss is away: its chair in the cats' base stands empty.")]
    public bool bossAway;
    [Tooltip("What the two sides say here, each once ever.")]
    public LevelTalk[] talk = new LevelTalk[0];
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
    [Tooltip("Seconds before the match is on that the enemy already sets out, while the ship is still coming in; at most the " +
             "whole of the arrival.")]
    [Min(0f)] public float enemyHeadStart;
    public WaveSettings waves = new WaveSettings();

    // The creatures met here, each once, in the order they come: what the map tells of the level.
    public System.Collections.Generic.List<string> Enemies()
    {
        var met = new System.Collections.Generic.List<string>();
        void Meet(string id) { if (!string.IsNullOrEmpty(id) && !met.Contains(id)) met.Add(id); }
        foreach (var spot in formation) Meet(spot.id);
        foreach (var round in laterRounds) foreach (var spot in round.formation) Meet(spot.id);
        foreach (var wave in waves.list)
            foreach (var group in wave.groups ?? new SpawnGroup[0])
                foreach (var troop in group.troops ?? new TroopCount[0]) Meet(troop.id);
        return met;
    }
}

// A chapter of the map: its levels in order, the last its boss's, and the chapters it opens after. Its name is the text "chapter.<id>", its picture on the map
// UI/Icons/chapter-<id>.png (StageMap.uss).
[Serializable]
public class ChapterDef
{
    public string id;
    [Tooltip("The colour of its stamp and of its levels won.")]
    public Color color = Color.white;
    [Tooltip("The hour and weather of its page of the map and of its battles: day, night, fullMoon, rain, rainNight, snow, snowNight; " +
             "for the map alone, its battles then by day: dusk, aurora, volcano.")]
    public string scene = "day";
    [Tooltip("The chapters, by id, that must all be finished before this one opens; none for one open from the start. Several chapters may open after the same one.")]
    public string[] after = new string[0];
    [Tooltip("Its levels, by id, in the order they are played, each won opening the next. While there are fewer than Chapter Size it cannot be finished.")]
    public string[] levels = new string[0];
}

// One round of a hunt: the cats drawn up, and what clearing it for the first time gives.
[Serializable]
public class HuntRound
{
    public FormationSpot[] formation = new FormationSpot[0];
    [Tooltip("Given the first time a run gets past this round: card shards, items, gems.")]
    public Prize[] prizes = new Prize[0];
}

// A hunt's ring (Docs/design/GAME.md, Truy Quét): a pure formation battle of many rounds on its chapter's island, in its light, against its
// cats, opened once the chapter is finished. Everything of the battle but the cats and their level is the chapter's boss level's; a round won
// again gives one shard or item of what the chapter's levels drop.
[Serializable]
public class HuntDef
{
    [Tooltip("Its chapter, by id.")]
    public string chapter;
    [Tooltip("The level of every cat in the ring.")]
    [Min(1)] public int enemyLevel = 1;
    public HuntRound[] rounds = new HuntRound[0];

    [NonSerialized] LevelDef _level;

    public int Chapter(CardBattleConfig config) => config.ChapterNamed(chapter);

    // The battle as a level: the chapter's boss level, its chair empty, with the ring's rounds and nothing to say, open or give of its own.
    public LevelDef Level(CardBattleConfig config)
    {
        if (_level != null) return _level;
        var boss = config.levels[config.LevelAt(Chapter(config), config.chapterSize - 1)];
        _level = JsonUtility.FromJson<LevelDef>(JsonUtility.ToJson(boss));
        _level.id = "hunt-" + chapter;
        _level.mode = LevelMode.Formation;
        _level.enemyLevel = enemyLevel;
        _level.formation = rounds.Length > 0 ? rounds[0].formation : new FormationSpot[0];
        _level.laterRounds = new FormationRound[Mathf.Max(0, rounds.Length - 1)];
        for (int i = 1; i < rounds.Length; i++) _level.laterRounds[i - 1] = new FormationRound { formation = rounds[i].formation };
        _level.boss = "";
        _level.bossAway = true;
        _level.talk = new LevelTalk[0];
        _level.script = "";
        _level.unlockCard = _level.outfit = _level.train = "";
        _level.teachQuests = false;
        _level.firstWinPrizes = new Prize[0];
        _level.itemDrops = new string[0];
        _level.shardDrops = new string[0];
        return _level;
    }

    // What a round won again may give one of: the cards and items the chapter's levels drop.
    public System.Collections.Generic.List<Prize> Again(CardBattleConfig config)
    {
        var all = new System.Collections.Generic.List<Prize>();
        int chapter = Chapter(config);
        if (chapter < 0) return all;
        foreach (var id in config.chapters[chapter].levels)
        {
            int at = config.LevelOf(id);
            if (at < 0) continue;
            foreach (var card in config.levels[at].shardDrops)
                if (!all.Exists(p => p.card == card)) all.Add(new Prize { kind = PrizeKind.Card, amount = 1, card = card });
            foreach (var item in config.levels[at].itemDrops)
                if (!all.Exists(p => p.item == item)) all.Add(new Prize { kind = PrizeKind.Item, amount = 1, item = item });
        }
        return all;
    }

    // The config was edited: the level is made again from it.
    public void Forget() => _level = null;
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
    [Min(0)] public int armoredRaiders;
    [Min(0)] public int armoredBrutes;
    [Min(0)] public int wizards;
    [Min(0)] public int flyingWizards;
    [Tooltip("Any other creatures, by their id in the config's Troops.")]
    public TroopCount[] troops;
}

[Serializable]
public struct TroopCount
{
    public string id;
    [Min(1)] public int count;
}

// A prize handed out outside a match (the lucky wheel, the daily login): Dog Coin, Gems, chests put in the store,
// shards of a random card of one start star drawn as chests draw from their common pool, shards of one given card, energy, an
// item, given or any of one tier, or XP. Append only: saves and the config keep these.
public enum PrizeKind { DogCoin, Gems, Chest, RandomCard, Card, Energy, Item, Xp }

[Serializable]
public struct Prize
{
    public PrizeKind kind;
    [Tooltip("Coins, gems, chests, shards, energy, items, or XP.")]
    [Min(1)] public int amount;
    [Tooltip("Chest prize: the chest, by id.")]
    public string chest;
    [Tooltip("Random card prize: the card's start star.")]
    [Min(1)] public int stars;
    [Tooltip("Card prize: the card, by id.")]
    public string card;
    [Tooltip("Item prize: the item, by id; empty for any of its tier.")]
    public string item;
    [Tooltip("Item prize without an item: its tier. While no level open drops that tier, one below.")]
    public int tier;

    // What it turned out to be, when it was a random one. given: the card or item it gave.
    public Prize Settled(string given)
    {
        var prize = this;
        if (string.IsNullOrEmpty(given)) return prize;
        if (kind == PrizeKind.Item) prize.item = given;
        else (prize.kind, prize.card) = (PrizeKind.Card, given);
        return prize;
    }

    // Puts it in with the rest, on top of what there is of the same. Random ones stay apart.
    public static void Gather(System.Collections.Generic.List<Prize> into, Prize prize)
    {
        bool random = prize.kind == PrizeKind.RandomCard || prize.kind == PrizeKind.Item && string.IsNullOrEmpty(prize.item);
        int at = random ? -1 : into.FindIndex(p => p.kind == prize.kind
            && (p.kind != PrizeKind.Card || p.card == prize.card) && (p.kind != PrizeKind.Chest || p.chest == prize.chest)
            && (p.kind != PrizeKind.Item || p.item == prize.item));
        if (at < 0) { into.Add(prize); return; }
        prize.amount += into[at].amount;
        into[at] = prize;
    }
}

// What the player's doings are counted by, for daily quests and achievements. Levels is the furthest level won, not
// a count. Append only: saves keep these by name.
public enum GoalStat
{
    Kills, Battles, Wins, CardsPlayed, ChestsOpened, CardUpgrades, ColorsUp, ItemsCrafted, WheelSpins, AdsWatched,
    Skips, Levels, RankUps, LoginDays, AdmiralBattles, PlayerLevel, DailyClaims, CardsOwned, AdmiralsOwned,
    TroopsOwned, SpellsOwned, ItemTypes, CoinsEarned, BestStreak, WinningAdmirals, CardsAtFive, CardsAtTen
}

public enum GoalGroup { Journey, Collection, Battles, Upgrades }

// A daily quest: something to do so many times in a local day, and its prizes. The count starts over each day.
[Serializable]
public class QuestDef
{
    public string icon;
    public string id;
    [Tooltip("Shown on the quest. {n} is replaced by its target.")]
    public string displayName;
    public GoalStat stat;
    [Min(1)] public int target = 1;
    public Prize[] prizes = new Prize[0];
    [Tooltip("XP it gives besides, at the player level quests open; more at each level after (Quest Xp Growth).")]
    [Min(0)] public int xp;
}

// An achievement: one count over the whole game, with milestones each paying its prizes once, in order.
[Serializable]
public class AchievementDef
{
    public GoalGroup group;
    public string icon;
    public string id;
    [Tooltip("Shown on the achievement. {n} is replaced by its next milestone.")]
    public string displayName;
    public GoalStat stat;
    public Milestone[] milestones = new Milestone[0];
}

[Serializable]
public struct Milestone
{
    [Min(1)] public long target;
    public Prize[] prizes;
}

// One place on the lucky wheel: its prize at each main color of the card that opens the wheel, and how likely the wheel stops on it.
[Serializable]
public struct WheelSlice
{
    [Tooltip("At white, green, blue, purple, orange. The steps within a color raise gems only, evenly toward the next.")]
    public Prize[] prizes;
    [Tooltip("How likely the wheel stops on it, against the other slices' weights.")]
    [Min(0f)] public float weight;

    // At a main color, so far through it. Past the last color gems go on rising as they did up to it.
    public Prize At(int grade, float through)
    {
        int at = Mathf.Clamp(grade, 0, prizes.Length - 1);
        var prize = prizes[at];
        if (prize.kind != PrizeKind.Gems || through <= 0f) return prize;
        int step = at + 1 < prizes.Length ? prizes[at + 1].amount - prize.amount : at > 0 ? prize.amount - prizes[at - 1].amount : 0;
        prize.amount += Mathf.RoundToInt(step * through);
        return prize;
    }
}

// What a home fisher may pull out of the sea.
[Serializable]
public struct FishedPrize
{
    public Prize prize;
    [Tooltip("How likely it is, against the others' weights.")]
    [Min(0f)] public float weight;
}

// A fisher at the home island: a catch every so often, whether the game is open or not, until the bucket is full.
[Serializable]
public class FishingStats
{
    [Tooltip("Seconds between catches, at level 1 and the card's start star.")]
    [Min(1f)] public float every = 600f;
    [Tooltip("Catches the bucket holds, at level 1 and the card's start star.")]
    [Min(1)] public int bucket = 10;
    public FishedPrize[] prizes = new FishedPrize[0];
}

// A deck slot past the first ones: the player level it waits for, and the Dog Coin that opens it.
[Serializable]
public struct DeckSlotDef
{
    [Min(1)] public int level;
    [Min(0)] public int coins;
}

// One start star a chest can give, and the chance of it.
[Serializable]
public struct StarChance
{
    [Min(1)] public int stars;
    [Range(0f, 1f)] public float chance;
}

// A chest in the shop, opened for Dog Coin or gems, so many times a day if it is limited, and free once every so many
// hours if it has that; it gives so many cards, each a shard of a card of a start star rolled from its chances.
[Serializable]
public class ChestDef
{
    public string id;
    public string displayName;
    [Tooltip("Offered in the shop; off for a chest only given (a level's reward, the lucky wheel).")]
    public bool inShop = true;
    [Tooltip("In the shop only once this many levels have been won (0: from the start).")]
    [Min(0)] public int shopAfterLevel;
    [Tooltip("Hours between free openings; 0: never free.")]
    [Min(0f)] public float freeEveryHours = 4f;
    [Tooltip("Dog Coin to open it while it is not free; 0: for gems instead.")]
    [Min(0)] public int coinPrice;
    [Tooltip("Gems to open it while it is not free, when it has no Dog Coin price; the free timer runs on regardless.")]
    [Min(0)] public int gemPrice = 10;
    [Tooltip("How much more, in whichever it is paid with, for each one already bought that day.")]
    [Min(0)] public int priceStep;
    [Tooltip("How many times a day it can be paid for; 0: no limit.")]
    [Min(0)] public int perDay;
    [Tooltip("Gives items instead of cards, any of up to this tier alike (1 green, 2 blue, 3 purple, 4 orange); 0: cards.")]
    [Range(0, 5)] public int itemTier;
    [Tooltip("Cards it gives, each one shard of a random card; or items.")]
    [Min(1)] public int cards = 2;
    [Tooltip("The start stars it can give, with their chances; a star with no card falls back to 1 star.")]
    public StarChance[] starChances = new StarChance[0];
    [Tooltip("Whether it draws from the common pool (the cards marked In Chests).")]
    public bool commonPool = true;
    [Tooltip("Cards it can give besides, by id, in or out of the common pool.")]
    public string[] include = new string[0];
    [Tooltip("Cards it never gives, by id, whatever else lets them in.")]
    public string[] exclude = new string[0];
}

[Serializable]
public struct CoinPack
{
    [Min(1)] public int gems;
    [Min(1)] public int coins;
}

// Everything one card-battle match is tuned by. Plain data: behaviour lives in code.
// One of the battle camera's angles, looking at a spot counted from the one it belongs to (BattleView).
[Serializable]
public struct CameraView
{
    [Range(5f, 89f)] public float pitch;
    [Tooltip("Turn about the vertical axis, degrees. 0 looks straight up the map.")]
    public float yaw;
    public float distance;
    [Tooltip("How far to the right of its spot, and ahead of it toward the enemy, it looks.")]
    public Vector2 look;
}

[CreateAssetMenu(menuName = "Card Battle/Config", fileName = "CardBattleConfig")]
public class CardBattleConfig : ScriptableObject
{
    [Tooltip("Map prefab under Resources/Maps.")]
    public string mapId = "CardBattle_L1";

    [Tooltip("Fixed time of day the match is lit at.")]
    [Range(0f, 24f)] public float hour = 11f;

    [Header("Camera")]
    [Tooltip("The angles, set by eye in DogvsCat/Cheats/Camera during a match. The ship comes in, and a battle of waves is fought, under this one.")]
    public CameraView openingView;
    [Tooltip("Drawing up, with both sides in the picture. The player cannot move it.")]
    public CameraView formingView;
    [Tooltip("The two sides fighting on the bridge.")]
    public CameraView fightView;
    [Tooltip("The enemy's base coming down.")]
    public CameraView baseFallsView;
    [Range(5f, 90f)] public float cameraFov = 20f;
    public float cameraMinDistance = 15f;
    public float cameraMaxDistance = 30f;
    [Tooltip("How far up-map from the player base the camera centres at the start.")]
    public float cameraLead = 6f;
    [Tooltip("World units the camera's view is kept inside the map's border on every side: more, and it sees less round the map.")]
    [Min(0f)] public float cameraBorderInset = 8f;

    public CameraView ViewOf(BattleView view) => view switch
    {
        BattleView.Forming => formingView,
        BattleView.Fight => fightView,
        BattleView.BaseFalls => baseFallsView,
        _ => openingView,
    };

    public void SetView(BattleView view, CameraView angle)
    {
        switch (view)
        {
            case BattleView.Forming: formingView = angle; break;
            case BattleView.Fight: fightView = angle; break;
            case BattleView.BaseFalls: baseFallsView = angle; break;
            default: openingView = angle; break;
        }
    }

    [Tooltip("Seconds a placed or produced troop stands still before it moves or attacks.")]
    [Min(0f)] public float deployTime = 0f;

    [Header("Gold")]
    public float startGold = 20f;
    [Tooltip("The Fishing Dog's catch is worth this much meat, one every Fish Interval seconds.")]
    [Min(1)] public int fishMeat = 5;
    [Min(0.1f)] public float fishInterval = 10f;
    [Tooltip("The more fishers on the ship, the less each one lands: each one's catch comes every Fish Interval " +
             "times (1 + this x (fishers - 1)) seconds. 0 for no falloff.")]
    [Min(0f)] public float fishCrowding = 0.25f;
    [Tooltip("Seconds between the fish that leap onto the ship by themselves, at least and at most. Tapped, an ordinary one is worth a catch.")]
    public Vector2 strayFishEvery = new Vector2(20f, 35f);
    [Tooltip("The battle's first fish come quicker, while the meat counts most: how many, and the seconds before each.")]
    [Min(0)] public int strayFishEarly = 3;
    public Vector2 strayFishEarlyEvery = new Vector2(4f, 8f);
    [Tooltip("Seconds such a fish stays on the deck before it leaps back into the sea.")]
    [Min(1f)] public float strayFishStays = 8f;
    [Tooltip("How often such a fish is a big one, and the meat that one is worth.")]
    [Range(0f, 1f)] public float strayBigChance = 0.25f;
    [Min(1)] public int strayBigMeat = 15;

    [Header("Collection")]
    [Tooltip("Cards a new player owns, at level 1, and starts with in the deck.")]
    public string[] starterCards = { "melee" };
    [Tooltip("Decks the player keeps, to switch between quickly; one is taken into battle.")]
    [Min(1)] public int deckPresets = 3;
    [Tooltip("Fixed action slots per preset. Zero restores the old progressive deck slot rules.")]
    [Range(0, CardCollection.MaxDeck)] public int actionDeckLimit = 6;
    [Tooltip("Deck slots a new player has.")]
    [Min(1)] public int startDeckSlots = 3;
    [Tooltip("The deck slots after those, in order: each opened for Dog Coin once the player reaches its level.")]
    public DeckSlotDef[] deckSlots = new DeckSlotDef[0];

    [Header("Colors")]
    [Tooltip("Every item a card's slot can take.")]
    public ItemDef[] items = new ItemDef[0];

    [Header("Energy")]
    [Tooltip("Energy the player tops out at by waiting, at player level 1.")]
    [Min(1)] public int energyMax = 60;
    [Tooltip("More top for each player level past the first.")]
    [Min(0)] public int energyMaxPerLevel = 1;
    [Tooltip("Seconds to win back one energy, while under the top.")]
    [Min(1f)] public float energySeconds = 300f;
    [Tooltip("Energy a level costs to fight, won or lost; a boss level costs Boss Level Energy.")]
    [Min(0)] public int levelEnergy = 6;
    [Min(0)] public int bossLevelEnergy = 10;
    [Tooltip("Gems for each refill to the top bought in a day, in order; past the last, the last again.")]
    public int[] energyRefillGems = { 10, 50, 100 };
    [Min(0)] public int energyAdsPerDay = 3;
    [Min(1)] public int energyAdReward = 30;

    [Header("Gems for ads")]
    [Tooltip("Gems for each ad watched to the end.")]
    [Min(0)] public int adGems = 20;
    [Tooltip("Ads a day that pay gems.")]
    [Min(0)] public int adGemsPerDay = 5;

    [Header("Dog Coin for gems")]
    [Tooltip("What gems can be changed for, the smallest first.")]
    public CoinPack[] coinPacks = new CoinPack[0];

    [Header("Lucky wheel")]
    [Tooltip("Free spins a day, before what its card's colors add.")]
    [Min(0)] public int wheelFreePerDay = 1;
    [Tooltip("Spins a day bought by watching an ad, after the free ones.")]
    [Min(0)] public int wheelAdsPerDay = 5;
    [Tooltip("Its slices, clockwise from the top.")]
    public WheelSlice[] wheel = new WheelSlice[0];

    [Header("Daily login")]
    [Tooltip("The player level it opens at.")]
    [Min(1)] public int loginLevel = 1;
    [Tooltip("A cycle's prizes, one to a calendar day from the day it starts; a day not come in on is lost. A Card " +
             "prize with no card gives the cycle's featured card.")]
    public Prize[] loginDays = new Prize[0];
    [Tooltip("Cards a cycle can feature, by id: the player's first cycle has the first of them, each later one picks one, not the last one again.")]
    public string[] loginFeatured = new string[0];

    [Header("Quests and achievements")]
    [Tooltip("Stage levels to win before achievements open.")]
    [Min(0)] public int goalsAfterLevels = 1;
    [Tooltip("The player level daily quests open at.")]
    [Min(1)] public int questsLevel = 1;
    [Tooltip("How much more XP a quest gives for each player level past the one they open at, as a share of its own.")]
    [Min(0f)] public float questXpGrowth = 0f;
    [Tooltip("Daily quests, every one each day.")]
    public QuestDef[] quests = new QuestDef[0];
    public AchievementDef[] achievements = new AchievementDef[0];

    [Header("Player level")]
    [Tooltip("XP for winning a level of the first chapter the first time.")]
    [Min(0)] public int firstWinXp = 100;
    [Tooltip("More of it for each chapter on the way before the level's own.")]
    [Min(0)] public int firstWinXpPerChapter = 0;
    [Tooltip("XP for winning or skipping a level again, as a share of its first win's.")]
    [Range(0f, 1f)] public float winAgainXp = 0.2f;
    [Tooltip("XP for losing a level not won yet, as a share of its first win's.")]
    [Range(0f, 1f)] public float lossXp = 0.1f;
    [Tooltip("XP to go from each of the first player levels to the next. There is no top level: each after the last entry takes Player Level Xp Step more than the one before.")]
    public int[] playerLevelXp = new int[0];
    [Min(0)] public int playerLevelXpStep = 50;
    [Tooltip("Dog Coin to raise a card, times the level it reaches. A card's level goes no higher than the player's.")]
    [Min(0)] public int levelCoins = 100;
    [Tooltip("Card shards for each star, the first entry 1 star, the same for every card: a card is unlocked with " +
             "its start star's entry, and each star after costs that star's. The top star is the last entry.")]
    public int[] starShards = new int[0];
    [Tooltip("Usually, how likely winning or skipping a level again gives a shard of a card it drops, by the star the card starts at: " +
             "the first entry 1 star. The last goes for any above.")]
    public float[] shardChances = { 0.6f, 0.5f, 0.4f };
    public float ShardChance(LevelDef level, CardDef card) => level.shardChance > 0f ? level.shardChance : shardChances.Length == 0 ? 0f : shardChances[Mathf.Clamp(card.startStars, 1, shardChances.Length) - 1];
    [Tooltip("Share stronger a card's troops, walls and wheels are for each star past the first, over the star before.")]
    [Min(0f)] public float rankStats = 0.1f;
    [Tooltip("Dog Coin, the permanent currency, for winning or skipping a level again, as a share of its first win's.")]
    [Range(0f, 1f)] public float winAgainCoins = 0.1f;
    public int WinAgainCoins(int level) => Mathf.RoundToInt(FirstWinCoins(level) * winAgainCoins);
    [Tooltip("Dog Coin for winning a level the first time, before what its number adds.")]
    public int firstWinBase = 1000;
    [Tooltip("Dog Coin on top of that, times the level's number: what it buys costs more by then.")]
    public int firstWinDogCoins = 200;
    public int FirstWinCoins(int level) => firstWinBase + firstWinDogCoins * StepOf(level);
    [Tooltip("Gems for winning a level the first time: enough for a few shop chests when a level holds the player up.")]
    [Min(0)] public int firstWinGems = 30;
    [Tooltip("What the shop holds, in the order it shows them.")]
    public ChestDef[] chests = new ChestDef[0];

    [Tooltip("Dog Coin to unlock a card, on top of its shards (Star Shards).")]
    [Min(0)] public int unlockCoins = 100;

    [Header("Deck")]
    [Tooltip("Up to 10 cards on the bar.")]
    public CardDef[] deck = new CardDef[0];
    [Tooltip("Cards kept out of the game for now, with their numbers: nothing gives, shows or plays one. Moving a card back " +
             "into the deck brings it back.")]
    public CardDef[] shelved = new CardDef[0];

    [Header("Towers")]
    public TowerDef[] towers = new TowerDef[0];

    [Header("Structures")]
    public StructureStats playerBase = new StructureStats { hp = 500f, radius = 1.6f };   // just clear of the walls the model draws
    public StructureStats enemyBase = new StructureStats { hp = 1000f, radius = 1.6f };
    public BossDef boss = new BossDef();
    [Tooltip("The gold chests laid on the bridge at the start: the enemy leaves them, the player's troops break them " +
             "open when nothing else is in sight, and towers never shoot them.")]
    public StructureStats goldChest = new StructureStats { hp = 80f, radius = 0.25f };
    [Min(0)] public int chestGold = 25;
    [Tooltip("How many chests are laid at the start, spread along the bridge.")]
    [Min(0)] public int chestCount = 2;

    [Header("Levels")]
    [Tooltip("Levels in a chapter of the map, the last its boss's.")]
    [Min(1)] public int chapterSize = 9;
    [Tooltip("The map's chapters, in the order they are numbered. What opens after what is each one's After.")]
    public ChapterDef[] chapters = new ChapterDef[0];
    [Tooltip("Every level there is. Their order here means nothing: the chapters say which comes when.")]
    public LevelDef[] levels = new LevelDef[0];

    [Header("Hunts")]
    [Tooltip("Free runs a day in each ring.")]
    [Min(0)] public int huntTurnsPerDay = 2;
    [Tooltip("Runs a day in each ring bought by watching an ad, after the free ones.")]
    [Min(0)] public int huntAdTurnsPerDay = 2;
    [Tooltip("The rings, one to a chapter, in the order the page lists them.")]
    public HuntDef[] hunts = new HuntDef[0];

    // Code passes a level by its index in the list above; chapters and saves hold ids. Where each stands is worked out once.
    [NonSerialized] (int chapter, int place)[] _places;

    (int chapter, int place) PlaceIn(int level)
    {
        if (_places == null || _places.Length != levels.Length)
        {
            _places = new (int, int)[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                _places[i] = (-1, -1);
                for (int c = 0; c < chapters.Length && _places[i].chapter < 0; c++)
                {
                    int place = Array.IndexOf(chapters[c].levels, levels[i].id);
                    if (place >= 0) _places[i] = (c, place);
                }
            }
        }
        return level >= 0 && level < _places.Length ? _places[level] : (-1, -1);
    }

    // -1 for a level in no chapter: it is never open.
    public int ChapterOf(int level) => PlaceIn(level).chapter;
    public string SceneOf(int level) => ChapterOf(level) < 0 ? "day" : chapters[ChapterOf(level)].scene;
    public int PlaceOf(int level) => PlaceIn(level).place;
    public int LevelAt(int chapter, int place) =>
        chapter >= 0 && chapter < chapters.Length && place >= 0 && place < chapters[chapter].levels.Length ? LevelOf(chapters[chapter].levels[place]) : -1;
    public int LevelOf(string id) => Array.FindIndex(levels, l => l.id == id);
    public int ChapterNamed(string id) => Array.FindIndex(chapters, c => c.id == id);

    // How many levels the shortest way to this one is, itself counted: what a level's worth goes by, whichever branch it is on.
    public int StepOf(int level) => ChapterOf(level) < 0 ? 1 : ChaptersBefore(ChapterOf(level), chapters.Length) * chapterSize + PlaceOf(level) + 1;

    public int FirstWinXp(int level) => firstWinXp + firstWinXpPerChapter * ((StepOf(level) - 1) / chapterSize);
    public int WinAgainXp(int level) => Mathf.RoundToInt(FirstWinXp(level) * winAgainXp);
    public int LossXp(int level) => Mathf.RoundToInt(FirstWinXp(level) * lossXp);

    // XP from a player level to the next.
    public int XpFrom(int playerLevel)
    {
        int last = playerLevelXp.Length - 1, at = playerLevel - 1;
        return last < 0 ? 0 : at <= last ? playerLevelXp[at] : playerLevelXp[last] + playerLevelXpStep * (at - last);
    }

    int ChaptersBefore(int chapter, int most)
    {
        int before = 0;
        if (chapter >= 0 && most > 0)
            foreach (var id in chapters[chapter].after) before = Mathf.Max(before, 1 + ChaptersBefore(ChapterNamed(id), most - 1));
        return before;
    }

    void OnEnable() => Forget();

    void Forget()
    {
        _places = null;
        foreach (var hunt in hunts) hunt?.Forget();
    }

    void OnValidate()
    {
        Forget();
        var met = new System.Collections.Generic.HashSet<string>();
        foreach (var level in levels)
            if (string.IsNullOrEmpty(level.id) || !met.Add(level.id)) Debug.LogWarning($"Level \"{level.name}\": its id \"{level.id}\" is empty or used twice", this);
        foreach (var chapter in chapters)
        {
            foreach (var id in chapter.levels) if (LevelOf(id) < 0) Debug.LogWarning($"Chapter {chapter.id}: no level \"{id}\"", this);
            foreach (var id in chapter.after)
                if (ChapterNamed(id) < 0 || ChapterNamed(id) >= ChapterNamed(chapter.id)) Debug.LogWarning($"Chapter {chapter.id}: no chapter \"{id}\" before it in the list", this);
        }
        foreach (var hunt in hunts)
        {
            if (hunt == null) continue;
            if (LevelAt(hunt.Chapter(this), chapterSize - 1) < 0)
            {
                Debug.LogWarning($"Hunt {hunt.chapter}: no such chapter, or it has no boss level yet", this);
                continue;
            }
            // Its cats are the chapter's own: those its levels have met.
            var cats = new System.Collections.Generic.HashSet<string>();
            foreach (var id in chapters[hunt.Chapter(this)].levels)
                if (LevelOf(id) >= 0) cats.UnionWith(levels[LevelOf(id)].Enemies());
            foreach (var round in hunt.rounds)
                foreach (var spot in round.formation)
                    if (!cats.Contains(spot.id)) Debug.LogWarning($"Hunt {hunt.chapter}: {spot.id} is met in none of its chapter's levels", this);
        }
    }

    // A level as the player reads it: its chapter, then its place in it ("2-6").
    public string LevelCode(int level) => $"{1 + ChapterOf(level)}-{1 + PlaceOf(level)}";
    // The levels that may give an item, the first first.
    public System.Collections.Generic.List<int> LevelsDropping(string item)
    {
        var all = new System.Collections.Generic.List<int>();
        for (int i = 0; i < levels.Length; i++)
            if (ChapterOf(i) >= 0 && levels[i].itemDrops != null && System.Array.IndexOf(levels[i].itemDrops, item) >= 0) all.Add(i);
        return all;
    }
    public bool EndsChapter(int level) => PlaceOf(level) == chapterSize - 1;
    [Tooltip("The game's very first match, before the stage: no stop on the stage, no rewards. Won once, the game " +
             "opens on the home screen.")]
    public LevelDef intro = new LevelDef();
    [Tooltip("The card the first shop chest opened gives, by id: unlocked at once and put in the deck.")]
    public string firstChestCard;
    [Tooltip("The card the chest for gems gives while its lesson is due (GemChestTutorial), by id: unlocked at once and put in the deck.")]
    public string gemChestCard;

    [Tooltip("How much the player's ship carries into a formation battle, to begin with (each card's Load).")]
    [Min(1)] public int shipCapacity = 3;
    [Tooltip("The player levels at which the ship carries one more.")]
    public int[] shipCapacityLevels = new int[0];

    [Tooltip("How each class of troop fills with mana.")]
    public ManaRate[] mana = new ManaRate[0];
    [Tooltip("The most mana one blow gives whoever takes it.")]
    [Min(0f)] public float hurtManaCap = 40f;

    [Tooltip("Creatures sent out by id (a wave's Troops).")]
    public TroopDef[] troops = new TroopDef[0];

    [Header("Enemy")]
    [Tooltip("Health and damage every enemy troop gains with each level above 1, as a share, each on top of the ones before (0.1 = +10%).")]
    [Min(0f)] public float enemyLevelStats = 0.1f;
    [Tooltip("The main color a troop's skill and passive open at, on either side: 0 from the start, 1 green, 2 blue, 3 purple, 4 orange.")]
    [Range(0, 4)] public int skillGrade = 1;
    // Raider, brute and witch are a deck card's stats, by card id, so that card's numbers are the same on both sides.
    public string raiderCard = "melee";
    public string bruteCard = "guardian";
    [Tooltip("The thrower: a creature, by its id in Troops.")]
    public string archerTroop = "SiameseCat";
    [Tooltip("The witch, on foot and on a broomstick: this card's troop either way.")]
    public string wizardCard = "wizard";
    [Tooltip("The armored raider and brute: the raider and the brute in armor, with this much of it and this share " +
             "of their speed.")]
    [Min(0f)] public float armoredArmor = 100f;
    [Range(0.1f, 1f)] public float armoredSpeed = 0.85f;
    [Tooltip("The enemy's own: no card fields it. Goes off when it dies.")]
    public TroopStats bomber = new TroopStats();
    [Tooltip("The enemy's own that flies, by its id in Troops: only shots and the arrow and gatling towers reach it.")]
    public string flyerTroop = "BalloonCat";
    [Tooltip("The enemy's towers, by tower id.")]
    public string enemyTower = "arrow";
    [Tooltip("How the enemy's base fights back, by tower id: the cats in the fort. The keep's dogs come from the " +
             "player's guard cards.")]
    public string baseGuard = "keeper";
}
