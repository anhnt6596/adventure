using System.Linq;
using UnityEngine.UIElements;

// Once a player level's achievement gives the shards of a new card: Back on the results of the win that reached it
// (CardBattleHUD.LeadBack), the menu, the achievements in it, CLAIM, then the Cards page and UNLOCK; then NewCardBattleTutorial.
public sealed class GiftCardTutorial : HomeGuide
{
    public const string Id = "giftCard";
    readonly AchievementDef _gift;
    readonly CardDef _card;

    public GiftCardTutorial(HomeView home, CardCollection cards, (AchievementDef gift, CardDef card) due) : base(home, cards, Id) =>
        (_gift, _card) = due;

    // The achievement to claim and the card it is enough to unlock, or null: one the player has already needs no lesson.
    public static (AchievementDef gift, CardDef card)? Due(CardCollection cards, CardBattleConfig config)
    {
        if (cards.TutorialDone(Id) || !cards.AchievementsOpen) return null;
        foreach (var gift in config.achievements.Where(a => a != null && a.stat == GoalStat.PlayerLevel && cards.AchievementReady(a)))
            foreach (var prize in cards.NextMilestone(gift).Value.prizes.Where(p => p.kind == PrizeKind.Card && !cards.Owns(p.card)))
                if (config.deck.FirstOrDefault(c => c != null && c.id == prize.card) is CardDef card
                    && cards.Shards(card.id) + prize.amount >= cards.UnlockShards(card)) return (gift, card);
        return null;
    }

    bool Claimable => Cards.AchievementReady(_gift);

    // Claimed but without the coins to unlock it, there is nothing more to show.
    protected override bool Done => Cards.Owns(_card.id) || !Claimable && !Cards.CanUnlock(_card);

    protected override void Finished()
    {
        if (Cards.Owns(_card.id)) Home.LeadToBattle("guide.unlock.back");
    }

    protected override (VisualElement, string) Next()
    {
        if (Claimable)
            return Home.OnAchievementsPage ? (Home.ClaimButtonOf(_gift), "guide.gift.claim")
                : Home.LobbyMenuOpen ? (Home.AchievementsTab, "guide.gift.achievements")
                : (Home.MenuButtonHere, "guide.gift.menu");
        return Home.OnCardsPage ? (Home.UnlockButtonOf(_card), "guide.unlock.tap")
            : Home.LobbyMenuOpen ? (Home.CardsTab, "guide.unlock.cards")
            : (Home.MenuButtonHere, "guide.unlock.menu");
    }
}
