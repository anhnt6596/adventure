using UnityEngine;

// The cards the player can play: the whole deck the player brought, every card always at hand. Playing a card
// leaves it there but puts it on its own cooldown; gold and cooldowns are what limit it.
public class Hand
{
    readonly CardDef[] _deck;
    readonly System.Func<CardDef, float> _cooldownOf;
    readonly float[] _cooldown;   // seconds left per slot
    readonly float[] _span;       // the length of the cooldown now running, per slot

    public int Size => _deck.Length;
    public event System.Action Changed;

    // Deck slots shown on the hand bar, in deck order.
    public System.Collections.Generic.IReadOnlyList<int> BarSlots { get; }

    // cooldownOf: a card's cooldown as the player has it (its level can shorten it).
    public Hand(CardDef[] deck, System.Func<CardDef, float> cooldownOf)
    {
        _deck = deck ?? new CardDef[0];
        _cooldownOf = cooldownOf;
        _cooldown = new float[_deck.Length];
        _span = new float[_deck.Length];
        var bar = new System.Collections.Generic.List<int>();
        for (int i = 0; i < _deck.Length; i++)
            if (_deck[i] != null) bar.Add(i);
        BarSlots = bar;
    }

    // The slot of a card, by id; -1 when it is not at hand.
    public int SlotOf(string id)
    {
        for (int i = 0; i < _deck.Length; i++)
            if (_deck[i] != null && _deck[i].id == id) return i;
        return -1;
    }

    public CardDef Get(int slot) => slot >= 0 && slot < _deck.Length ? _deck[slot] : null;

    public float CooldownLeft(int slot) => slot >= 0 && slot < _cooldown.Length ? _cooldown[slot] : 0f;

    // How much of the running cooldown is still to go: 1 just played, 0 ready.
    public float CooldownFraction(int slot) =>
        slot >= 0 && slot < _cooldown.Length && _span[slot] > 0f ? _cooldown[slot] / _span[slot] : 0f;

    public bool Ready(int slot) => Get(slot) != null && CooldownLeft(slot) <= 0f;

    // Every card waits this long, before the match begins: seen counting down on it as a cooldown is.
    public void Hold(float seconds)
    {
        for (int i = 0; i < _cooldown.Length; i++) _cooldown[i] = _span[i] = seconds;
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < _cooldown.Length; i++) _cooldown[i] = Mathf.Max(0f, _cooldown[i] - dt);
    }

    public event System.Action<int> Played;   // a slot's card was played

    public void Play(int slot)
    {
        var card = Get(slot);
        if (card == null) return;
        _cooldown[slot] = _span[slot] = _cooldownOf(card);
        Changed?.Invoke();
        Played?.Invoke(slot);
    }

    // Off cooldown at once, for a tutorial that has the player play a card the moment it opens.
    public void MakeReady(int slot)
    {
        if (slot >= 0 && slot < _cooldown.Length) _cooldown[slot] = 0f;
    }
}
