using UnityEngine.UIElements;

// The towers lesson, once the shop's tower chest is out: the free tower chest (it gives the arrow tower's shards),
// unlocking the arrow tower and putting it in the deck; then straight into the practice match, which teaches
// building (TrainingScript).
public sealed class TowerTutorial : HomeGuide
{
    public const string Id = "tower";
    readonly CardDef _tower;
    readonly string _chest;

    // tower: the card the chest gives; chest: the shop chest that gives it.
    public TowerTutorial(HomeView home, CardCollection cards, CardDef tower, string chest) : base(home, cards, Id)
    {
        _tower = tower;
        _chest = chest;
    }

    protected override bool Done => Cards.Owns(_tower.id) && Cards.InDeck(_tower.id);

    protected override void Finished() => Home.PlayTraining();

    protected override (VisualElement, string) Next()
    {
        if (!Cards.Owns(_tower.id) && Cards.Shards(_tower.id) < Cards.UnlockShards(_tower))
            return Home.OnShopPage
                ? (Home.OpenButtonOf(_chest), "Open the free tower chest")
                : (Home.ShopTab, "Towers are here! Open the Shop");
        if (!Home.OnCardsPage) return (Home.CardsTab, "Put the tower in your deck: open Cards");
        if (!Cards.Owns(_tower.id))
            return Home.MenuOpenFor(_tower)
                ? (Home.MenuButtonOf("menu-button--upgrade"), "Unlock it")
                : (Home.CollectionFace(_tower.id), "Tap the tower card");
        if (Home.Swapping(_tower)) return (Home.FirstDeckSlot, "Pick a deck card to swap it with");
        return Home.MenuOpenFor(_tower)
            ? (Home.MenuButtonOf("menu-button--use"), "Put it in your deck")
            : (Home.CollectionFace(_tower.id), "Tap it again to use it");
    }
}
