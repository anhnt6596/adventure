using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Core.Save;
using UnityEngine;

// The player's cards outside a match, kept on disk: coins, the player's level and XP, each card's level and shards
// (level 0: not had yet, its shards saved toward unlocking it), the deck taken into battle and the slots opened for
// it, and when each shop chest is next free. A card is
// unlocked with the config's Unlock Shards of it and Unlock Coins; raising its level spends Dog Coin, up to the
// player's level, and raising its star spends its shards.
public partial class CardCollection : ISavable
{
    public const int MaxDeck = 16;   // the hand bar's slots

    readonly CardBattleConfig _config;
    readonly SaveService _save;
    readonly Dictionary<string, (int level, int shards)> _owned = new Dictionary<string, (int, int)>();
    // The player's decks, each its own list of cards; one is the deck in use: the one edited and taken into battle.
    readonly List<List<string>> _decks = new List<List<string>>();
    int _active;
    List<string> Current => _decks[_active];   // the deck in use
    // Each deck's admiral, in its own slot apart from the deck's cards; empty when none was picked for it.
    readonly List<string> _admirals = new List<string>();
    readonly List<string[]> _supports = new();
    public enum Seat { Left, Commander, Right }

    public string SaveKey => "cards";
    public int DogCoins { get; private set; }   // the permanent currency, kept between matches
    public int Gems { get; private set; }       // the premium currency: chests outside their free time
    public IReadOnlyList<string> Deck => Current;
    public int DeckCount => _decks.Count;
    public int ActiveDeck => _active;
    public IReadOnlyList<string> DeckAt(int i) => _decks[i];

    public void SelectDeck(int i)
    {
        if (i < 0 || i >= _decks.Count || i == _active) return;
        _active = i;
        Flush();
    }

    void ResetDecks()
    {
        _decks.Clear();
        _admirals.Clear();
        _supports.Clear();
        for (int i = 0; i < Mathf.Max(1, _config.deckPresets); i++)
        {
            _decks.Add(new List<string>());
            _admirals.Add("");
            _supports.Add(new string[2]);
        }
        _active = 0;
    }
    public bool ActionsOnly => _config.actionDeckLimit > 0;
    public int DeckSize => Mathf.Min(ActionsOnly ? _config.actionDeckLimit : _config.startDeckSlots + _slotsOpened, MaxDeck);

    public bool CanEquipCard(CardDef card) => card != null && card.kind != CardKind.Admiral &&
        (!ActionsOnly || (card.kind != CardKind.Guard && card.kind != CardKind.Passive));

    public IOrderedEnumerable<CardDef> CardOrder(IEnumerable<CardDef> cards) =>
        cards.OrderByDescending(c => Rank(c.id)).ThenByDescending(c => Color(c.id)).ThenByDescending(c => Level(c.id));

    string _legacyDecks;

    // Deck slots past the first ones, opened one at a time in order, each for Dog Coin once its level is reached.
    int _slotsOpened;

    public bool NextSlot(out DeckSlotDef slot)
    {
        slot = default;
        if (ActionsOnly || DeckSize >= MaxDeck || _slotsOpened >= _config.deckSlots.Length) return false;
        slot = _config.deckSlots[_slotsOpened];
        return true;
    }

    public bool CanOpenSlot() => NextSlot(out var s) && PlayerLevel >= s.level && DogCoins >= s.coins;

    public void OpenSlot()
    {
        if (!CanOpenSlot() || !NextSlot(out var s)) return;
        DogCoins -= s.coins;
        _slotsOpened++;
        Flush();
    }

    // The player's level, from XP won in matches; XP counts within the current level.
    public int PlayerLevel { get; private set; } = 1;
    public int Xp { get; private set; }
    // XP still to win for the next level; 0 at the top.
    public int XpToNext => PlayerLevel - 1 < _config.playerLevelXp.Length ? _config.playerLevelXp[PlayerLevel - 1] : 0;

    // Things that happen once per player, by id: the tutorials played through, the skills cast.
    readonly HashSet<string> _tutorials = new HashSet<string>();
    public bool TutorialDone(string id) => _tutorials.Contains(id);

    public void MarkTutorial(string id)
    {
        if (_tutorials.Add(id)) Flush();
    }

    static string FirstCast(string skill) => "cast-" + skill;
    public bool SkillCast(string skill) => TutorialDone(FirstCast(skill));
    public void MarkSkillCast(string skill) => MarkTutorial(FirstCast(skill));

    // Test cheat, from the opening's window: each skill's next cast is its first again.
    public void DebugForgetCasts()
    {
        if (_tutorials.RemoveWhere(id => id.StartsWith(FirstCast(""))) > 0) Flush();
    }

    // Test cheat, from the editor's card window: every home tutorial plays again when its time comes.
    public void DebugResetTutorials()
    {
        _tutorials.Clear();
        Flush();
    }

    // The highest player level whose level-up the player has been shown; the home screen shows those above it.
    public int LevelShown { get; private set; } = 1;

    public void MarkLevelShown()
    {
        if (LevelShown == PlayerLevel) return;
        LevelShown = PlayerLevel;
        Flush();
    }

    // XP won: levels gained as it fills, any left over counted toward the next, each level's prizes given (and
    // listed into rewards, with the card a card prize gave). How many levels it gave.
    public int AddXp(int xp, List<(Prize prize, string card)> rewards = null)
    {
        int gained = 0;
        Xp += Mathf.Max(0, xp);
        while (XpToNext > 0 && Xp >= XpToNext)
        {
            Xp -= XpToNext;
            PlayerLevel++;
            gained++;
            // Each level up hands over a full top of energy, on top of whatever is held, past the top if need be.
            _energy = Energy + EnergyMax;
            _energyAt = System.DateTime.UtcNow.Ticks;
            foreach (var reward in _config.playerLevelRewards)
            {
                if (reward.level != PlayerLevel || reward.prizes == null) continue;
                foreach (var prize in reward.prizes) rewards?.Add((prize, Give(prize)));
            }
        }
        if (XpToNext == 0) Xp = 0;
        Flush();
        return gained;
    }

    public CardCollection(CardBattleConfig config, SaveService save)
    {
        _config = config;
        _save = save;
        CardPortrait.Towers = id => System.Array.Find(config.towers, t => t != null && t.id == id);
        ResetDecks();
        save.Register(this);
    }

    public bool Owns(string id) => _owned.TryGetValue(id, out var c) && c.level >= 1;

    // Guard cards go in the deck like passive cards, never into the hand: each mans a post of the keep, in deck
    // order. A deck holds no more of them than the keep has posts.
    public const int GuardPosts = 2;
    public IReadOnlyList<string> Guards => Current.Where(IsGuard).ToList();

    // Whether a deck can take this card as far as guards go: any card but a guard, or a guard while a post is free
    // (counting the slot it would replace as freed).
    bool GuardRoom(List<string> deck, string id, int replacing = -1)
    {
        if (!IsGuard(id)) return true;
        int guards = 0;
        for (int i = 0; i < deck.Count; i++) if (i != replacing && IsGuard(deck[i])) guards++;
        return guards < GuardPosts;
    }

    CardDef Def(string id) => _config.deck.FirstOrDefault(c => c != null && c.id == id);

    // Every deck takes one admiral, its skill always at hand in battle. A deck with none picked takes the first
    // admiral owned.
    public bool IsAdmiral(string id) => Def(id)?.kind == CardKind.Admiral;

    public string Admiral => Officer(_active, Seat.Commander);

    public string Officer(int deck, Seat seat)
    {
        if (deck < 0 || deck >= DeckCount || seat < Seat.Left || seat > Seat.Right) return null;
        if (seat != Seat.Commander) return _supports[deck][seat == Seat.Left ? 0 : 1];
        string picked = _admirals[deck];
        if (!string.IsNullOrEmpty(picked) && Owns(picked) && IsAdmiral(picked)) return picked;
        return _config.deck.FirstOrDefault(c => c != null && c.kind == CardKind.Admiral && Owns(c.id))?.id;
    }

    public void AssignOfficer(Seat seat, string id)
    {
        if (seat < Seat.Left || seat > Seat.Right) return;
        if (seat == Seat.Commander) { SetAdmiral(id); return; }
        if (id != null && (!Owns(id) || !IsAdmiral(id) || id == Admiral || _supports[_active].Contains(id))) return;
        if (Officer(_active, seat) == id || Admiral == null) return;
        _admirals[_active] = Admiral;
        _supports[_active][seat == Seat.Left ? 0 : 1] = id;
        Flush();
    }

    public void SetAdmiral(string id)
    {
        if (string.IsNullOrEmpty(id) || !Owns(id) || !IsAdmiral(id)) return;
        int side = System.Array.IndexOf(_supports[_active], id);
        if (side >= 0) _supports[_active][side] = Admiral;
        _admirals[_active] = id;
        Flush();
    }

    public void ChooseFirstAdmiral(string id)
    {
        if (!IsAdmiral(id)) throw new System.ArgumentException($"Unknown admiral card: {id}", nameof(id));
        if (TutorialDone(OpeningSequence.Id) && Admiral != null) return;
        if (!Owns(id)) _owned[id] = (1, Shards(id));
        _tutorials.Add(OpeningSequence.Id);
        for (int i = 0; i < DeckCount; i++)
            if (string.IsNullOrEmpty(_admirals[i]) && !_supports[i].Contains(id)) _admirals[i] = id;
        SetAdmiral(id);
    }

    // A save from before admirals owns none: it is given the starting one.
    void GiveStarterAdmiral()
    {
        if (Admiral != null) return;
        foreach (var id in _config.starterCards)
            if (IsAdmiral(id) && !Owns(id)) _owned[id] = (1, Shards(id));
    }
    bool IsGuard(string id) => Def(id)?.kind == CardKind.Guard;
    public int Level(string id) => _owned.TryGetValue(id, out var c) ? c.level : 0;
    public int CostOf(CardDef card) => card == null ? 0
        : Mathf.Max(0, card.CostAt(Mathf.Max(1, Level(card.id))) + Mathf.RoundToInt(card.ColorPerk(Color(card.id), PerkKind.Cost)));
    public int Shards(string id) => _owned.TryGetValue(id, out var c) ? c.shards : 0;

    // Stars, raised with the card's shards: 1 once it is had, 0 before.
    readonly Dictionary<string, int> _ranks = new Dictionary<string, int>();
    public int Rank(string id)
    {
        if (!Owns(id)) return 0;
        int start = Mathf.Max(1, Def(id)?.startStars ?? 1);
        return _ranks.TryGetValue(id, out int r) ? Mathf.Max(start, r) : start;
    }

    // The top star a card can reach: the same for every card.
    public int MaxRank(CardDef card) => _config.starShards.Length;

    // The shards a card takes to reach a star (1 up), the same for every card.
    int StarShards(int star) => _config.starShards.Length == 0 ? 0
        : _config.starShards[Mathf.Clamp(star - 1, 0, _config.starShards.Length - 1)];

    // The shards the next star costs, or false at the top.
    public bool NextRankShards(CardDef card, out int shards)
    {
        int rank = Rank(card.id);
        shards = 0;
        if (rank < 1 || rank >= MaxRank(card)) return false;
        shards = StarShards(rank + 1);
        return true;
    }

    public bool CanRankUp(CardDef card) => NextRankShards(card, out int shards) && Shards(card.id) >= shards;

    public void RankUp(CardDef card)
    {
        if (!CanRankUp(card) || !NextRankShards(card, out int shards)) return;
        var c = _owned[card.id];
        _owned[card.id] = (c.level, c.shards - shards);
        _ranks[card.id] = Rank(card.id) + 1;
        Count(GoalStat.RankUps);
        Flush();
    }

    // How much stronger its stars make a card, as a share.
    public float RankStats(CardDef card) => Mathf.Max(0, Rank(card.id) - 1) * _config.rankStats;

    // A card's level goes no higher than the player's.
    public int MaxLevel => PlayerLevel;

    // What the next level costs in Dog Coin, or false at the top or for a card with no levels.
    public bool NextCost(CardDef card, out int coins)
    {
        if (LevelCost(card, out coins) && Level(card.id) < MaxLevel) return true;
        coins = 0;
        return false;
    }

    // What the next level costs whatever the player's level, or false for a card with no levels.
    public bool LevelCost(CardDef card, out int coins)
    {
        int level = Level(card.id);
        coins = 0;
        if (card.kind == CardKind.Guard || level < 1 || _config.levelCoins.Length == 0) return false;
        coins = _config.levelCoins[Mathf.Min(level - 1, _config.levelCoins.Length - 1)];
        return true;
    }

    // Something to do with the card now: unlock it, raise its level or its star.
    public bool Actionable(CardDef card) => CanUnlock(card) || CanUpgrade(card) || CanRankUp(card);

    // Any card in the game the player can do something with right now.
    public bool AnyActionable() => _config.deck.Any(c => c != null && Actionable(c));

    public bool CanUpgrade(CardDef card) => NextCost(card, out int coins) && DogCoins >= coins;

    public void Upgrade(CardDef card)
    {
        if (!CanUpgrade(card) || !NextCost(card, out int coins)) return;
        var c = _owned[card.id];
        _owned[card.id] = (c.level + 1, c.shards);
        DogCoins -= coins;
        Count(GoalStat.CardUpgrades);
        Flush();
    }

    // In the deck or out of it; a full deck takes no more.
    public bool InDeck(string id) => Current.Contains(id) || id == Admiral;

    public bool CanSwapInto(int slot, string id) => slot >= 0 && slot < Current.Count &&
        Owns(id) && CanEquipCard(Def(id)) && !InDeck(id) && GuardRoom(Current, id, slot);

    // Put a card into the deck in place of the one in a slot; the one it replaces goes back to the collection.
    public void Swap(int slot, string id)
    {
        if (IsAdmiral(id)) { SetAdmiral(id); return; }
        if (!Owns(id) || !CanEquipCard(Def(id)) || InDeck(id) || slot < 0 || !GuardRoom(Current, id, slot)) return;
        if (slot < Current.Count) Current[slot] = id;
        else if (Current.Count < DeckSize) Current.Add(id);
        else return;
        Flush();
    }

    // A deck card moved to another slot: it trades places with the card there, or goes last when the slot is empty.
    public void MoveInDeck(int from, int to)
    {
        if (from < 0 || from >= Current.Count || to < 0 || to == from) return;
        if (to >= Current.Count)
        {
            var id = Current[from];
            Current.RemoveAt(from);
            Current.Add(id);
        }
        else (Current[from], Current[to]) = (Current[to], Current[from]);
        Flush();
    }

    public float AverageCost(CardBattleConfig config)
    {
        if (Current.Count == 0) return 0f;
        float sum = 0f;
        foreach (var id in Current)
            foreach (var c in config.deck)
                if (c != null && c.id == id) sum += CostOf(c);
        return sum / Current.Count;
    }

    public void ToggleDeck(string id)
    {
        if (IsAdmiral(id)) { SetAdmiral(id); return; }
        if (Current.Remove(id)) { Flush(); return; }
        if (!Owns(id) || !CanEquipCard(Def(id)) || Current.Count >= DeckSize || !GuardRoom(Current, id)) return;
        Current.Add(id);
        Flush();
    }

    // A match's reward: Dog Coin, far more for a level's first win, which also gives Gems (how many: gems).
    public int Reward(bool won, bool firstWin, out int gems)
    {
        int dogCoins = !won ? _config.lossDogCoins : firstWin ? _config.firstWinDogCoins : _config.winDogCoins;
        DogCoins += dogCoins;
        gems = firstWin ? _config.firstWinGems : 0;
        Gems += gems;
        Flush();
        return dogCoins;
    }

    // Levels: how many are open, from the first; winning the last open one opens the next, up to the stage's end.
    public int OpenLevels { get; private set; } = 1;
    public bool LevelOpen(int level) => level >= 0 && level < OpenLevels;

    public bool CompleteLevel(int level, int stageSize)
    {
        if (level != OpenLevels - 1 || OpenLevels >= stageSize) return false;
        OpenLevels++;
        Flush();
        return true;
    }

    // A card given outright: owned from now on, and into the deck when there is room. False when it was owned
    // already.
    public bool Grant(string id)
    {
        bool fresh = !Owns(id);
        if (fresh) _owned[id] = (1, Shards(id));
        if (!CanEquipCard(Def(id))) { Flush(); return fresh; }
        if (!Current.Contains(id) && Current.Count < DeckSize && GuardRoom(Current, id)) Current.Add(id);
        Flush();
        return fresh;
    }

    // Test cheats, from the home screen's debug strip.
    public void DebugAddCoins(int coins) { DogCoins += coins; Flush(); }
    public void DebugAddGems(int gems) { Gems += gems; Flush(); }

    // Test cheats, from the editor's card window: one card's shards, and one card had outright.
    public void DebugAddShards(string id, int shards) { AddShards(id, shards); Flush(); }

    public void DebugRankUp(CardDef card)
    {
        if (!Owns(card.id) || Rank(card.id) >= MaxRank(card)) return;
        _ranks[card.id] = Rank(card.id) + 1;
        Flush();
    }

    public void DebugUnlock(string id)
    {
        if (Owns(id)) return;
        _owned[id] = (1, Shards(id));
        Flush();
    }

    // One card a chest gave: how many shards of it, and whether the player does not have it yet.
    public struct ChestDrop
    {
        public string id;
        public int shards;
        public bool fresh;
    }

    // When each chest is next free, as UTC ticks; a chest never opened is free now.
    readonly Dictionary<string, long> _chestFreeAt = new Dictionary<string, long>();

    public System.TimeSpan ChestWait(ChestDef chest)
    {
        if (chest == null || !_chestFreeAt.TryGetValue(chest.id, out long at)) return System.TimeSpan.Zero;
        var left = new System.DateTime(at, System.DateTimeKind.Utc) - System.DateTime.UtcNow;
        return left > System.TimeSpan.Zero ? left : System.TimeSpan.Zero;
    }

    public bool ChestReady(ChestDef chest) => chest != null && ChestWait(chest) <= System.TimeSpan.Zero;
    public bool CanOpenChest(ChestDef chest) => ChestReady(chest) || chest != null && Gems >= chest.gemPrice;

    // Opened: free when its time has come (which starts the wait again), else for its gem price (the wait runs on).
    // It gives so many cards, each one shard of a random card of a start star rolled from the chest's chances (1 star
    // when that star has none), out of the cards that chest holds (ChestPool). Null when it can be neither.
    public List<ChestDrop> OpenChest(ChestDef chest)
    {
        if (!CanOpenChest(chest)) return null;
        if (ChestReady(chest)) _chestFreeAt[chest.id] = System.DateTime.UtcNow.AddHours(chest.freeEveryHours).Ticks;
        else Gems -= chest.gemPrice;
        var drops = FirstChestDue ? FirstChest() : Roll(chest);
        Count(GoalStat.ChestsOpened);
        Flush();
        return drops;
    }

    // The lucky wheel: so many free spins a day, then so many for watching an ad; counts start over each local day.
    int _wheelDay, _wheelFree, _wheelAds;

    void WheelToday()
    {
        if (_wheelDay == Today) return;
        _wheelDay = Today;
        _wheelFree = _wheelAds = 0;
    }

    public int WheelFreeLeft { get { WheelToday(); return Mathf.Max(0, _config.wheelFreePerDay - _wheelFree); } }
    public int WheelAdsLeft { get { WheelToday(); return Mathf.Max(0, _config.wheelAdsPerDay - _wheelAds); } }

    // A spin, free while there is one left, else paid for by an ad already watched: the slice it stops on, its
    // prize given, and for a card prize the card. Slice -1 when there is no spin of that kind left.
    public (int slice, string card) SpinWheel(bool byAd)
    {
        if (_config.wheel.Length == 0 || (byAd ? WheelAdsLeft : WheelFreeLeft) <= 0) return (-1, null);
        if (byAd) _wheelAds++; else _wheelFree++;
        float total = 0f;
        foreach (var w in _config.wheel) total += w.weight;
        float roll = Random.value * total;
        int slice = _config.wheel.Length - 1;
        for (int i = 0; i < _config.wheel.Length; i++)
        {
            if (roll < _config.wheel[i].weight) { slice = i; break; }
            roll -= _config.wheel[i].weight;
        }
        string card = Give(_config.wheel[slice].prize);
        Count(GoalStat.WheelSpins);
        Flush();
        return (slice, card);
    }

    // The daily login board: a cycle of the config's days, one to a calendar day from the local day it started. A
    // day not come in on is lost. Past its last day a new cycle starts the next time the player comes in, with a new
    // featured card.
    long _loginStart;      // the local day the cycle started, as ticks; 0 before the first
    int _loginClaimed;     // a bit for each day of the cycle claimed
    string _loginCard;     // the cycle's featured card

    void LoginCycle()
    {
        int days = _config.loginDays.Length;
        if (days == 0) return;
        int since = _loginStart == 0 ? -1 : (System.DateTime.Today - new System.DateTime(_loginStart)).Days;
        if (since >= 0 && since < days) return;
        _loginStart = System.DateTime.Today.Ticks;
        _loginClaimed = 0;
        _loginCard = RollFeatured(_loginCard);
        // Kept at once, without a Changed: this runs while the screens read the board.
        _save.Save(SaveKey);
    }

    string RollFeatured(string last)
    {
        var pool = _config.loginFeatured.Where(id => Def(id) != null && id != last).ToList();
        if (pool.Count == 0) pool = _config.loginFeatured.Where(id => Def(id) != null).ToList();
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    // Today's day of the cycle, from 0.
    public int LoginDay
    {
        get
        {
            LoginCycle();
            return _loginStart == 0 ? 0 : (System.DateTime.Today - new System.DateTime(_loginStart)).Days;
        }
    }

    public string LoginCard { get { LoginCycle(); return _loginCard; } }
    public bool LoginClaimed(int day) => (_loginClaimed & (1 << day)) != 0;
    public bool LoginReady => _config.loginDays.Length > 0 && !LoginClaimed(LoginDay);

    // A day's prize, a card prize with no card naming the cycle's featured one.
    public Prize LoginPrize(int day)
    {
        var prize = _config.loginDays[day];
        if (prize.kind == PrizeKind.Card && string.IsNullOrEmpty(prize.card)) prize.card = LoginCard;
        return prize;
    }

    // Test cheats, from the editor's daily window: the login cycle moved on so many days as if they had passed
    // (unclaimed ones lost), a new cycle at once, and the wheel's spins for today back.
    public void DebugLoginDays(int days)
    {
        LoginCycle();
        _loginStart -= System.TimeSpan.FromDays(days).Ticks;
        LoginCycle();
        Flush();
    }

    public void DebugLoginNewCycle()
    {
        _loginStart = 0;
        LoginCycle();
        Flush();
    }

    // Test cheat, from the editor's card window: XP as if won.
    public void DebugAddXp(int xp) => AddXp(xp);

    public void DebugWheelReset()
    {
        _wheelDay = 0;
        WheelToday();
        Flush();
    }

    // Items, and each card's color: how many of each item are held, and for each card the color it has reached and
    // which of the slots toward the next are filled (a bit each).
    readonly Dictionary<string, int> _items = new Dictionary<string, int>();
    readonly Dictionary<string, (int color, int slots)> _gear = new Dictionary<string, (int, int)>();

    public static readonly string[] ColorNames = { "White", "Green", "Blue", "Purple", "Orange", "Red" };

    public ItemDef Item(string id) => System.Array.Find(_config.items, i => i != null && i.id == id);
    public int Items(string id) => _items.TryGetValue(id, out int n) ? n : 0;
    public int Color(string card) => _gear.TryGetValue(card, out var g) ? g.color : 0;
    public bool Slotted(string card, int slot) => _gear.TryGetValue(card, out var g) && (g.slots & (1 << slot)) != 0;

    // The step toward a card's next color, or null at its last.
    public ColorStep NextColor(CardDef card)
    {
        int color = Color(card.id);
        return card.colors != null && color < card.colors.Length ? card.colors[color] : null;
    }

    public void AddItem(string id, int count = 1)
    {
        if (Item(id) == null || count <= 0) return;
        _items[id] = Items(id) + count;
    }

    public bool CanSlot(CardDef card, int slot)
    {
        var step = NextColor(card);
        return Owns(card.id) && step != null && slot < step.items.Length && !Slotted(card.id, slot)
               && Items(step.items[slot]) > 0;
    }

    public void Slot(CardDef card, int slot)
    {
        if (!CanSlot(card, slot)) return;
        var step = NextColor(card);
        _items[step.items[slot]] = Items(step.items[slot]) - 1;
        var g = _gear.TryGetValue(card.id, out var had) ? had : (0, 0);
        _gear[card.id] = (g.Item1, g.Item2 | 1 << slot);
        Flush();
    }

    public bool CanPromote(CardDef card)
    {
        var step = NextColor(card);
        if (step == null || step.items.Length == 0) return false;
        for (int s = 0; s < step.items.Length; s++) if (!Slotted(card.id, s)) return false;
        return true;
    }

    // All its slots full: up a color, the slots emptied for the next.
    public void Promote(CardDef card)
    {
        if (!CanPromote(card)) return;
        _gear[card.id] = (Color(card.id) + 1, 0);
        Count(GoalStat.ColorsUp);
        Flush();
    }

    public bool CanCraft(string id)
    {
        var item = Item(id);
        if (item == null || item.recipe == null || item.recipe.Length == 0 || DogCoins < item.recipeCoins) return false;
        foreach (var part in item.recipe) if (Items(part.item) < part.count) return false;
        return true;
    }

    public void Craft(string id)
    {
        if (!CanCraft(id)) return;
        var item = Item(id);
        foreach (var part in item.recipe) _items[part.item] = Items(part.item) - part.count;
        DogCoins -= item.recipeCoins;
        AddItem(id);
        Count(GoalStat.ItemsCrafted);
        Flush();
    }

    // How much stronger a card's troops are for its colors and the items slotted toward the next, as a share.
    public float GearStats(CardDef card)
    {
        int color = Color(card.id);
        float share = color * _config.colorStats;
        var step = NextColor(card);
        if (step != null)
            for (int s = 0; s < step.items.Length; s++)
                if (Slotted(card.id, s)) share += Item(step.items[s])?.stats ?? 0f;
        return share;
    }

    // A win's items: each of the level's drops rolls its chance, every one twice on the level's first win.
    public List<string> DropItems(LevelDef level, bool firstWin)
    {
        var got = new List<string>();
        if (level?.itemDrops == null || level.itemDrops.Length == 0) return got;
        for (int roll = 0; roll < (firstWin ? 2 : 1); roll++)
            foreach (var drop in level.itemDrops)
            {
                if (Item(drop.item) == null || Random.value >= drop.chance) continue;
                AddItem(drop.item);
                got.Add(drop.item);
            }
        Flush();
        return got;
    }

    public void DebugAllItems(int count)
    {
        foreach (var item in _config.items) if (item != null) AddItem(item.id, count);
        Flush();
    }

    // Energy: what winning a level costs. It comes back one at a time while under the top; a level up, a refill
    // bought or one for an ad gives it, a level up even past the top.
    int _energy = -1;     // as last counted, at _energyAt; below 0 before the first count (a fresh save: full)
    long _energyAt;       // UTC ticks

    public int EnergyMax => _config.energyMax + _config.energyMaxPerLevel * Mathf.Max(0, PlayerLevel - 1);

    public int Energy
    {
        get
        {
            long now = System.DateTime.UtcNow.Ticks;
            if (_energy < 0) { _energy = EnergyMax; _energyAt = now; }
            if (_energy >= EnergyMax) { _energyAt = now; return _energy; }
            long step = System.TimeSpan.FromSeconds(_config.energySeconds).Ticks;
            long back = (now - _energyAt) / step;
            if (back > 0)
            {
                _energy = (int)Mathf.Min(EnergyMax, _energy + back);
                _energyAt = _energy >= EnergyMax ? now : _energyAt + back * step;
            }
            return _energy;
        }
    }

    // Seconds until the next energy comes back; 0 at the top.
    public float NextEnergyIn
    {
        get
        {
            if (Energy >= EnergyMax) return 0f;
            float since = (float)System.TimeSpan.FromTicks(System.DateTime.UtcNow.Ticks - _energyAt).TotalSeconds;
            return Mathf.Max(0f, _config.energySeconds - since);
        }
    }

    public int EnergyCost(int level) =>
        level >= 0 && level < _config.levels.Length && _config.levels[level].mode == LevelMode.Boss
            ? _config.bossLevelEnergy : _config.levelEnergy;

    public bool CanAffordLevel(int level) => Energy >= EnergyCost(level);

    public void SpendEnergy(int amount)
    {
        bool wasFull = Energy >= EnergyMax;
        _energy = Mathf.Max(0, Energy - amount);
        if (wasFull && _energy < EnergyMax) _energyAt = System.DateTime.UtcNow.Ticks;
        Flush();
    }

    void FillEnergy()
    {
        _energy = Mathf.Max(Energy, EnergyMax);
        _energyAt = System.DateTime.UtcNow.Ticks;
    }

    // Gem purchases fill to capacity. Ads add a fixed amount, even past capacity.
    int _refillDay, _refillsBought, _refillAds;

    public int RefillAdReward => _config.energyAdReward;
    public int RefillAdsDaily => _config.energyAdsPerDay;
    public IReadOnlyList<int> RefillPrices => _config.energyRefillGems;
    public int RefillTier { get { RefillsToday(); return Mathf.Min(_refillsBought, RefillPrices.Count - 1); } }

    void RefillsToday()
    {
        if (_refillDay == Today) return;
        _refillDay = Today;
        _refillsBought = _refillAds = 0;
    }

    public int RefillGems
    {
        get
        {
            int tier = RefillTier;
            return tier < 0 ? 0 : RefillPrices[tier];
        }
    }

    public int RefillAdsLeft { get { RefillsToday(); return Mathf.Max(0, _config.energyAdsPerDay - _refillAds); } }

    public bool BuyRefill()
    {
        int price = RefillGems;
        if (Energy >= EnergyMax || RefillTier < 0 || price < 0 || Gems < price) return false;
        Gems -= price;
        _refillsBought++;
        FillEnergy();
        Flush();
        return true;
    }

    // An ad watched to the end: a refill, counted against today's.
    public bool AdRefill() => Energy < EnergyMax && CompleteRefillAd();

    // A view begun below capacity still earns its reward if natural recovery finishes during playback.
    internal bool CompleteRefillAd()
    {
        if (RefillAdsLeft <= 0) return false;
        _refillAds++;
        _energy = Energy + RefillAdReward;
        Count(GoalStat.AdsWatched);
        Flush();
        return true;
    }

    // Stars: the best a level has been won with, by how much of its health the base kept.
    readonly Dictionary<int, int> _stars = new Dictionary<int, int>();

    public int Stars(int level) => _stars.TryGetValue(level, out int s) ? s : 0;

    public int StarsFor(float baseHealth) =>
        baseHealth >= 0.999f ? 3 : baseHealth >= _config.twoStarBaseHealth ? 2 : 1;

    public void RecordStars(int level, int stars)
    {
        if (stars <= Stars(level)) return;
        _stars[level] = stars;
        Flush();
    }

    // A level won with three stars may be skipped: its energy paid and a win's reward given at once, no match.
    public bool CanSkip(int level) => Stars(level) >= 3 && CanAffordLevel(level);

    public (int dogCoins, int xp, int levels) Skip(int level, List<(Prize prize, string card)> rewards, List<string> items)
    {
        if (!CanSkip(level)) return default;
        SpendEnergy(EnergyCost(level));
        int coins = Reward(true, false, out _);
        int levels = AddXp(_config.winXp, rewards);
        items.AddRange(DropItems(_config.levels[level], false));
        Count(GoalStat.Skips);
        Count(GoalStat.Wins);
        Flush();
        return (coins, _config.winXp, levels);
    }

    public void DebugEnergy(int add)
    {
        _energy = Mathf.Max(0, Energy + add);
        _energyAt = System.DateTime.UtcNow.Ticks;
        Flush();
    }

    public void DebugRefillsReset()
    {
        _refillDay = 0;
        RefillsToday();
        Flush();
    }

    public void DebugThreeStars()
    {
        for (int i = 0; i < OpenLevels - 1; i++) _stars[i] = 3;
        Flush();
    }

    // Gems for watching ads: so many ads a day pay, the count starting over each local day.
    int _adGemsDay, _adGemsWatched;

    void AdGemsToday()
    {
        if (_adGemsDay == Today) return;
        _adGemsDay = Today;
        _adGemsWatched = 0;
    }

    public int AdGemsLeft { get { AdGemsToday(); return Mathf.Max(0, _config.adGemsPerDay - _adGemsWatched); } }

    // An ad watched to the end: its gems given, counted against today's. 0 when none are left today.
    public int ClaimAdGems()
    {
        if (AdGemsLeft <= 0) return 0;
        _adGemsWatched++;
        Gems += _config.adGems;
        Count(GoalStat.AdsWatched);
        Flush();
        return _config.adGems;
    }

    public void DebugAdGemsReset()
    {
        _adGemsDay = 0;
        AdGemsToday();
        Flush();
    }

    // Today's prize claimed and given. The card for a card prize.
    public string ClaimLogin()
    {
        if (!LoginReady) return null;
        int day = LoginDay;
        string card = Give(LoginPrize(day));
        _loginClaimed |= 1 << day;
        Flush();
        return card;
    }

    static int Today => System.DateTime.Now.Year * 10000 + System.DateTime.Now.Month * 100 + System.DateTime.Now.Day;

    // A prize given from outside (a level's first win): counted in and kept. The card for a card prize.
    public string GivePrize(Prize prize)
    {
        string card = Give(prize);
        Flush();
        return card;
    }

    // A prize counted in; for a card prize, the card it gave.
    string Give(Prize prize)
    {
        switch (prize.kind)
        {
            case PrizeKind.DogCoin: DogCoins += prize.amount; return null;
            case PrizeKind.Gems: Gems += prize.amount; return null;
            case PrizeKind.Chest: for (int i = 0; i < prize.amount; i++) _stored.Add(prize.chest); return null;
            case PrizeKind.Card:
                if (Def(prize.card) == null) return null;
                AddShards(prize.card, prize.amount);
                return prize.card;
            default:
                var pool = CommonPool(prize.stars);
                if (pool.Count == 0) pool = CommonPool(1);
                if (pool.Count == 0) return null;
                string card = pool[Random.Range(0, pool.Count)].id;
                AddShards(card, prize.amount);
                return card;
        }
    }

    // The common pool's cards of one start star the player's level lets out.
    List<CardDef> CommonPool(int stars) => _config.deck
        .Where(c => c != null && c.inChests && c.startStars == stars && c.RollableAt(PlayerLevel)).ToList();

    public ChestDef BundleChest(ShopBundle bundle) => _config.chests.FirstOrDefault(c => c != null && c.id == bundle.chest);
    public bool CanBuyBundle(ShopBundle bundle) => bundle != null && BundleChest(bundle) != null && Gems >= bundle.gemPrice;

    // A shop bundle: its chests opened all at once for its gem price, and as many cards of its guaranteed start star
    // added as the rolls fell short of. Every card it gave, shards added up; null when it cannot be bought.
    public List<ChestDrop> BuyBundle(ShopBundle bundle)
    {
        if (!CanBuyBundle(bundle)) return null;
        var chest = BundleChest(bundle);
        Gems -= bundle.gemPrice;
        var drops = new List<ChestDrop>();
        void Add(string id, int shards)
        {
            int at = drops.FindIndex(d => d.id == id);
            if (at >= 0) { var d = drops[at]; d.shards += shards; drops[at] = d; }
            else drops.Add(new ChestDrop { id = id, shards = shards, fresh = !Owns(id) });
        }
        for (int i = 0; i < bundle.count; i++)
            foreach (var d in Roll(chest)) Add(d.id, d.shards);

        int missing = bundle.guaranteedCount - drops.Where(d => Def(d.id)?.startStars == bundle.guaranteedStars).Sum(d => d.shards);
        var pool = ChestPool(chest, bundle.guaranteedStars);
        if (missing > 0 && pool.Count == 0)
            Debug.LogError($"[CardCollection] bundle '{bundle.id}' guarantees {bundle.guaranteedStars}-star cards but chest '{chest.id}' holds none at player level {PlayerLevel}.");
        for (int i = 0; i < missing && pool.Count > 0; i++)
        {
            string id = pool[Random.Range(0, pool.Count)].id;
            AddShards(id, 1);
            Add(id, 1);
        }
        Flush();
        return drops;
    }

    // Chests won and not opened yet, by id, oldest first: kept until the player opens them, one at a time.
    readonly List<string> _stored = new List<string>();
    public int StoredChests => _stored.Count;

    public void StoreChest(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        _stored.Add(id);
        Flush();
    }

    // The oldest stored chest, opened: what it is and what it gave; null when there is none.
    public (ChestDef chest, List<ChestDrop> drops)? OpenStored()
    {
        while (_stored.Count > 0)
        {
            var chest = _config.chests.FirstOrDefault(c => c != null && c.id == _stored[0]);
            _stored.RemoveAt(0);
            if (chest == null) continue;
            var drops = Roll(chest);
            Count(GoalStat.ChestsOpened);
            Flush();
            return (chest, drops);
        }
        Flush();
        return null;
    }

    // What a chest gives, counted into the collection.
    // The first shop chest opened gives the config's first card, and only it: unlocked and put in the deck.
    public bool FirstChestDue => !string.IsNullOrEmpty(_config.firstChestCard) && Def(_config.firstChestCard) != null
                                 && !Owns(_config.firstChestCard) && !TutorialDone(FirstChestTutorial.Id);

    List<ChestDrop> FirstChest()
    {
        string id = _config.firstChestCard;
        int shards = UnlockShards(Def(id));
        AddShards(id, shards);
        Grant(id);
        MarkTutorial(FirstChestTutorial.Id);
        return new List<ChestDrop> { new ChestDrop { id = id, shards = shards, fresh = true } };
    }

    List<ChestDrop> Roll(ChestDef chest)
    {
        var drops = new List<ChestDrop>();
        for (int i = 0; i < chest.cards; i++)
        {
            var pool = ChestPool(chest, RollStars(chest));
            if (pool.Count == 0) pool = ChestPool(chest, 1);
            if (pool.Count == 0) continue;
            string id = pool[Random.Range(0, pool.Count)].id;
            int at = drops.FindIndex(d => d.id == id);
            if (at >= 0) { var d = drops[at]; d.shards++; drops[at] = d; }
            else drops.Add(new ChestDrop { id = id, shards = 1, fresh = !Owns(id) });
        }
        foreach (var d in drops) AddShards(d.id, d.shards);
        return drops;
    }

    // The cards a chest can give of one start star: the common pool if it draws from it, and its own Include, less its
    // Exclude, none above the player's level.
    List<CardDef> ChestPool(ChestDef chest, int stars) => _config.deck
        .Where(c => c != null && c.startStars == stars && c.RollableAt(PlayerLevel)
                    && (chest.commonPool && c.inChests || System.Array.IndexOf(chest.include, c.id) >= 0)
                    && System.Array.IndexOf(chest.exclude, c.id) < 0)
        .ToList();

    static int RollStars(ChestDef chest)
    {
        float total = 0f;
        foreach (var r in chest.starChances) total += r.chance;
        float roll = Random.value * total;
        foreach (var r in chest.starChances)
        {
            if (roll < r.chance) return r.stars;
            roll -= r.chance;
        }
        return 1;
    }

    // A card not had yet, with enough of its shards saved: bought with them and Dog Coin, at level 1 and its start
    // star. The shards are that star's.
    public int UnlockShards(CardDef card) => StarShards(card != null ? card.startStars : 1);

    public bool CanUnlock(CardDef card) =>
        card != null && !Owns(card.id) && Shards(card.id) >= UnlockShards(card) && DogCoins >= _config.unlockCoins;

    // Test cheat: the chest opened whatever its timer, which it leaves as it was.
    public List<ChestDrop> DebugOpenChest(ChestDef chest)
    {
        if (chest == null) return null;
        bool had = _chestFreeAt.TryGetValue(chest.id, out long at);
        _chestFreeAt.Remove(chest.id);
        var drops = OpenChest(chest);
        if (had) _chestFreeAt[chest.id] = at; else _chestFreeAt.Remove(chest.id);
        Flush();
        return drops;
    }

    public void Unlock(CardDef card)
    {
        if (!CanUnlock(card)) return;
        _owned[card.id] = (1, Shards(card.id) - UnlockShards(card));
        DogCoins -= _config.unlockCoins;
        Flush();
    }

    public void DebugShardsAll(int shards)
    {
        foreach (var c in _config.deck) if (c != null && c.kind != CardKind.Guard) AddShards(c.id, shards);
        Flush();
    }

    public void DebugOpenAllLevels()
    {
        OpenLevels = Mathf.Max(OpenLevels, _config.stageSize);
        Flush();
    }

    public void DebugUnlockAll()
    {
        foreach (var c in _config.deck) if (c != null && !Owns(c.id)) _owned[c.id] = (1, Shards(c.id));
        Flush();
    }

    public void DebugReset()
    {
        Load(new SaveBag());
        DogCoins = 0;
        Gems = 0;
        Flush();
    }

    // Shards of a card not had yet are kept toward unlocking it (level 0).
    void AddShards(string id, int count)
    {
        var c = _owned.TryGetValue(id, out var have) ? have : (0, 0);
        _owned[id] = (c.Item1, c.Item2 + Mathf.Max(0, count));
    }

    // Anything changed: written to disk at once, and told to whatever shows it.
    public event System.Action Changed;

    void Flush()
    {
        _save.Save(SaveKey);
        Changed?.Invoke();
    }

    // Kept as plain text so it reads back the same whatever the serializer makes of nested objects:
    // "id:level:shards" joined by ';', each deck's ids joined by ',' and the decks by '|'.
    public void Save(SaveBag bag)
    {
        bag.Set("coins", DogCoins);
        bag.Set("gems", Gems);
        bag.Set("owned", string.Join(";", _owned.Select(o => $"{o.Key}:{o.Value.level}:{o.Value.shards}")));
        bag.Set("decks", string.Join("|", _decks.Select(d => string.Join(",", d))));
        if (_legacyDecks != null) bag.Set("legacyDecks", _legacyDecks);
        bag.Set("activeDeck", _active);
        bag.Set("admirals", string.Join("|", _admirals));
        bag.Set("admiralSupports", string.Join("|", _supports.Select(pair => string.Join(",", pair))));
        bag.Set("chests", string.Join(";", _chestFreeAt.Select(c => $"{c.Key}:{c.Value}")));
        bag.Set("stored", string.Join(",", _stored));
        bag.Set("levels", OpenLevels);
        bag.Set("player", PlayerLevel);
        bag.Set("levelShown", LevelShown);
        bag.Set("tutorials", string.Join(",", _tutorials));
        bag.Set("xp", Xp);
        bag.Set("slots", _slotsOpened);
        bag.Set("wheel", $"{_wheelDay}:{_wheelFree}:{_wheelAds}");
        bag.Set("adGems", $"{_adGemsDay}:{_adGemsWatched}");
        bag.Set("energy", $"{_energy}:{_energyAt}");
        bag.Set("items", string.Join(";", _items.Select(i => $"{i.Key}:{i.Value}")));
        bag.Set("gear", string.Join(";", _gear.Select(g => $"{g.Key}:{g.Value.color}:{g.Value.slots}")));
        bag.Set("ranks", string.Join(";", _ranks.Select(r => $"{r.Key}:{r.Value}")));
        bag.Set("refills", $"{_refillDay}:{_refillsBought}:{_refillAds}");
        bag.Set("stars", string.Join(";", _stars.Select(s => $"{s.Key}:{s.Value}")));
        bag.Set("login", $"{_loginStart}:{_loginClaimed}:{_loginCard}");
        SaveGoals(bag);
    }

    // Cards renamed since a save may have been written: every id in it, whatever list it stands in, takes the new name.
    static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>
    {
        ["admiral"] = "AdmiralChief", ["admiralBang"] = "AdmiralBang", ["admiralFrost"] = "AdmiralFrost",
    };

    static void Rename(SaveBag bag)
    {
        foreach (var entry in bag.ToList())
            if (entry.Value is string text)
                bag.Set(entry.Key, Regex.Replace(text, @"\w+", m => Renamed.TryGetValue(m.Value, out var now) ? now : m.Value));
    }

    public void Load(SaveBag bag)
    {
        Rename(bag);
        _owned.Clear();
        ResetDecks();
        _chestFreeAt.Clear();
        _stored.Clear();
        foreach (var id in bag.Get("stored", "").Split(','))
            if (!string.IsNullOrEmpty(id)) _stored.Add(id);
        foreach (var entry in bag.Get("chests", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && long.TryParse(p[1], out long at)) _chestFreeAt[p[0]] = at;
        }
        OpenLevels = Mathf.Max(1, bag.Get("levels", 1));
        PlayerLevel = Mathf.Max(1, bag.Get("player", 1));
        LevelShown = Mathf.Clamp(bag.Get("levelShown", PlayerLevel), 1, PlayerLevel);
        _tutorials.Clear();
        foreach (var id in bag.Get("tutorials", "").Split(','))
            if (!string.IsNullOrEmpty(id)) _tutorials.Add(id);
        Xp = Mathf.Max(0, bag.Get("xp", 0));
        _slotsOpened = Mathf.Clamp(bag.Get("slots", 0), 0, _config.deckSlots.Length);
        var wheel = bag.Get("wheel", "").Split(':');
        _wheelDay = _wheelFree = _wheelAds = 0;
        if (wheel.Length == 3 && int.TryParse(wheel[0], out int day) && int.TryParse(wheel[1], out int free) &&
            int.TryParse(wheel[2], out int ads))
            (_wheelDay, _wheelFree, _wheelAds) = (day, free, ads);
        var adGems = bag.Get("adGems", "").Split(':');
        _adGemsDay = _adGemsWatched = 0;
        if (adGems.Length == 2 && int.TryParse(adGems[0], out int adDay) && int.TryParse(adGems[1], out int watched))
            (_adGemsDay, _adGemsWatched) = (adDay, watched);
        _items.Clear();
        foreach (var entry in bag.Get("items", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && int.TryParse(p[1], out int n) && n > 0) _items[p[0]] = n;
        }
        _ranks.Clear();
        foreach (var entry in bag.Get("ranks", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && int.TryParse(p[1], out int r)) _ranks[p[0]] = r;
        }
        _gear.Clear();
        foreach (var entry in bag.Get("gear", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 3 && int.TryParse(p[1], out int c) && int.TryParse(p[2], out int sl)) _gear[p[0]] = (c, sl);
        }
        var energy = bag.Get("energy", "").Split(':');
        _energy = -1;
        _energyAt = 0;
        if (energy.Length == 2 && int.TryParse(energy[0], out int held) && long.TryParse(energy[1], out long at2))
            (_energy, _energyAt) = (held, at2);
        var refills = bag.Get("refills", "").Split(':');
        _refillDay = _refillsBought = _refillAds = 0;
        if (refills.Length == 3 && int.TryParse(refills[0], out int rDay) && int.TryParse(refills[1], out int bought)
            && int.TryParse(refills[2], out int rAds))
            (_refillDay, _refillsBought, _refillAds) = (rDay, bought, rAds);
        _stars.Clear();
        foreach (var entry in bag.Get("stars", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && int.TryParse(p[0], out int lv) && int.TryParse(p[1], out int st)) _stars[lv] = st;
        }
        var login = bag.Get("login", "").Split(':');
        _loginStart = 0;
        _loginClaimed = 0;
        _loginCard = null;
        if (login.Length == 3 && long.TryParse(login[0], out long start) && int.TryParse(login[1], out int claimed))
            (_loginStart, _loginClaimed, _loginCard) = (start, claimed, login[2]);
        LoadGoals(bag);
        DogCoins = bag.Get("coins", 0);
        Gems = bag.Get("gems", 0);
        string owned = bag.Get("owned", "");
        _legacyDecks = bag.Get("legacyDecks", "");
        if (string.IsNullOrEmpty(owned))
        {
            foreach (var id in _config.starterCards)
            {
                if (IsAdmiral(id)) continue;
                _owned[id] = (1, 0);
                if (CanEquipCard(Def(id)) && Current.Count < DeckSize) Current.Add(id);
            }
            if (TutorialDone(IntroScript.Id) || LevelOpen(1)) GiveStarterAdmiral();
            return;
        }
        foreach (var entry in owned.Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 3 && int.TryParse(p[1], out int level) && int.TryParse(p[2], out int shards))
                _owned[p[0]] = (level, shards);
        }
        // A save from before there were several decks keeps its one deck as the first.
        var previous = bag.Get("decks", bag.Get("deck", ""));
        var saved = previous.Split('|');
        for (int d = 0; d < saved.Length && d < _decks.Count; d++)
            foreach (var id in saved[d].Split(','))
            {
                if (!Owns(id) || _decks[d].Contains(id)) continue;
                if (CanEquipCard(Def(id)) && _decks[d].Count < DeckSize && GuardRoom(_decks[d], id))
                    _decks[d].Add(id);
                else if (ActionsOnly && string.IsNullOrEmpty(_legacyDecks)) _legacyDecks = previous;
            }
        _active = Mathf.Clamp(bag.Get("activeDeck", 0), 0, _decks.Count - 1);
        var admirals = bag.Get("admirals", "").Split('|');
        for (int d = 0; d < admirals.Length && d < _admirals.Count; d++) _admirals[d] = admirals[d];
        if (TutorialDone(IntroScript.Id) || LevelOpen(1)) GiveStarterAdmiral();
        // Pin legacy fallback choices before another card unlock can change their order.
        for (int i = 0; i < DeckCount; i++) _admirals[i] = Officer(i, Seat.Commander) ?? "";
        var supports = bag.Get("admiralSupports", "").Split('|');
        for (int preset = 0; preset < DeckCount && preset < supports.Length; preset++)
        {
            var pair = supports[preset].Split(',');
            for (int index = 0; index < 2 && index < pair.Length; index++)
            {
                var id = pair[index];
                if (Owns(id) && IsAdmiral(id) && id != Officer(preset, Seat.Commander) && !_supports[preset].Contains(id))
                    _supports[preset][index] = id;
            }
        }
        // A save from before guards went in the deck: its guard slots' cards join the active deck where there is room.
        foreach (var id in bag.Get("guards", "").Split(','))
            if (Owns(id) && CanEquipCard(Def(id)) && !Current.Contains(id) && Current.Count < DeckSize && GuardRoom(Current, id)) Current.Add(id);
    }
}
