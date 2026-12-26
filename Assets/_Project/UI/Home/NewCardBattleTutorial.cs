using UnityEngine.UIElements;

// Right after the first card is unlocked and celebrated: back out of the Cards page and to Battle, straight into the next level.
// It goes with the lobby as the battle begins; without the energy for one it is over.
public sealed class NewCardBattleTutorial : HomeGuide
{
    public const string Id = "unlockCard.battle";

    public NewCardBattleTutorial(HomeView home, CardCollection cards) : base(home, cards, Id) { }

    protected override bool Done => Cards.NextLevel < 0 || !Cards.CanAffordLevel(Cards.NextLevel);

    protected override (VisualElement, string) Next() => Home.Celebrating ? default
        : Home.OnBattlePage ? (Home.PlayButton, "guide.unlock.fight")
        : (Home.BackButtonHere, "guide.unlock.back");
}
