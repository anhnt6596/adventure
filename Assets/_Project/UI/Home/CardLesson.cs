using System;
using UnityEngine.UIElements;

// A lesson on one card's own page, due once a level that asks for it is won: Back on its results (CardBattleHUD.Lead), the menu,
// the Cards page in it, the card, and then what is to be done there (OnCard); then NewCardBattleTutorial.
public abstract class CardLesson : HomeGuide
{
    protected readonly CardDef Card;
    readonly string _menuHint;

    protected CardLesson(HomeView home, CardCollection cards, string id, CardDef card, string menuHint) : base(home, cards, id) =>
        (Card, _menuHint) = (card, menuHint);

    // The card a won level asks the lesson for, owned and not yet raised in color; else null.
    protected static CardDef Asked(CardCollection cards, CardBattleConfig config, string id, Func<LevelDef, string> asks)
    {
        if (cards.TutorialDone(id)) return null;
        int level = Array.FindIndex(config.levels, l => !string.IsNullOrEmpty(asks(l)));
        if (!cards.Won(level)) return null;
        var card = Array.Find(config.deck, c => c != null && c.id == asks(config.levels[level]));
        return card != null && cards.Owns(card.id) && cards.Color(card.id) == 0 ? card : null;
    }

    protected abstract (VisualElement, string) OnCard(CardPopup open);

    protected override void Finished() => Home.LeadToBattle("guide.outfit.back");

    protected override (VisualElement, string) Next()
    {
        if (Home.OpenCard is CardPopup open)
            return open.Card != Card ? (Home.BackButtonHere, "guide.outfit.other") : OnCard(open);
        return Home.OnCardsPage ? (Home.CollectionFace(Card.id), "guide.outfit.card")
            : Home.LobbyMenuOpen ? (Home.CardsTab, "guide.unlock.cards")
            : (Home.MenuButtonHere, _menuHint);
    }
}
