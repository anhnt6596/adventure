using System;
using UnityEngine.UIElements;

// A prize as a picture, for whatever shows one (the wheel, the daily gifts): the caller sizes it by a class of its own.
public static class PrizeIcon
{
    // The card whose shards a prize is; null for any other prize, and for a card not drawn yet.
    public static CardDef CardOf(Prize prize, CardBattleConfig config, string card = null)
    {
        string id = string.IsNullOrEmpty(card) ? prize.kind == PrizeKind.Card ? prize.card : null : card;
        return string.IsNullOrEmpty(id) ? null : Array.Find(config.deck, c => c != null && c.id == id);
    }

    // card: the card a card prize gave, when known.
    public static VisualElement Of(Prize prize, CardBattleConfig config, string card = null)
    {
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        if (CardOf(prize, config, card) is CardDef def)
        {
            icon.AddToClassList("prize-card");
            icon.style.backgroundImage = CardPortrait.For(def);
            return icon;
        }
        icon.AddToClassList(prize.kind switch
        {
            PrizeKind.DogCoin => "icon--coin",
            PrizeKind.Gems => "icon--gem",
            PrizeKind.Chest => "icon--menu-chest",
            _ => "icon--menu-cards"
        });
        icon.EnableInClassList("prize-great", prize.kind == PrizeKind.Chest && prize.chest == "great");
        return icon;
    }
}
