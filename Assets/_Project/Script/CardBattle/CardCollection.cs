using System.Collections.Generic;
using System.Linq;
using Core.Save;
using UnityEngine;

// The player's cards outside a match, kept on disk: coins, each card's level and shards (level 0: not had yet, its
// shards saved toward unlocking it), the deck taken into battle, and when each shop chest is next free. A card is
// unlocked with the config's Unlock Shards of it and Unlock Coins; raising a level spends the shards and coins the
// config asks for that step.
public class CardCollection : ISavable
{
    public const int MaxDeck = 10;   // the hand bar's slots

    readonly CardBattleConfig _config;
    readonly SaveService _save;
    readonly Dictionary<string, (int level, int shards)> _owned = new Dictionary<string, (int, int)>();
    readonly List<string> _deck = new List<string>();

    public string SaveKey => "cards";
    public int DogCoins { get; private set; }   // the permanent currency, kept between matches
    public int Gems { get; private set; }       // the premium currency: chests outside their free time
    public IReadOnlyList<string> Deck => _deck;
    public int DeckSize => Mathf.Min(_config.deckSize, MaxDeck);

    public CardCollection(CardBattleConfig config, SaveService save)
    {
        _config = config;
        _save = save;
        save.Register(this);
    }

    public bool Owns(string id) => _owned.TryGetValue(id, out var c) && c.level >= 1;

    // The base's guard slots, picked apart from the deck: any two different guard cards the player owns, each
    // manning a post of the keep.
    public const int GuardSlots = 2;
    readonly List<string> _guards = new List<string>();
    public IReadOnlyList<string> Guards => _guards;
    public bool InGuards(string id) => _guards.Contains(id);
    public bool CanPlaceGuard(string id) => IsGuard(id) && Owns(id) && _guards.Count < GuardSlots && !InGuards(id);

    public void PlaceGuard(string id)
    {
        if (!CanPlaceGuard(id)) return;
        _guards.Add(id);
        Flush();
    }

    public void RemoveGuard(int slot)
    {
        if (slot < 0 || slot >= _guards.Count) return;
        _guards.RemoveAt(slot);
        Flush();
    }

    CardDef Def(string id) => _config.deck.FirstOrDefault(c => c != null && c.id == id);
    bool IsGuard(string id) => Def(id)?.kind == CardKind.Guard;
    public int Level(string id) => _owned.TryGetValue(id, out var c) ? c.level : 0;
    public int Shards(string id) => _owned.TryGetValue(id, out var c) ? c.shards : 0;

    // The top level a card can reach: a gold mine has none.
    public int MaxLevel(CardDef card) => card.kind == CardKind.Mine ? 1 : LevelShards(card).Length + 1;

    // The shards each level up costs a card, by its rarity, or by Common's when its rarity has none.
    int[] LevelShards(CardDef card)
    {
        int[] common = null;
        foreach (var r in _config.levelShards)
        {
            if (r.shards == null) continue;
            if (r.rarity == card.rarity) return r.shards;
            if (r.rarity == CardRarity.Common) common = r.shards;
        }
        return common ?? new int[0];
    }

    // What the next level costs, or false at the top.
    public bool NextCost(CardDef card, out int shards, out int coins)
    {
        int level = Level(card.id);
        shards = coins = 0;
        if (card.kind == CardKind.Guard || level < 1 || level >= MaxLevel(card)) return false;
        shards = LevelShards(card)[level - 1];
        coins = _config.levelCoins[Mathf.Min(level - 1, _config.levelCoins.Length - 1)];
        return true;
    }

    public bool CanUpgrade(CardDef card) =>
        NextCost(card, out int shards, out int coins) && Shards(card.id) >= shards && DogCoins >= coins;

    public void Upgrade(CardDef card)
    {
        if (!CanUpgrade(card) || !NextCost(card, out int shards, out int coins)) return;
        var c = _owned[card.id];
        _owned[card.id] = (c.level + 1, c.shards - shards);
        DogCoins -= coins;
        Flush();
    }

    // In the deck or out of it; a full deck takes no more.
    public bool InDeck(string id) => _deck.Contains(id);

    // Put a card into the deck in place of the one in a slot; the one it replaces goes back to the collection.
    public void Swap(int slot, string id)
    {
        if (!Owns(id) || InDeck(id) || slot < 0 || IsGuard(id)) return;
        if (slot < _deck.Count) _deck[slot] = id;
        else if (_deck.Count < DeckSize) _deck.Add(id);
        else return;
        Flush();
    }

    // A deck card moved to another slot: it trades places with the card there, or goes last when the slot is empty.
    public void MoveInDeck(int from, int to)
    {
        if (from < 0 || from >= _deck.Count || to < 0 || to == from) return;
        if (to >= _deck.Count)
        {
            var id = _deck[from];
            _deck.RemoveAt(from);
            _deck.Add(id);
        }
        else (_deck[from], _deck[to]) = (_deck[to], _deck[from]);
        Flush();
    }

    public float AverageCost(CardBattleConfig config)
    {
        if (_deck.Count == 0) return 0f;
        float sum = 0f;
        foreach (var id in _deck)
            foreach (var c in config.deck)
                if (c != null && c.id == id) sum += c.cost;
        return sum / _deck.Count;
    }

    public void ToggleDeck(string id)
    {
        if (_deck.Remove(id)) { Flush(); return; }
        if (!Owns(id) || _deck.Count >= DeckSize || IsGuard(id)) return;
        _deck.Add(id);
        Flush();
    }

    // A match's reward: Dog Coin (far more for a level's first win), and shards scattered at random over every card
    // in the game, so new cards turn up.
    public List<(string id, int shards)> Reward(bool won, bool firstWin, out int dogCoins)
    {
        dogCoins = !won ? _config.lossDogCoins : firstWin ? _config.firstWinDogCoins : _config.winDogCoins;
        DogCoins += dogCoins;
        var drops = new Dictionary<string, int>();
        var pool = _config.deck.Where(c => c != null && c.kind != CardKind.Guard).Select(c => c.id).ToArray();
        int count = won ? _config.winShards : _config.lossShards;
        for (int i = 0; i < count && pool.Length > 0; i++)
        {
            string id = pool[Random.Range(0, pool.Length)];
            drops[id] = drops.TryGetValue(id, out int n) ? n + 1 : 1;
        }
        foreach (var d in drops) AddShards(d.Key, d.Value);
        Flush();
        return drops.Select(d => (d.Key, d.Value)).ToList();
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

    // A card given outright: owned from now on, and into the deck when there is room, a guard card into a free
    // guard slot instead. False when it was owned already.
    public bool Grant(string id)
    {
        bool fresh = !Owns(id);
        if (fresh) _owned[id] = (1, Shards(id));
        if (IsGuard(id)) { if (CanPlaceGuard(id)) _guards.Add(id); }
        else if (!_deck.Contains(id) && _deck.Count < DeckSize) _deck.Add(id);
        Flush();
        return fresh;
    }

    // Test cheats, from the home screen's debug strip.
    public void DebugAddCoins(int coins) { DogCoins += coins; Flush(); }
    public void DebugAddGems(int gems) { Gems += gems; Flush(); }

    // Test cheats, from the editor's card window: one card's shards, and one card had outright.
    public void DebugAddShards(string id, int shards) { AddShards(id, shards); Flush(); }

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
    // It gives so many cards, each one shard of a random card of a rarity rolled from the chest's chances (Common when
    // the rarity has none). Guard cards are not in chests. Null when it can be neither.
    public List<ChestDrop> OpenChest(ChestDef chest)
    {
        if (!CanOpenChest(chest)) return null;
        if (ChestReady(chest)) _chestFreeAt[chest.id] = System.DateTime.UtcNow.AddHours(chest.freeEveryHours).Ticks;
        else Gems -= chest.gemPrice;
        var drops = Roll(chest);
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
            Flush();
            return (chest, drops);
        }
        Flush();
        return null;
    }

    // What a chest gives, counted into the collection.
    List<ChestDrop> Roll(ChestDef chest)
    {
        var drops = new List<ChestDrop>();
        for (int i = 0; i < chest.cards; i++)
        {
            var rarity = RollRarity(chest);
            var pool = _config.deck.Where(c => c != null && c.kind != CardKind.Guard && c.rarity == rarity).ToList();
            if (pool.Count == 0) pool = _config.deck.Where(c => c != null && c.kind != CardKind.Guard && c.rarity == CardRarity.Common).ToList();
            if (pool.Count == 0) continue;
            string id = pool[Random.Range(0, pool.Count)].id;
            int at = drops.FindIndex(d => d.id == id);
            if (at >= 0) { var d = drops[at]; d.shards++; drops[at] = d; }
            else drops.Add(new ChestDrop { id = id, shards = 1, fresh = !Owns(id) });
        }
        foreach (var d in drops) AddShards(d.id, d.shards);
        return drops;
    }

    static CardRarity RollRarity(ChestDef chest)
    {
        float total = 0f;
        foreach (var r in chest.rarities) total += r.chance;
        float roll = Random.value * total;
        foreach (var r in chest.rarities)
        {
            if (roll < r.chance) return r.rarity;
            roll -= r.chance;
        }
        return CardRarity.Common;
    }

    // A card not had yet, with enough of its shards saved: bought with them and Dog Coin, at level 1.
    public int UnlockShards => _config.unlockShards;

    public bool CanUnlock(CardDef card) =>
        card != null && !Owns(card.id) && Shards(card.id) >= _config.unlockShards && DogCoins >= _config.unlockCoins;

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
        _owned[card.id] = (1, Shards(card.id) - _config.unlockShards);
        DogCoins -= _config.unlockCoins;
        Flush();
    }

    public void DebugShardsAll(int shards)
    {
        foreach (var c in _config.deck) if (c != null && c.kind != CardKind.Guard) AddShards(c.id, shards);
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
    // "id:level:shards" joined by ';', and the deck's ids joined by ','.
    public void Save(SaveBag bag)
    {
        bag.Set("coins", DogCoins);
        bag.Set("gems", Gems);
        bag.Set("owned", string.Join(";", _owned.Select(o => $"{o.Key}:{o.Value.level}:{o.Value.shards}")));
        bag.Set("deck", string.Join(",", _deck));
        bag.Set("guards", string.Join(",", _guards));
        bag.Set("chests", string.Join(";", _chestFreeAt.Select(c => $"{c.Key}:{c.Value}")));
        bag.Set("stored", string.Join(",", _stored));
        bag.Set("levels", OpenLevels);
    }

    public void Load(SaveBag bag)
    {
        _owned.Clear();
        _deck.Clear();
        _guards.Clear();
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
        string owned = bag.Get("owned", "");
        if (string.IsNullOrEmpty(owned))
        {
            foreach (var id in _config.starterCards) { _owned[id] = (1, 0); _deck.Add(id); }
            return;
        }
        DogCoins = bag.Get("coins", 0);
        Gems = bag.Get("gems", 0);
        foreach (var entry in owned.Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 3 && int.TryParse(p[1], out int level) && int.TryParse(p[2], out int shards))
                _owned[p[0]] = (level, shards);
        }
        foreach (var id in bag.Get("deck", "").Split(','))
            if (Owns(id) && !_deck.Contains(id) && !IsGuard(id)) _deck.Add(id);
        foreach (var id in bag.Get("guards", "").Split(','))
            if (CanPlaceGuard(id)) _guards.Add(id);
    }
}
