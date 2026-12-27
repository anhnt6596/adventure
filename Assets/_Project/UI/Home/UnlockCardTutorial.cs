using System;
using UnityEngine.UIElements;

// The first time a card has the shards to be unlocked, once Level 1 is won (its prize): Back on the results of the win that gave
// them (CardBattleHUD.LeadBack), the menu, the Cards page in it, and UNLOCK on the card; then NewCardBattleTutorial.
public sealed class UnlockCardTutorial : HomeGuide
{
    public const string Id = "unlockCard";
    readonly CardDef _card;

    public UnlockCardTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id) => _card = card;

    // The card it is time to teach unlocking with, or null.
    public static CardDef Due(CardCollection cards, CardBattleConfig config) =>
        cards.LevelsWon > 0 && !cards.TutorialDone(Id) ? Array.Find(config.deck, cards.CanUnlock) : null;

    protected override void Finished() => Home.LeadToBattle("guide.unlock.back");

    protected override bool Done => Cards.Owns(_card.id);

    protected override (VisualElement, string) Next() => Home.OnCardsPage
        ? (Home.CollectionFace(_card.id)?.Q<Button>(className: "card__unlock"), "guide.unlock.tap")
        : Home.LobbyMenuOpen ? (Home.CardsTab, "guide.unlock.cards")
        : (Home.MenuButtonHere, "guide.unlock.menu");
}
