using UnityEngine.UIElements;

// The first time a card can be unlocked: through the Cards tab, the card, Unlock, the card again and Use (or a deck
// slot, with the deck full). Done once the card is in the deck.
public sealed class UnlockTutorial : HomeGuide
{
    public const string Id = "unlock";
    readonly CardDef _card;

    public UnlockTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id) => _card = card;

    protected override bool Done => Cards.Owns(_card.id) && Cards.InDeck(_card.id);

    protected override (VisualElement, string) Next()
    {
        if (!Home.OnCardsPage) return (Home.CardsTab, "A new card is ready! Open Cards");
        if (!Cards.Owns(_card.id))
            return Home.MenuOpenFor(_card)
                ? (Home.MenuButtonOf("menu-button--upgrade"), "Unlock it")
                : (Home.CollectionFace(_card.id), "Tap the new card");
        if (Home.Swapping(_card)) return (Home.FirstDeckSlot, "Pick a deck card to swap it with");
        return Home.MenuOpenFor(_card)
            ? (Home.MenuButtonOf("menu-button--use"), "Put it in your deck")
            : (Home.CollectionFace(_card.id), "Tap it again to use it");
    }
}
