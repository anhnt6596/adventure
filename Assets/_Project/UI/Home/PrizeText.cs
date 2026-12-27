using System;
using Core.UI;

// What a prize is, in words.
public static class PrizeText
{
    // card: the card a card prize gave, or the item an item prize gave, when known.
    public static string Name(Prize prize, CardBattleConfig config, string card = null)
    {
        switch (prize.kind)
        {
            case PrizeKind.DogCoin: return L.Text("prep.coins");
            case PrizeKind.Gems: return L.Text("prep.gems");
            case PrizeKind.Chest: return ChestName(config, prize.chest);
            case PrizeKind.Energy: return L.Text("reward.energy");
            case PrizeKind.Xp: return L.Text("prep.xp");
            case PrizeKind.Item:
                return PrizeIcon.ItemOf(prize, config, card) is ItemDef item ? CardFace.ItemName(item.id, item.displayName) : L.Text("prep.randomItem");
        }
        return PrizeIcon.CardOf(prize, config, card) is CardDef def ? L.Text("hud.shards", CardFace.NameOf(def)) : L.Text("prep.random");
    }

    public static string ChestName(ChestDef chest) => chest.id switch
    {
        "basic" => L.Text("hud.chest.basic"),
        "premium" => L.Text("hud.chest.premium"),
        "gear" => L.Text("hud.chest.gear"),
        "great" => L.Text("wheel.great"),
        _ => chest.displayName
    };

    static string ChestName(CardBattleConfig config, string id) =>
        Array.Find(config.chests, c => c != null && c.id == id) is ChestDef chest ? ChestName(chest) : L.Text("hud.chest.basic");
}
