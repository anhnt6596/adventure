using UnityEngine.UIElements;

// Once, after the first level is won: the button on its results to the level just opened (CardBattleHUD.Lead) has brought the
// player to the map with that level's popup up; now its Battle. Closing the popup is the end of it.
public sealed class NextLevelTutorial : HomeGuide
{
    public const string Id = "nextLevel";
    readonly StagePopup _stage;

    public NextLevelTutorial(HomeView home, CardCollection cards, StagePopup stage) : base(home, cards, Id, closeIn: false) => _stage = stage;

    public static bool Due(CardCollection cards) => cards.LevelsWon == 1 && !cards.TutorialDone(Id);

    protected override bool Done => _stage.panel == null;

    protected override (VisualElement, string) Next() => (_stage.FightButton, "guide.next.fight");
}
