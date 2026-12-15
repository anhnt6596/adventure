using UnityEngine;

// The cards the player can play: the whole deck the player brought, every card always at hand. Playing a card
// leaves it there but puts it on its own cooldown; mana and cooldowns are what limit it. Extraction cards are kept
// off the hand bar, to thin it out: they are played from the panel a tapped deposit opens.
public class Hand
{
    readonly CardDef[] _deck;
    readonly float[] _cooldown;   // seconds left per slot
    readonly float[] _span;       // the length of the cooldown now running, per slot

    public int Size => _deck.Length;
    public event System.Action Changed;

    // Deck slots shown on the hand bar, in deck order.
    public System.Collections.Generic.IReadOnlyList<int> BarSlots { get; }

    public Hand(CardDef[] deck)
    {
        _deck = deck ?? new CardDef[0];
        _cooldown = new float[_deck.Length];
        _span = new float[_deck.Length];
        for (int i = 0; i < _deck.Length; i++) _cooldown[i] = _span[i] = _deck[i] != null ? _deck[i].startCooldown : 0f;
        var bar = new System.Collections.Generic.List<int>();
        for (int i = 0; i < _deck.Length; i++)
            if (_deck[i] != null && _deck[i].kind != CardKind.Extractor) bar.Add(i);
        BarSlots = bar;
    }

    public CardDef Get(int slot) => slot >= 0 && slot < _deck.Length ? _deck[slot] : null;

    public float CooldownLeft(int slot) => slot >= 0 && slot < _cooldown.Length ? _cooldown[slot] : 0f;

    // How much of the running cooldown is still to go: 1 just played, 0 ready.
    public float CooldownFraction(int slot) =>
        slot >= 0 && slot < _cooldown.Length && _span[slot] > 0f ? _cooldown[slot] / _span[slot] : 0f;

    public bool Ready(int slot) => Get(slot) != null && CooldownLeft(slot) <= 0f;

    public void Tick(float dt)
    {
        for (int i = 0; i < _cooldown.Length; i++) _cooldown[i] = Mathf.Max(0f, _cooldown[i] - dt);
    }

    public event System.Action<int> Played;   // a slot's card was played

    public void Play(int slot)
    {
        var card = Get(slot);
        if (card == null) return;
        _cooldown[slot] = _span[slot] = card.cooldown;
        Changed?.Invoke();
        Played?.Invoke(slot);
    }

    // Off cooldown at once, for a tutorial that has the player play a card the moment it opens.
    public void MakeReady(int slot)
    {
        if (slot >= 0 && slot < _cooldown.Length) _cooldown[slot] = 0f;
    }
}
