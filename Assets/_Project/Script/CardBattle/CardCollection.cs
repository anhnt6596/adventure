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
        for (int i = 0; i < Mathf.Max(1, _config.deckPresets); i++)
        {
            _decks.Add(new List<string>());
            _admirals.Add("");
        }
        _active = 0;
    }
    public bool ActionsOnly => _config.actionDeckLimit > 0;
    public int DeckSize => Mathf.Min(ActionsOnly ? _config.actionDeckLimit : _config.startDeckSlots + _slotsOpened, MaxDeck);

    public bool CanEquipCard(CardDef card) => card != null && card.Group == CardGroup.FrontLine &&
        (!ActionsOnly || card.kind != CardKind.Passive);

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
    // XP from this level to the next.
    public int XpToNext => _config.XpFrom(PlayerLevel);

    // Things that happen once per player, by id: the tutorials played through.
    readonly HashSet<string> _tutorials = new HashSet<string>();
    public bool TutorialDone(string id) => _tutorials.Contains(id);

    public void MarkTutorial(string id)
    {
        if (_tutorials.Add(id)) Flush();
    }

    // Test cheat, from the stage window: the admiral chosen in the opening is taken again.
    public void DebugForgetOpening()
    {
        if (_tutorials.Remove(OpeningSequence.Id)) Flush();
    }

    // Test cheat, from the editor's card window: every home tutorial plays again when its time comes.
    public void DebugResetTutorials()
    {
        _tutorials.Clear();
        Flush();
    }

    // The highest player level whose level-up the player has been shown; a win's results, or else the home screen, show those above it.
    public int LevelShown { get; private set; } = 1;

    public void MarkLevelShown()
    {
        if (LevelShown == PlayerLevel) return;
        LevelShown = PlayerLevel;
        Flush();
    }

    // XP won: levels gained as it fills, any left over counted toward the next. The
    // level-up popup tells of them, and of the energy they gave.
    public void AddXp(int xp)
    {
        Xp += Mathf.Max(0, xp);
        while (XpToNext > 0 && Xp >= XpToNext)
        {
            Xp -= XpToNext;
            PlayerLevel++;
            // Each level up hands over a full top of energy, on top of whatever is held, past the top if need be.
            _energy = Energy + EnergyMax;
            _energyAt = System.DateTime.UtcNow.Ticks;
        }
        if (XpToNext == 0) Xp = 0;
        Flush();
    }

    public CardCollection(CardBattleConfig config, SaveService save)
    {
        _config = config;
        _save = save;
        ResetDecks();
        save.Register(this);
    }

    public bool Owns(string id) => _owned.TryGetValue(id, out var c) && c.level >= 1;

    CardDef Def(string id) => _config.deck.FirstOrDefault(c => c != null && c.id == id);

    // Every deck takes one admiral, its skill always at hand in battle. A deck with none picked takes the first
    // admiral owned.
    public bool IsAdmiral(string id) => Def(id)?.kind == CardKind.Admiral;

    public string Admiral => AdmiralOf(_active);

    string AdmiralOf(int deck)
    {
        string picked = _admirals[deck];
        if (!string.IsNullOrEmpty(picked) && Owns(picked) && IsAdmiral(picked)) return picked;
        return _config.deck.FirstOrDefault(c => c != null && c.kind == CardKind.Admiral && Owns(c.id))?.id;
    }

    public void SetAdmiral(string id)
    {
        if (string.IsNullOrEmpty(id) || !Owns(id) || !IsAdmiral(id)) return;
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
            if (string.IsNullOrEmpty(_admirals[i])) _admirals[i] = id;
        SetAdmiral(id);
    }

    // A save from before admirals owns none: it is given the starting one.
    void GiveStarterAdmiral()
    {
        if (Admiral != null) return;
        foreach (var id in _config.starterCards)
            if (IsAdmiral(id) && !Owns(id)) _owned[id] = (1, Shards(id));
    }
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

    // How much stronger its stars make a card, as a share: each star on top of the one before. One not had yet counts the
    // stars it comes with.
    public float RankStats(CardDef card) => Mathf.Pow(1f + _config.rankStats, Mathf.Max(Rank(card.id), card.startStars) - 1) - 1f;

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
        coins = _config.levelCoins * (level + 1);
        return level >= 1 && card.HasLevels;
    }

    // What the red dot on a card, and on the way to the cards, tells of: it can be unlocked, or go up a star or a color, now. Never a
    // level: there is nearly always coin for one.
    public bool CardReady(CardDef card) => CanUnlock(card) || Owns(card.id) && (CanRankUp(card) || CanPromote(card));
    public bool AnyCardReady => _config.deck.Any(c => c != null && CardReady(c));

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
        Owns(id) && CanEquipCard(Def(id)) && !InDeck(id);

    // Put a card into the deck in place of the one in a slot; the one it replaces goes back to the collection.
    public void Swap(int slot, string id)
    {
        if (IsAdmiral(id)) { SetAdmiral(id); return; }
        if (!Owns(id) || !CanEquipCard(Def(id)) || InDeck(id) || slot < 0) return;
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

    public void ToggleDeck(string id)
    {
        if (IsAdmiral(id)) { SetAdmiral(id); return; }
        if (Current.Remove(id)) { Flush(); return; }
        if (!Owns(id) || !CanEquipCard(Def(id)) || Current.Count >= DeckSize) return;
        Current.Add(id);
        Flush();
    }

    // A win's reward (a loss gives XP alone): Dog Coin, far more for a level's first win, which also gives Gems (how many: gems).
    public int Reward(int level, bool won, bool firstWin, out int gems)
    {
        int dogCoins = !won ? 0 : firstWin ? _config.FirstWinCoins(level) : _config.WinAgainCoins(level);
        DogCoins += dogCoins;
        gems = firstWin ? _config.firstWinGems : 0;
        Gems += gems;
        Flush();
        return dogCoins;
    }

    // Levels won, by id, in the order they first were. What is open follows from them: a chapter's first level with the chapter, each
    // of the others with the one before it, a chapter when all those it comes after are finished.
    readonly List<string> _won = new List<string>();
    public int LevelsWon => _won.Count;
    public bool Won(int level) => level >= 0 && level < _config.levels.Length && _won.Contains(_config.levels[level].id);

    public bool LevelOpen(int level)
    {
        int chapter = _config.ChapterOf(level), place = _config.PlaceOf(level);
        return chapter >= 0 && (Won(level) || (place == 0 ? ChapterOpen(chapter) : Won(_config.LevelAt(chapter, place - 1))));
    }

    public bool ChapterOpen(int chapter) => _config.chapters[chapter].levels.Length > 0 && ChapterReached(chapter);
    // All before it is done, whether or not it has levels yet.
    public bool ChapterReached(int chapter) => _config.chapters[chapter].after.All(id => ChapterDone(_config.ChapterNamed(id)));
    public bool ChapterDone(int chapter) => Won(_config.LevelAt(chapter, _config.chapterSize - 1));

    IEnumerable<int> LevelsToWin => Enumerable.Range(0, _config.levels.Length).Where(i => LevelOpen(i) && !Won(i));

    // The level to play next: in the chapter last won in, else the first open one anywhere, else, all being won, the last won.
    public int NextLevel
    {
        get
        {
            int last = _won.Count > 0 ? _config.LevelOf(_won[_won.Count - 1]) : -1;
            var open = LevelsToWin.OrderBy(i => _config.ChapterOf(i) == _config.ChapterOf(last) ? -1 : _config.ChapterOf(i)).ToList();
            return open.Count > 0 ? open[0] : last;
        }
    }

    // The levels the map has shown as open; the others open are new, and it plays that once.
    readonly HashSet<string> _mapShown = new HashSet<string>();
    public List<int> NewOnMap => LevelsToWin.Where(i => !_mapShown.Contains(_config.levels[i].id)
        && (_config.PlaceOf(i) > 0 || _config.chapters[_config.ChapterOf(i)].after.Length > 0)).ToList();

    public void MarkMapShown()
    {
        var fresh = NewOnMap;
        if (fresh.Count == 0) return;
        foreach (int level in fresh) _mapShown.Add(_config.levels[level].id);
        Flush();
    }

    // Won: the levels that opened with it, more than one where several chapters come after this one.
    public List<int> CompleteLevel(int level)
    {
        if (level < 0 || Won(level)) return new List<int>();
        var before = LevelsToWin.ToList();
        _won.Add(_config.levels[level].id);
        Flush();
        return LevelsToWin.Except(before).ToList();
    }

    // A card given outright: owned from now on, and into the deck when there is room. False when it was owned
    // already.
    public bool Grant(string id)
    {
        bool fresh = !Owns(id);
        if (fresh) _owned[id] = (1, Shards(id));
        IntoDeck(id);
        Flush();
        return fresh;
    }

    // A new card goes into the deck by itself while there is room.
    void IntoDeck(string id)
    {
        if (CanEquipCard(Def(id)) && !Current.Contains(id) && Current.Count < DeckSize) Current.Add(id);
    }

    // Test cheats, from the home screen's debug strip.
    public void DebugAddCoins(int coins) { DogCoins += coins; Flush(); }
    // Coins changed for gems are not earned: the goal that counts those leaves them out.
    public bool BuyCoins(CoinPack pack)
    {
        if (Gems < pack.gems) return false;
        Gems -= pack.gems;
        DogCoins += pack.coins;
        _lastCoins += pack.coins;
        Flush();
        return true;
    }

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

    // Test cheat, from the editor's card window: a card had at once at this level, star and color step, whatever the
    // player's level and whatever it was before.
    public void DebugSet(CardDef card, int level, int star, int color)
    {
        _owned[card.id] = (Mathf.Max(1, level), Shards(card.id));
        _ranks[card.id] = Mathf.Clamp(star, 1, Mathf.Max(1, MaxRank(card)));
        _gear[card.id] = (Mathf.Clamp(color, 0, card.colors.Length), 0);
        Flush();
    }

    // One card a chest gave: how many shards of it (0: the card itself, unlocked), and whether the player did not have
    // it yet. Or an item, and how many of it.
    public struct ChestDrop
    {
        public string id;
        public bool item;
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

    // Free now: its time has come, or it is the very first one.
    public bool ChestReady(ChestDef chest) => chest != null
        && (GivesFirstCard(chest) || chest.freeEveryHours > 0f && ChestWait(chest) <= System.TimeSpan.Zero);
    public bool CanPayChest(ChestDef chest) =>
        chest != null && (chest.coinPrice > 0 ? DogCoins : Gems) >= ChestPrice(chest);
    // In Dog Coin when it has a price in that, else in gems; dearer with each bought today, less what the cards had take off.
    public int ChestPrice(ChestDef chest) => Mathf.RoundToInt(
        ((chest.coinPrice > 0 ? chest.coinPrice : chest.gemPrice) + chest.priceStep * ChestsBought(chest))
        * (1f - Mathf.Clamp01(HomePerk(PerkKind.ChestDiscount))));

    // What the stars of all the cards had bring of one kind, in the deck or not.
    float HomePerk(PerkKind kind) => _config.deck.Where(c => c != null && Owns(c.id)).Sum(c => c.PerkOfStars(Rank(c.id), kind));

    // The first of a kind the player has: the fisher in his boat, the haggler at the chest shop.
    public CardDef Had(CardKind kind) => _config.deck.FirstOrDefault(c => c != null && c.kind == kind && Owns(c.id));
    // On the shelf of the chest shop by now.
    public bool ChestSold(ChestDef chest) => chest != null && chest.inShop && LevelsWon >= chest.shopAfterLevel;
    public bool CanOpenChest(ChestDef chest) => ChestReady(chest) || CanPayChest(chest) && ChestBuysLeft(chest) > 0;

    // How often each chest was paid for today; counts start over each local day.
    int _chestDay;
    readonly Dictionary<string, int> _chestBuys = new Dictionary<string, int>();

    int ChestsBought(ChestDef chest)
    {
        if (_chestDay != Today) { _chestDay = Today; _chestBuys.Clear(); }
        return _chestBuys.TryGetValue(chest.id, out int bought) ? bought : 0;
    }

    // How many times it can be bought in a day; 0: no end to it.
    public int ChestBuysDaily(ChestDef chest) =>
        chest.perDay <= 0 ? 0 : chest.perDay + Mathf.RoundToInt(HomePerk(PerkKind.ChestBuys));
    public int ChestBuysLeft(ChestDef chest) =>
        chest.perDay <= 0 ? int.MaxValue : Mathf.Max(0, ChestBuysDaily(chest) - ChestsBought(chest));

    // Opened: free when it can be (which starts its wait again), else for its price (the wait runs on).
    // It gives so many cards, each one shard of a random card of a start star rolled from the chest's chances (1 star
    // when that star has none), out of the cards that chest holds (ChestPool). Null when it can be neither.
    public List<ChestDrop> OpenChest(ChestDef chest)
    {
        if (!CanOpenChest(chest)) return null;
        if (ChestReady(chest))
        {
            if (chest.freeEveryHours > 0f) _chestFreeAt[chest.id] = System.DateTime.UtcNow.AddHours(chest.freeEveryHours).Ticks;
        }
        else
        {
            int price = ChestPrice(chest);
            if (chest.coinPrice > 0) DogCoins -= price; else Gems -= price;
            _chestBuys[chest.id] = ChestsBought(chest) + 1;
        }
        return Give(chest);
    }

    List<ChestDrop> Give(ChestDef chest)
    {
        var drops = GivesFirstCard(chest) ? FirstChest() : GivesGemCard(chest) ? Outright(_config.gemChestCard) : Roll(chest);
        Count(GoalStat.ChestsOpened);
        Flush();
        return drops;
    }

    // The lucky wheel, open once the player has its card, whose colors better the prizes: so many free spins a day, then so many for watching an ad; counts start over each local day.
    int _wheelDay, _wheelFree, _wheelAds;

    void WheelToday()
    {
        if (_wheelDay == Today) return;
        _wheelDay = Today;
        _wheelFree = _wheelAds = 0;
    }

    public CardDef WheelCard => System.Array.Find(_config.deck, c => c != null && c.kind == CardKind.Wheel);
    public bool WheelOpen => Had(CardKind.Wheel) != null;
    public int WheelColor => WheelCard is CardDef card ? Color(card.id) : 0;
    public int WheelFreeDaily =>
        _config.wheelFreePerDay + (WheelCard is CardDef card ? Mathf.RoundToInt(card.ColorPerk(Color(card.id), PerkKind.FreeSpins)) : 0);
    public int WheelFreeLeft { get { WheelToday(); return WheelOpen ? Mathf.Max(0, WheelFreeDaily - _wheelFree) : 0; } }
    public int WheelAdsLeft { get { WheelToday(); return WheelOpen ? Mathf.Max(0, _config.wheelAdsPerDay - _wheelAds) : 0; } }

    // What a slice holds now.
    public Prize WheelPrize(int slice)
    {
        var card = WheelCard;
        int step = WheelColor;
        return _config.wheel[slice].At(card?.Grade(step) ?? 0, card?.ThroughGrade(step) ?? 0f);
    }

    // A spin, free while there is one left, else paid for by an ad already watched: the slice it stops on, its
    // prize given, and for a card or item prize which one. Slice -1 when there is no spin of that kind left.
    public (int slice, string given) SpinWheel(bool byAd)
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
        string given = Give(WheelPrize(slice));
        Count(GoalStat.WheelSpins);
        Flush();
        return (slice, given);
    }

    // The daily login board: a cycle of the config's days, one to a calendar day from the local day it started. A
    // day not come in on is lost. Past its last day a new cycle starts the next time the player comes in, with a new
    // featured card.
    long _loginStart;      // the local day the cycle started, as ticks; 0 before the first
    int _loginClaimed;     // a bit for each day of the cycle claimed
    string _loginCard;     // the cycle's featured card

    // The first cycle starts with the day it opens.
    public bool LoginOpen => PlayerLevel >= _config.loginLevel;

    void LoginCycle()
    {
        int days = _config.loginDays.Length;
        if (days == 0 || !LoginOpen) return;
        int since = _loginStart == 0 ? -1 : (System.DateTime.Today - new System.DateTime(_loginStart)).Days;
        if (since >= 0 && since < days) return;
        bool first = _loginStart == 0;
        _loginStart = System.DateTime.Today.Ticks;
        _loginClaimed = 0;
        _loginCard = first ? FirstFeatured() : RollFeatured(_loginCard);
        // Kept at once, without a Changed: this runs while the screens read the board.
        _save.Save(SaveKey);
    }

    // The player's first cycle features the first card of the list, the same for everyone; later ones are drawn.
    string FirstFeatured() => _config.loginFeatured.FirstOrDefault(id => Def(id) != null);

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
    public bool LoginReady => LoginOpen && _config.loginDays.Length > 0 && !LoginClaimed(LoginDay);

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

    // The items still wanting for a card's next color, put in the bag: for the lesson that puts them on.
    public void GiveWanting(CardDef card)
    {
        var step = NextColor(card);
        if (step == null) return;
        bool gave = false;
        var open = Enumerable.Range(0, step.items.Length).Where(s => !Slotted(card.id, s)).Select(s => step.items[s]);
        foreach (var item in open.GroupBy(id => id))
        {
            int wanting = item.Count() - Items(item.Key);
            if (wanting <= 0) continue;
            AddItem(item.Key, wanting);
            gave = true;
        }
        if (gave) Flush();
    }

    // Coin made up to what a card's next level costs, when short: for the lesson that raises it.
    public void GiveLevelCost(CardDef card)
    {
        if (!NextCost(card, out int coins) || DogCoins >= coins) return;
        DogCoins = coins;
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

    // What a card's items give its troops: all it has worn for the colors it has reached, and those in its slots now.
    public GearGain Gear(CardDef card)
    {
        var sum = new GearGain();
        int color = Color(card.id);
        for (int c = 0; c < (card.colors?.Length ?? 0) && c <= color; c++)
            for (int s = 0; s < card.colors[c].items.Length; s++)
                if ((c < color || Slotted(card.id, s)) && Item(card.colors[c].items[s]) is ItemDef item) sum += item.gain;
        return sum;
    }

    // A win's items, all different: the first of the level's list for sure on its first win; after that each place it has for
    // one comes by the level's chance, with any of the list in it.
    public List<string> DropItems(LevelDef level, bool firstWin)
    {
        var got = new List<string>();
        if (level?.itemDrops == null) return got;
        var left = level.itemDrops.Where(id => Item(id) != null).ToList();
        for (int i = 0; i < level.itemsPerWin && left.Count > 0; i++)
        {
            if (!firstWin && Random.value >= level.itemChance) continue;
            int at = firstWin ? 0 : Random.Range(0, left.Count);
            AddItem(left[at]);
            got.Add(left[at]);
            left.RemoveAt(at);
        }
        Flush();
        return got;
    }

    // A win's card shards, one of each of the level's cards at most: sure on its first win, by chance after.
    public List<Prize> DropShards(LevelDef level, bool firstWin)
    {
        var got = new List<Prize>();
        if (level?.shardDrops == null) return got;
        foreach (string id in level.shardDrops)
        {
            var card = Def(id);
            if (card == null || !firstWin && Random.value >= _config.ShardChance(level, card)) continue;
            var prize = new Prize { kind = PrizeKind.Card, amount = 1, card = id };
            Give(prize);
            got.Add(prize);
        }
        if (got.Count > 0) Flush();
        return got;
    }

    public void DebugAllItems(int count)
    {
        foreach (var item in _config.items) if (item != null) AddItem(item.id, count);
        Flush();
    }

    // How much the ship carries into a formation battle.
    public int ShipCapacity => ShipCapacityAt(PlayerLevel);
    public int ShipCapacityAt(int level) => _config.shipCapacity + _config.shipCapacityLevels.Count(at => level >= at);

    // Energy: what winning a level costs. It comes back one at a time while under the top; a level up, a refill
    // bought or one for an ad gives it, a level up even past the top.
    int _energy = -1;     // as last counted, at _energyAt; below 0 before the first count (a fresh save: full)
    long _energyAt;       // UTC ticks

    public int EnergyMax => EnergyMaxAt(PlayerLevel);
    public int EnergyMaxAt(int level) => _config.energyMax + _config.energyMaxPerLevel * Mathf.Max(0, level - 1);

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

    // Gems add as much as the capacity, at any time; ads a fixed amount, begun below it. Both go past it.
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
        if (RefillTier < 0 || price < 0 || Gems < price) return false;
        Gems -= price;
        _refillsBought++;
        _energy = Energy + EnergyMax;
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

    // Stars: the best a level has been won with, by how many of the player's troops fell.
    readonly Dictionary<string, int> _stars = new Dictionary<string, int>();   // by the level's id

    public int Stars(int level) =>
        level >= 0 && level < _config.levels.Length && _stars.TryGetValue(_config.levels[level].id, out int s) ? s : 0;

    public static int StarsFor(int fallen) => Mathf.Max(1, 3 - fallen);

    public void RecordStars(int level, int stars)
    {
        if (stars <= Stars(level)) return;
        _stars[_config.levels[level].id] = stars;
        Flush();
    }

    // A level won with three stars may be skipped, so many times at once: its energy paid and a win's reward given for
    // each, no match.
    public bool Skippable(int level) => Stars(level) >= 3;
    public bool CanSkip(int level, int times = 1) => Skippable(level) && times > 0 && Energy >= EnergyCost(level) * times;

    public (int dogCoins, int xp) Skip(int level, int times, List<string> items, List<Prize> shards)
    {
        if (!CanSkip(level, times)) return default;
        SpendEnergy(EnergyCost(level) * times);
        int coins = 0;
        for (int i = 0; i < times; i++)
        {
            coins += Reward(level, true, false, out _);
            items.AddRange(DropItems(_config.levels[level], false));
            foreach (var shard in DropShards(_config.levels[level], false)) Prize.Gather(shards, shard);
        }
        int xp = _config.WinAgainXp(level) * times;
        AddXp(xp);
        Count(GoalStat.Skips, times);
        Count(GoalStat.Wins, times);
        Flush();
        return (coins, xp);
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
        foreach (var id in _won) _stars[id] = 3;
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

    // A prize given from outside (a level's first win): counted in and kept. The card or item for a prize of one.
    public string GivePrize(Prize prize)
    {
        string card = Give(prize);
        Flush();
        return card;
    }

    // The tier a random item is of: the prize's, or the highest under it that a level open drops.
    public int TierOf(Prize prize)
    {
        int tier = prize.tier;
        while (tier > 1 && !_config.items.Any(i => i != null && i.tier == tier && _config.LevelsDropping(i.id).Any(LevelOpen))) tier--;
        return tier;
    }

    // A prize counted in; for a card or item prize, the one it gave.
    string Give(Prize prize)
    {
        switch (prize.kind)
        {
            case PrizeKind.DogCoin: DogCoins += prize.amount; return null;
            case PrizeKind.Gems: Gems += prize.amount; return null;
            case PrizeKind.Chest: for (int i = 0; i < prize.amount; i++) _stored.Add(prize.chest); return null;
            case PrizeKind.Energy: _energy = Energy + prize.amount; return null;   // past the top too
            case PrizeKind.Xp: AddXp(prize.amount); return null;
            case PrizeKind.Item:
                string item = prize.item;
                if (string.IsNullOrEmpty(item))
                {
                    int tier = TierOf(prize);
                    var pool = _config.items.Where(i => i != null && i.tier == tier).ToList();
                    if (pool.Count == 0) return null;
                    item = pool[Random.Range(0, pool.Count)].id;
                }
                AddItem(item, prize.amount);
                return item;
            case PrizeKind.Card:
                if (Def(prize.card) == null) return null;
                AddShards(prize.card, prize.amount);
                return prize.card;
            default:
                string card = RollCard(prize.stars);
                if (card != null) AddShards(card, prize.amount);
                return card;
        }
    }

    // A random card of the common pool of a start star, one the player's level does not let out yet when it lets out none of
    // that star: a prize keeps the star it names. Null when there is none at all.
    string RollCard(int stars)
    {
        var pool = CommonPool(stars, PlayerLevel);
        if (pool.Count == 0) pool = CommonPool(stars, int.MaxValue);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)].id;
    }

    // The common pool's cards of one start star that player level lets out.
    List<CardDef> CommonPool(int stars, int level) => _config.deck
        .Where(c => c != null && c.inChests && c.startStars == stars && c.RollableAt(level)).ToList();

    // Chests won and not opened yet, by id, oldest first: kept until the player opens them, one at a time.
    readonly List<string> _stored = new List<string>();
    public int StoredChests => _stored.Count;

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

    // The chest it comes out of: the first one in the shop.
    public ChestDef FirstShopChest => _config.chests.FirstOrDefault(c => c != null && c.inShop);
    bool GivesFirstCard(ChestDef chest) => FirstChestDue && chest == FirstShopChest;

    List<ChestDrop> FirstChest()
    {
        var drops = Outright(_config.firstChestCard);
        MarkTutorial(FirstChestTutorial.Id);
        return drops;
    }

    // The chest for gems that its lesson has the player buy: a card of its own too, unless it is had already.
    bool GivesGemCard(ChestDef chest) => chest.gemPrice > 0 && Def(_config.gemChestCard) != null && !Owns(_config.gemChestCard)
        && !TutorialDone(GemChestTutorial.Id) && QuestsTutorial.Reached(this, _config);

    // A whole card, no shards of it.
    List<ChestDrop> Outright(string id)
    {
        Grant(id);
        return new List<ChestDrop> { new ChestDrop { id = id, fresh = true } };
    }

    List<ChestDrop> Roll(ChestDef chest)
    {
        var drops = new List<ChestDrop>();
        bool items = chest.itemTier > 0;
        for (int i = 0; i < chest.cards; i++)
        {
            string id = items ? RollItem(chest.itemTier) : RollCard(chest);
            if (id == null) continue;
            int at = drops.FindIndex(d => d.id == id);
            if (at >= 0) { var d = drops[at]; d.shards++; drops[at] = d; }
            else drops.Add(new ChestDrop { id = id, item = items, shards = 1, fresh = !items && !Owns(id) });
        }
        foreach (var d in drops)
            if (d.item) AddItem(d.id, d.shards);
            else AddShards(d.id, d.shards);
        return drops;
    }

    string RollCard(ChestDef chest)
    {
        // No card of that star let out yet: one of the next star down that has any.
        int stars = RollStars(chest);
        var pool = ChestPool(chest, stars);
        while (pool.Count == 0 && stars > 1) pool = ChestPool(chest, --stars);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)].id;
    }

    string RollItem(int tier)
    {
        var pool = _config.items.Where(i => i != null && i.tier <= tier).ToList();
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)].id;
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

    // Test cheat: the chest opened for nothing, its timer and the day's count left as they were.
    public List<ChestDrop> DebugOpenChest(ChestDef chest) => chest == null ? null : Give(chest);

    public void Unlock(CardDef card)
    {
        if (!CanUnlock(card)) return;
        _owned[card.id] = (1, Shards(card.id) - UnlockShards(card));
        DogCoins -= _config.unlockCoins;
        IntoDeck(card.id);
        Flush();
    }

    public void DebugShardsAll(int shards)
    {
        foreach (var c in _config.deck) if (c != null) AddShards(c.id, shards);
        Flush();
    }

    public void DebugOpenAllLevels()
    {
        for (int c = 0; c < _config.chapters.Length; c++)
            foreach (var id in _config.chapters[c].levels)
                if (!_won.Contains(id)) _won.Add(id);
        Flush();
    }

    // Test cheat, from the editor's stage window: the save as it is when the lesson on the chest for gems is due. The levels before it won, the
    // lessons before it over, the gems there, and the card the chest gives not had.
    public void DebugGemChestLesson()
    {
        int last = System.Array.FindIndex(_config.levels, l => l.teachQuests);
        foreach (var chapter in _config.chapters)
        {
            if (Won(last)) break;
            foreach (var id in chapter.levels)
            {
                if (!_won.Contains(id)) _won.Add(id);
                if (Won(last)) break;
            }
        }
        if (FirstChestDue) FirstChest();
        foreach (var id in new[] { UnlockCardTutorial.Id, OutfitCardTutorial.Id, TrainCardTutorial.Id, QuestsTutorial.Id }) _tutorials.Add(id);
        _tutorials.Remove(GemChestTutorial.Id);

        string card = _config.gemChestCard;
        _owned.Remove(card);
        _ranks.Remove(card);
        _gear.Remove(card);
        foreach (var deck in _decks) deck.Remove(card);

        _chestBuys.Clear();
        foreach (var chest in _config.chests)
            if (chest != null && chest.inShop && chest.gemPrice > 0) Gems = Mathf.Max(Gems, ChestPrice(chest));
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

    // How the player's troops stood when the last formation battle began: each card, by id, with its row and column.
    readonly List<(string card, int row, int column)> _lineup = new List<(string, int, int)>();
    public IReadOnlyList<(string card, int row, int column)> Lineup => _lineup;

    public void SetLineup(IEnumerable<(string card, int row, int column)> lineup)
    {
        _lineup.Clear();
        _lineup.AddRange(lineup);
        Flush();
    }

    // Anything changed: written to disk at once, and told to whatever shows it.
    public event System.Action Changed;
    public int Version { get; private set; }   // one more at each change: what was drawn at the same one still stands

    void Flush()
    {
        _save.Save(SaveKey);
        Version++;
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
        bag.Set("chests", string.Join(";", _chestFreeAt.Select(c => $"{c.Key}:{c.Value}")));
        bag.Set("chestBuys", string.Join(";", _chestBuys.Select(c => $"{_chestDay}:{c.Key}:{c.Value}")));
        bag.Set("stored", string.Join(",", _stored));
        bag.Set("lineup", string.Join(";", _lineup.Select(t => $"{t.card}:{t.row}:{t.column}")));
        bag.Set("won", string.Join(",", _won));
        bag.Set("mapSeen", string.Join(",", _mapShown));
        bag.Remove("levels");
        bag.Remove("mapShown");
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
        SaveFishing(bag);
        SaveHunts(bag);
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
        _chestDay = 0;
        _chestBuys.Clear();
        foreach (var entry in bag.Get("chestBuys", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 3 && int.TryParse(p[0], out int chestDay) && int.TryParse(p[2], out int times))
                (_chestDay, _chestBuys[p[1]]) = (chestDay, times);
        }
        _stored.Clear();
        _lineup.Clear();
        foreach (var entry in bag.Get("lineup", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 3 && int.TryParse(p[1], out int row) && int.TryParse(p[2], out int column)) _lineup.Add((p[0], row, column));
        }
        foreach (var id in bag.Get("stored", "").Split(','))
            if (!string.IsNullOrEmpty(id)) _stored.Add(id);
        foreach (var entry in bag.Get("chests", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && long.TryParse(p[1], out long at)) _chestFreeAt[p[0]] = at;
        }
        // A save from before levels had ids counted them from the first, the last won telling by its stars alone.
        string Id(int level) => _config.levels[level].id;
        _won.Clear();
        _mapShown.Clear();
        int counted = Mathf.Clamp(bag.Get("levels", 1), 1, _config.levels.Length), seen = bag.Get("mapShown", counted - 1);
        _won.AddRange(bag.ContainsKey("won") ? bag.Get("won", "").Split(',').Where(id => id != "") : Enumerable.Range(0, counted - 1).Select(Id));
        _mapShown.UnionWith(bag.ContainsKey("mapSeen") ? bag.Get("mapSeen", "").Split(',').Where(id => id != "")
            : Enumerable.Range(0, Mathf.Clamp(seen + 1, 1, _config.levels.Length)).Select(Id));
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
            if (p.Length != 2 || !int.TryParse(p[1], out int st)) continue;
            bool old = int.TryParse(p[0], out int lv);
            if (old && (lv < 0 || lv >= _config.levels.Length)) continue;
            string id = old ? Id(lv) : p[0];
            _stars[id] = st;
            if (old && st > 0 && !_won.Contains(id)) _won.Add(id);
        }
        var login = bag.Get("login", "").Split(':');
        _loginStart = 0;
        _loginClaimed = 0;
        _loginCard = null;
        if (login.Length == 3 && long.TryParse(login[0], out long start) && int.TryParse(login[1], out int claimed))
            (_loginStart, _loginClaimed, _loginCard) = (start, claimed, _config.loginFeatured.Contains(login[2]) && Def(login[2]) != null ? login[2] : RollFeatured(null));
        LoadGoals(bag);
        LoadFishing(bag);
        LoadHunts(bag);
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
            if (TutorialDone(IntroScript.Id) || LevelsWon > 0) GiveStarterAdmiral();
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
                if (CanEquipCard(Def(id)) && _decks[d].Count < DeckSize)
                    _decks[d].Add(id);
                else if (ActionsOnly && string.IsNullOrEmpty(_legacyDecks)) _legacyDecks = previous;
            }
        _active = Mathf.Clamp(bag.Get("activeDeck", 0), 0, _decks.Count - 1);
        var admirals = bag.Get("admirals", "").Split('|');
        for (int d = 0; d < admirals.Length && d < _admirals.Count; d++) _admirals[d] = admirals[d];
        if (TutorialDone(IntroScript.Id) || LevelsWon > 0) GiveStarterAdmiral();
        // Pin legacy fallback choices before another card unlock can change their order.
        for (int i = 0; i < DeckCount; i++) _admirals[i] = AdmiralOf(i) ?? "";
        // A save from before guards went in the deck: its guard slots' cards join the active deck where there is room.
        foreach (var id in bag.Get("guards", "").Split(','))
            if (Owns(id)) IntoDeck(id);
    }
}
