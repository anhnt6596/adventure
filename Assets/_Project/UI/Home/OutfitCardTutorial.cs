using UnityEngine.UIElements;

// Raising a card's color (LevelDef.outfit): each of its items still wanting put on, and PROMOTE. An item the player has not got, or
// has put on another card, is given.
public sealed class OutfitCardTutorial : CardLesson
{
    public const string Id = "outfitCard";

    public OutfitCardTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id, card, "guide.outfit.menu") { }

    // The card it is time to teach with, or null: one raised already needs no lesson.
    public static CardDef Due(CardCollection cards, CardBattleConfig config) =>
        Asked(cards, config, Id, l => l.outfit) is CardDef card && cards.NextColor(card) != null ? card : null;

    protected override bool Done => Cards.Color(Card.id) > 0;

    protected override (VisualElement, string) Next()
    {
        Cards.GiveWanting(Card);
        return base.Next();
    }

    protected override (VisualElement, string) OnCard(CardPopup open) =>
        !open.OnGear ? (open.TargetOf(TipKind.Equip), "guide.outfit.gear")
        : Cards.CanPromote(Card) ? (open.TargetOf(TipKind.Promote), "guide.outfit.promote")
        : (open.TargetOf(TipKind.Equip), "guide.outfit.equip");
}
