using UnityEngine.UIElements;

// Right after the first card is unlocked, or first raised a color, and celebrated: back out to the lobby and to Battle, straight into the next level.
// It goes with the lobby as the battle begins; without the energy for one it is over.
public sealed class NewCardBattleTutorial : HomeGuide
{
    public const string Id = "unlockCard.battle";

    readonly string _back;   // what it says over Back

    public NewCardBattleTutorial(HomeView home, CardCollection cards, string back) : base(home, cards, Id, closeIn: false) => _back = back;

    protected override bool Done => Cards.NextLevel < 0 || !Cards.CanAffordLevel(Cards.NextLevel);

    protected override (VisualElement, string) Next() => Home.Celebrating ? default
        : Home.OnBattlePage ? (Home.PlayButton, "guide.unlock.fight")
        : (Home.BackButtonHere, _back);
}
