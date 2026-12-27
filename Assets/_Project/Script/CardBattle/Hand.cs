using System.Collections.Generic;
using UnityEngine;

// The cards the player can play: the whole deck the player brought, every card always at hand. Playing a card
// leaves it there but puts it on its own cooldown; gold and cooldowns are what limit it.
public class Hand
{
    readonly List<CardDef> _deck;
    readonly System.Func<CardDef, float> _cooldownOf;
    readonly List<float> _cooldown = new List<float>();   // seconds left per slot
    readonly List<float> _span = new List<float>();       // the length of the cooldown now running, per slot

    readonly HashSet<int> _spent = new HashSet<int>();    // slots played for good, until made ready again

    public int Size => _deck.Count;
    public event System.Action Changed;

    // Deck slots shown on the hand bar, in deck order.
    public IReadOnlyList<int> BarSlots => _bar;
    readonly List<int> _bar = new List<int>();

    // cooldownOf: a card's cooldown as the player has it (its level can shorten it).
    public Hand(CardDef[] deck, System.Func<CardDef, float> cooldownOf)
    {
        _deck = new List<CardDef>();
        _cooldownOf = cooldownOf;
        foreach (var card in deck ?? new CardDef[0]) Add(card);
    }

    void Add(CardDef card)
    {
        if (card != null) _bar.Add(_deck.Count);
        _deck.Add(card);
        _cooldown.Add(0f);
        _span.Add(0f);
    }

    public event System.Action Dealt;

    // A card had in the middle of a match, ready to play, in a new last slot. One already at hand keeps its slot: it
    // is only told of, as what the player has of it may have changed.
    public void Deal(CardDef card)
    {
        if (card == null) return;
        if (SlotOf(card.id) < 0) Add(card);
        Dealt?.Invoke();
    }

    // The slot of a card, by id; -1 when it is not at hand.
    public int SlotOf(string id)
    {
        for (int i = 0; i < _deck.Count; i++)
            if (_deck[i] != null && _deck[i].id == id) return i;
        return -1;
    }

    public CardDef Get(int slot) => slot >= 0 && slot < _deck.Count ? _deck[slot] : null;

    public float CooldownLeft(int slot) => slot >= 0 && slot < _cooldown.Count ? _cooldown[slot] : 0f;

    // How much of the running cooldown is still to go: 1 just played, 0 ready.
    public float CooldownFraction(int slot) =>
        _spent.Contains(slot) ? 1f : slot >= 0 && slot < _cooldown.Count && _span[slot] > 0f ? _cooldown[slot] / _span[slot] : 0f;

    // Played for good (Play, once).
    public bool Spent(int slot) => _spent.Contains(slot);

    public bool Ready(int slot) => Get(slot) != null && !_spent.Contains(slot) && CooldownLeft(slot) <= 0f;

    // Every card waits this long, before the match begins: seen counting down on it as a cooldown is.
    public void Hold(float seconds)
    {
        for (int i = 0; i < _cooldown.Count; i++) _cooldown[i] = _span[i] = seconds;
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < _cooldown.Count; i++) _cooldown[i] = Mathf.Max(0f, _cooldown[i] - dt);
    }

    public event System.Action<int> Played;   // a slot's card was played

    // once: it does not come back by itself, only by MakeReady.
    public void Play(int slot, bool once = false)
    {
        var card = Get(slot);
        if (card == null) return;
        if (once) _spent.Add(slot);
        else _cooldown[slot] = _span[slot] = _cooldownOf(card);
        Changed?.Invoke();
        Played?.Invoke(slot);
    }

    // Gone without having been played, until MakeReady.
    public void Spend(int slot)
    {
        _spent.Add(slot);
        Changed?.Invoke();
    }

    // To be played again at once, cooling down or spent.
    public void MakeReady(int slot)
    {
        _spent.Remove(slot);
        if (slot >= 0 && slot < _cooldown.Count) _cooldown[slot] = 0f;
    }
}
