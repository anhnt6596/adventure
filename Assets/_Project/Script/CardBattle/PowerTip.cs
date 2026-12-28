using System;
using System.Linq;

public enum TipKind { None, Unlock, StoredChest, Equip, Promote, RankUp, Craft, LevelUp, Deck, ShopChest }

// One thing the player can do right now, with what they already have, to be stronger in the next battle.
public sealed class PowerTip
{
    public TipKind Kind { get; private set; }
    public CardDef Card { get; private set; }     // none for a chest
    public string Item { get; private set; }   // what to craft

    // The one most worth doing, by the order of TipKind; null when there is nothing.
    public static PowerTip Best(CardCollection cards, CardBattleConfig config)
    {
        CardDef Def(string id) => id == null ? null : Array.Find(config.deck, c => c != null && c.id == id);
        var deck = cards.Deck.Append(cards.Admiral).Select(Def).Where(c => c != null).ToList();
        PowerTip For(TipKind kind, CardDef card) => card == null ? null : new PowerTip { Kind = kind, Card = card };

        PowerTip Making()
        {
            foreach (var card in deck)
            {
                int slot = Slot(cards, card, (c, s) => Craftable(cards, c, s));
                if (slot >= 0) return new PowerTip { Kind = TipKind.Craft, Card = card, Item = cards.NextColor(card).items[slot] };
            }
            return null;
        }

        // A home-front card does not fight: unlocking it makes no battle easier.
        return For(TipKind.Unlock, config.deck.FirstOrDefault(c => c != null && c.Group != CardGroup.HomeFront && cards.CanUnlock(c)))
            ?? (cards.StoredChests > 0 ? new PowerTip { Kind = TipKind.StoredChest } : null)
            ?? For(TipKind.Equip, deck.FirstOrDefault(c => Slot(cards, c, cards.CanSlot) >= 0))
            ?? For(TipKind.Promote, deck.FirstOrDefault(cards.CanPromote))
            ?? For(TipKind.RankUp, deck.FirstOrDefault(cards.CanRankUp))
            ?? Making()
            ?? For(TipKind.LevelUp, deck.FirstOrDefault(cards.CanUpgrade))
            ?? (cards.Deck.Count < cards.DeckSize
                ? For(TipKind.Deck, config.deck.FirstOrDefault(c => cards.CanEquipCard(c) && cards.Owns(c.id) && !cards.InDeck(c.id))) : null)
            ?? (config.chests.Any(c => cards.ChestSold(c) && cards.CanOpenChest(c)) ? new PowerTip { Kind = TipKind.ShopChest } : null);
    }

    // An empty slot of the card's whose item can be made of parts the player holds.
    public static bool Craftable(CardCollection cards, CardDef card, int slot) =>
        cards.Owns(card.id) && !cards.Slotted(card.id, slot) && cards.CanCraft(cards.NextColor(card).items[slot]);

    static int Slot(CardCollection cards, CardDef card, Func<CardDef, int, bool> fits)
    {
        int count = cards.NextColor(card)?.items?.Length ?? 0;
        for (int s = 0; s < count; s++) if (fits(card, s)) return s;
        return -1;
    }
}
