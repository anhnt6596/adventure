using UnityEngine.UIElements;

// Back from the intro: the Shop, and the free chest there, which this first time gives the config's first card,
// unlocked and in the deck (CardCollection.FirstChest).
public sealed class FirstChestTutorial : HomeGuide
{
    public const string Id = "firstChest";
    readonly string _chest;

    public FirstChestTutorial(HomeView home, CardCollection cards, string chest) : base(home, cards, Id) => _chest = chest;

    protected override bool Done => !Cards.FirstChestDue;

    protected override (VisualElement, string) Next() => Home.OnShopPage
        ? (Home.OpenButtonOf(_chest), "Open your free chest")
        : (Home.ShopTab, "A free chest is waiting! Open the Shop");
}
