using System.Collections.Generic;
using UnityEngine;

// The cards the player can play right now, refilled from the deck by a weighted random draw:
// the card just played cannot come straight back, and a card grows likelier the longer it stays away.
public class Hand
{
    readonly CardDef[] _deck;
    readonly int[] _slots;        // deck index per slot, -1 = empty
    readonly float[] _weight;     // per deck index

    public int Size => _slots.Length;
    public event System.Action Changed;

    public Hand(CardDef[] deck, int size)
    {
        _deck = deck ?? new CardDef[0];
        _slots = new int[Mathf.Max(1, size)];
        _weight = new float[_deck.Length];
        Redraw();
    }

    public CardDef Get(int slot) => slot >= 0 && slot < _slots.Length && _slots[slot] >= 0 ? _deck[_slots[slot]] : null;

    public void Play(int slot)
    {
        if (Get(slot) == null) return;
        int played = _slots[slot];
        _slots[slot] = -1;
        Age();
        _weight[played] = 0f;
        _slots[slot] = Draw(played);
        Changed?.Invoke();
    }

    // Four fresh cards, every weight reset.
    public void Redraw()
    {
        var old = new HashSet<int>(_slots);
        for (int i = 0; i < _slots.Length; i++) _slots[i] = -1;
        for (int i = 0; i < _weight.Length; i++) _weight[i] = 1f;

        for (int i = 0; i < _slots.Length; i++)
            _slots[i] = DrawPreferring(old);
        Changed?.Invoke();
    }

    void Age()
    {
        for (int i = 0; i < _weight.Length; i++)
            if (!InHand(i)) _weight[i] += 1f;
    }

    bool InHand(int deckIndex)
    {
        for (int i = 0; i < _slots.Length; i++) if (_slots[i] == deckIndex) return true;
        return false;
    }

    // Weighted pick among cards not in the hand. The excluded card is only drawn when nothing else is left.
    int Draw(int excluded)
    {
        float total = 0f;
        for (int i = 0; i < _deck.Length; i++)
            if (!InHand(i) && i != excluded) total += Mathf.Max(0f, _weight[i]);

        if (total <= 0f)
        {
            for (int i = 0; i < _deck.Length; i++) if (!InHand(i)) return i;
            return -1;
        }

        float roll = Random.value * total;
        for (int i = 0; i < _deck.Length; i++)
        {
            if (InHand(i) || i == excluded) continue;
            roll -= Mathf.Max(0f, _weight[i]);
            if (roll <= 0f) return i;
        }
        for (int i = _deck.Length - 1; i >= 0; i--)
            if (!InHand(i) && i != excluded) return i;
        return -1;
    }

    int DrawPreferring(HashSet<int> avoid)
    {
        var fresh = new List<int>();
        var any = new List<int>();
        for (int i = 0; i < _deck.Length; i++)
        {
            if (InHand(i)) continue;
            any.Add(i);
            if (!avoid.Contains(i)) fresh.Add(i);
        }
        var pool = fresh.Count > 0 ? fresh : any;
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : -1;
    }
}
