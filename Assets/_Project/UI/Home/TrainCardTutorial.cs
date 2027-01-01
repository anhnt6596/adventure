using System.Linq;
using UnityEngine.UIElements;

// Making a card stronger for the first time (LevelDef.train): LEVEL UP once, then every item for it in the bag put on. Coin short
// of the level is given. What is done already is passed over.
public sealed class TrainCardTutorial : CardLesson
{
    public const string Id = "trainCard";

    public TrainCardTutorial(HomeView home, CardCollection cards, CardDef card) : base(home, cards, Id, card, "guide.train.menu") { }

    // The card it is time to teach with, or null.
    public static CardDef Due(CardCollection cards, CardBattleConfig config) =>
        Asked(cards, config, Id, l => l.train) is CardDef card && (ToLevel(cards, card) || ToEquip(cards, card)) ? card : null;

    static bool ToLevel(CardCollection cards, CardDef card) => cards.Level(card.id) == 1 && cards.NextCost(card, out _);
    static bool ToEquip(CardCollection cards, CardDef card) =>
        cards.NextColor(card) is ColorStep step && Enumerable.Range(0, step.items.Length).Any(slot => cards.CanSlot(card, slot));

    protected override bool Done => !ToLevel(Cards, Card) && !ToEquip(Cards, Card);

    protected override (VisualElement, string) Next()
    {
        if (ToLevel(Cards, Card)) Cards.GiveLevelCost(Card);
        return base.Next();
    }

    protected override (VisualElement, string) OnCard(CardPopup open) =>
        ToLevel(Cards, Card) ? (open.TargetOf(TipKind.LevelUp), "guide.train.level")
        : (open.TargetOf(TipKind.Equip), open.OnGear ? "guide.outfit.equip" : "guide.outfit.gear");
}
