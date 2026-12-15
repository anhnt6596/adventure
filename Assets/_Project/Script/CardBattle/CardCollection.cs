using System.Collections.Generic;
using System.Linq;
using Core.Save;
using UnityEngine;

// The player's cards outside a match, kept on disk: coins, which cards are owned at what level with how many shards
// toward the next, and the deck taken into battle. A card is unlocked by its first shard. Raising a level spends
// the shards and coins the config asks for that step.
public class CardCollection : ISavable
{
    public const int MaxDeck = 10;   // the hand bar's slots

    readonly CardBattleConfig _config;
    readonly SaveService _save;
    readonly Dictionary<string, (int level, int shards)> _owned = new Dictionary<string, (int, int)>();
    readonly List<string> _deck = new List<string>();

    public string SaveKey => "cards";
    public int DogCoins { get; private set; }   // the permanent currency, kept between matches
    public IReadOnlyList<string> Deck => _deck;
    public int DeckSize => Mathf.Min(_config.deckSize, MaxDeck);

    public CardCollection(CardBattleConfig config, SaveService save)
    {
        _config = config;
        _save = save;
        save.Register(this);
    }

    public bool Owns(string id) => _owned.ContainsKey(id);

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

    // The top level a card can reach: extractors have none; a tower stops at its last upgrade.
    public int MaxLevel(CardDef card)
    {
        int top = _config.levelShards.Length + 1;
        if (card.kind == CardKind.Extractor) return 1;
        if (card.kind == CardKind.Tower)
            foreach (var t in _config.towers)
                if (t != null && t.id == card.tower) top = Mathf.Min(top, t.upgrades.Length + 1);
        return top;
    }

    // What the next level costs, or false at the top.
    public bool NextCost(CardDef card, out int shards, out int coins)
    {
        int level = Level(card.id);
        shards = coins = 0;
        if (card.kind == CardKind.Guard || level < 1 || level >= MaxLevel(card)) return false;
        shards = _config.levelShards[level - 1];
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
        if (fresh) _owned[id] = (1, 0);
        if (IsGuard(id)) { if (CanPlaceGuard(id)) _guards.Add(id); }
        else if (!_deck.Contains(id) && _deck.Count < DeckSize) _deck.Add(id);
        Flush();
        return fresh;
    }

    // Test cheats, from the home screen's debug strip.
    public void DebugAddCoins(int coins) { DogCoins += coins; Flush(); }

    public void DebugShardsAll(int shards)
    {
        foreach (var c in _config.deck) if (c != null && c.kind != CardKind.Guard) AddShards(c.id, shards);
        Flush();
    }

    public void DebugUnlockAll()
    {
        foreach (var c in _config.deck) if (c != null && !Owns(c.id)) _owned[c.id] = (1, 0);
        Flush();
    }

    public void DebugReset()
    {
        Load(new SaveBag());
        DogCoins = 0;
        Flush();
    }

    void AddShards(string id, int count)
    {
        if (!Owns(id)) { _owned[id] = (1, 0); count--; }   // the first shard is the card itself
        var c = _owned[id];
        _owned[id] = (c.level, c.shards + Mathf.Max(0, count));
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
        bag.Set("owned", string.Join(";", _owned.Select(o => $"{o.Key}:{o.Value.level}:{o.Value.shards}")));
        bag.Set("deck", string.Join(",", _deck));
        bag.Set("guards", string.Join(",", _guards));
        bag.Set("levels", OpenLevels);
    }

    public void Load(SaveBag bag)
    {
        _owned.Clear();
        _deck.Clear();
        _guards.Clear();
        OpenLevels = Mathf.Max(1, bag.Get("levels", 1));
        string owned = bag.Get("owned", "");
        if (string.IsNullOrEmpty(owned))
        {
            foreach (var id in _config.starterCards) { _owned[id] = (1, 0); _deck.Add(id); }
            return;
        }
        DogCoins = bag.Get("coins", 0);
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
