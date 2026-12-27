using System;
using UnityEngine.UIElements;

// Once a level that asks for it is won (LevelDef.outfit): Back on its results (CardBattleHUD.LeadBack), the menu, the Cards page in it,
// the card, each of its items put on, and PROMOTE; then NewCardBattleTutorial. An item the player has not got, or has put on another
// card, is given.
public sealed class OutfitCardTutorial : HomeGuide
{
    public const string Id = "outfitCard";
    readonly CardDef _card;

    public OutfitCardTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id) => _card = card;

    // The card it is time to teach with, or null: one raised already needs no lesson.
    public static CardDef Due(CardCollection cards, CardBattleConfig config)
    {
        if (cards.TutorialDone(Id)) return null;
        int level = Array.FindIndex(config.levels, l => !string.IsNullOrEmpty(l.outfit));
        if (!cards.Won(level)) return null;
        var card = Array.Find(config.deck, c => c != null && c.id == config.levels[level].outfit);
        return card != null && cards.Owns(card.id) && cards.Color(card.id) == 0 && cards.NextColor(card) != null ? card : null;
    }

    protected override void Finished() => Home.LeadToBattle("guide.outfit.back");

    protected override bool Done => Cards.Color(_card.id) > 0;

    protected override (VisualElement, string) Next()
    {
        Cards.GiveWanting(_card);
        if (Home.OpenCard is CardPopup open)
            return open.Card != _card ? (Home.BackButtonHere, "guide.outfit.other")
                : !open.OnGear ? (open.TargetOf(TipKind.Equip), "guide.outfit.gear")
                : Cards.CanPromote(_card) ? (open.TargetOf(TipKind.Promote), "guide.outfit.promote")
                : (open.TargetOf(TipKind.Equip), "guide.outfit.equip");
        return Home.OnCardsPage ? (Home.CollectionFace(_card.id), "guide.outfit.card")
            : Home.LobbyMenuOpen ? (Home.CardsTab, "guide.unlock.cards")
            : (Home.MenuButtonHere, "guide.outfit.menu");
    }
}
