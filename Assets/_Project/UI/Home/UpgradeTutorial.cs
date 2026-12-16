using UnityEngine.UIElements;

// The first time a card can be levelled up: through the Cards tab, the card, and Upgrade. Done once it has gone up.
public sealed class UpgradeTutorial : HomeGuide
{
    public const string Id = "upgrade";
    readonly CardDef _card;
    readonly int _from;

    public UpgradeTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id)
    {
        _card = card;
        _from = cards.Level(card.id);
    }

    protected override bool Done => Cards.Level(_card.id) > _from;

    protected override (VisualElement, string) Next()
    {
        if (!Home.OnCardsPage) return (Home.CardsTab, "A card can be upgraded! Open Cards");
        return Home.MenuOpenFor(_card)
            ? (Home.MenuButtonOf("menu-button--upgrade"), "Upgrade it")
            : (Home.CardFaceOf(_card.id), "Tap the card");
    }
}
