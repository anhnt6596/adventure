using System;
using UnityEngine.UIElements;

// Once a level that asks for it is won (LevelDef.teachQuests): Back on its results (CardBattleHUD.Lead), the menu, the daily quests in
// it, and the first prize there claimed. The player is let go then. One who has claimed a quest before needs no lesson.
public sealed class QuestsTutorial : HomeGuide
{
    public const string Id = "quests";

    public QuestsTutorial(HomeView home, CardCollection cards) : base(home, cards, Id) { }

    public static bool Due(CardCollection cards, CardBattleConfig config) =>
        !cards.TutorialDone(Id) && Reached(cards, config) && !Over(cards);

    // The level it comes after is won.
    public static bool Reached(CardCollection cards, CardBattleConfig config) =>
        cards.Won(Array.FindIndex(config.levels, l => l.teachQuests));

    static bool Over(CardCollection cards) => cards.Lifetime(GoalStat.DailyClaims) > 0 || !cards.AnyQuestReady;

    protected override bool Done => Over(Cards);

    protected override (VisualElement, string) Next() =>
        Home.OnQuestsPage ? (Home.QuestClaim, "guide.quests.claim")
        : !Home.OnBattlePage ? default   // on some other page: out of the way until the player is back
        : Home.LobbyMenuOpen ? (Home.QuestsTab, "guide.quests.tab")
        : (Home.MenuButtonHere, "guide.quests.menu");
}
