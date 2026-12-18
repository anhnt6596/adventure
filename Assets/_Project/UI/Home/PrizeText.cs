// How a prize reads: in full once given, and short on a wheel slice or a login day's tile.
public static class PrizeText
{
    // card: the card a card prize gave, when known.
    public static string Full(Prize prize, CardBattleConfig config, string card = null) => prize.kind switch
    {
        PrizeKind.DogCoin => $"{prize.amount} Dog Coin",
        PrizeKind.Gems => $"{prize.amount} Gems",
        PrizeKind.Chest => $"{(prize.amount > 1 ? prize.amount + " x " : "")}{ChestName(config, prize.chest)}",
        _ => $"{CardName(config, card ?? prize.card)} +{prize.amount} shard{(prize.amount == 1 ? "" : "s")}",
    };

    public static string Short(Prize prize, CardBattleConfig config) => prize.kind switch
    {
        PrizeKind.DogCoin => $"{prize.amount}\nCoin",
        PrizeKind.Gems => $"{prize.amount}\nGems",
        PrizeKind.Chest => $"{(prize.amount > 1 ? prize.amount + " x\n" : "")}{ChestName(config, prize.chest).Replace(' ', '\n')}",
        PrizeKind.RandomCard => $"{prize.stars}★\ncard",
        _ => $"{CardName(config, prize.card)}\nx{prize.amount}",
    };

    static string ChestName(CardBattleConfig config, string id)
    {
        foreach (var c in config.chests) if (c != null && c.id == id) return c.displayName;
        return "Chest";
    }

    public static string CardName(CardBattleConfig config, string id)
    {
        foreach (var c in config.deck) if (c != null && c.id == id) return c.displayName;
        return "A card";
    }
}
