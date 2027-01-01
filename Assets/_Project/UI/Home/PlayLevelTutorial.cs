using UnityEngine.UIElements;

// After the first chest: the Battle page and Play, into Level 1. Gone once Level 1 has been won.
public sealed class PlayLevelTutorial : HomeGuide
{
    public const string Id = "playLevel";

    public PlayLevelTutorial(HomeView home, CardCollection cards) : base(home, cards, Id, closeIn: false) { }

    protected override bool Done => Cards.LevelsWon > 0;

    protected override (VisualElement, string) Next() => Home.OnBattlePage
        ? (Home.PlayButton, "guide.level.play")
        : (Home.BackButtonHere, "guide.level.battle");
}
