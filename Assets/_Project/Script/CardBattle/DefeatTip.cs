using System.Linq;

// One tip for the defeat screen, read from the player's state, the most useful first: gear to put on, a color to
// raise, a star or a level to take, then a word on playing the deck brought.
public static class DefeatTip
{
    public static string For(CardCollection cards, CardBattleConfig config)
    {
        var deck = cards.Deck.Append(cards.Admiral).Select(id => config.deck.FirstOrDefault(c => c != null && c.id == id))
            .Where(c => c != null).ToList();

        foreach (var c in deck)
        {
            var step = cards.NextColor(c);
            if (step == null) continue;
            for (int s = 0; s < step.items.Length; s++)
                if (cards.CanSlot(c, s)) return $"You have gear for {c.displayName}. Put it on from its card.";
        }
        foreach (var c in deck)
            if (cards.CanPromote(c)) return $"{c.displayName}'s gear is full. Raise its color!";
        foreach (var c in deck)
            if (cards.CanRankUp(c)) return $"{c.displayName} has shards to spare. Give it a star!";
        foreach (var c in deck)
            if (cards.CanUpgrade(c)) return $"{c.displayName} can level up. Stronger dogs win fights.";

        if (deck.Any(c => c.kind == CardKind.Artillery || c.kind == CardKind.Admiral && c.skill == CardKind.Artillery))
            return "Drop cannon shells where the cats bunch up: one shell hits them all.";
        if (deck.Count(c => c.kind == CardKind.Troop) >= 2)
            return "Send dogs in together: a group wins fights one dog alone loses.";
        return "Level up your cards with Dog Coin to make them stronger.";
    }
}
