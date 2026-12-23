using UnityEngine.UIElements;

// The first time a card has the shards to be unlocked, once Level 1 is won (its prize is the bone thrower's): the menu,
// the Cards page in it, and UNLOCK on the card.
public sealed class UnlockCardTutorial : HomeGuide
{
    public const string Id = "unlockCard";
    readonly CardDef _card;

    public UnlockCardTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id) => _card = card;

    protected override bool Done => Cards.Owns(_card.id);

    protected override (VisualElement, string) Next() => Home.OnCardsPage
        ? (Home.CollectionFace(_card.id)?.Q<Button>(className: "card__unlock"), "guide.unlock.tap")
        : Home.LobbyMenuOpen ? (Home.CardsTab, "guide.unlock.cards")
        : (Home.MenuButtonHere, "guide.unlock.menu");
}
