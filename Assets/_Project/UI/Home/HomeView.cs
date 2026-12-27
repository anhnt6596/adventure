using System;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The lobby: the island, its buildings, the button into the furthest level, the one to the map and the menu. Everything else is
// a page or a popup the UI system lays over it (OpenCards, OpenShop, OpenMap...), and a back button only closes the topmost.
//
// UXML/USS live next to this file and MUST be named HomeView.* (the registry matches by file name). Data is pushed
// with Bind after Show, as the App-scope UISystem cannot resolve the battle scene's services.
public partial class HomeView : UIView
{
    public override UILayer DefaultLayer => UILayer.HUD;

    readonly VisualElement _root;
    readonly VisualElement _island;
    readonly PageHeader _header;   // the one there is, for the lobby and every full page: PlaceHeader
    readonly Button _battleButton, _stored;
    readonly VisualElement _playerXp;
    readonly Button _quests, _achievements;
    readonly Label _questsReady, _achievementsReady;
    readonly Label _playerLevel, _cardsNotice;
    readonly Button _adGems, _wheelTag, _dailyTag, _shopTag, _cardsItem;
    readonly Label _storedCount;

    CardCollection _cards;
    CardBattleConfig _config;
    IUISystem _ui;
    Action<int> _battle;
    DogIsland _dogIsland;
    HomeGuide _tutorial;

    public HomeView(VisualElement root) : base(root)
    {
        _root = root;
        _stored = root.Q<Button>("stored-chests");
        _storedCount = root.Q<Label>("stored-count");
        _playerLevel = root.Q<Label>("player-level");
        _cardsNotice = root.Q<Label>("cards-notice");
        _playerXp = root.Q<VisualElement>("player-xp");
        _stored.clicked += OpenStored;
        _adGems = root.Q<Button>("ad-gems");
        _adGems.clicked += OpenFreeGems;
        _quests = root.Q<Button>("quests");
        _achievements = root.Q<Button>("achievements");
        _questsReady = root.Q<Label>("quests-ready");
        _achievementsReady = root.Q<Label>("achievements-ready");
        _quests.clicked += OpenGoals<QuestsPage>;
        _achievements.clicked += OpenGoals<AchievementsPage>;
        (_dailyTag = root.Q<Button>("daily-login")).clicked += OpenDaily;
        (_wheelTag = root.Q<Button>("lucky-wheel")).clicked += OpenWheel;
        _island = root.Q<VisualElement>("page-battle");
        (_shopTag = root.Q<Button>("tab-shop")).clicked += OpenShop;
        (_cardsItem = root.Q<Button>("tab-cards")).clicked += () => OpenCards();
        _battleButton = root.Q<Button>("battle-button");
        _battleButton.clicked += BattleNow;
        _header = new PageHeader("", OpenEnergy, OpenCoins, OpenFreeGems);
        _header.Q<Button>(className: "menu-button").clicked += OpenLobbyMenu;
        root.schedule.Execute(() => { if (_cards != null) ShowFreeTags(); }).Every(1000);   // they come with the clock
        SetupLobby();
    }

    // Battle results reload the scene before the lobby can open the page asked for.
    static bool _deckAsked, _mapAsked, _chestsAsked, _shopAsked;
    static int _levelAsked = -1;
    static string _wantedAsked;
    internal static void RequestDeckOnReturn() => _deckAsked = true;
    // A chest won and not opened yet opens at once; with none, the chest shop.
    internal static void RequestChestsOnReturn() => _chestsAsked = true;
    internal static void RequestShopOnReturn() => _shopAsked = true;
    // The map turns to the level just opened by itself. level: that one's popup too, its button to fight pointed at.
    internal static void RequestMapOnReturn(int level = -1) => (_mapAsked, _levelAsked) = (true, level);
    // The map turned to a level, its popup open, for the item or card it gives.
    internal static void RequestMapFor(int level, string wanted) => (_mapAsked, _levelAsked, _wantedAsked) = (true, level, wanted);
    // For the editor's stage window: the homecoming plays when the lobby next opens, seen before or not.
    static bool _homecomingAsked;
    internal static void RequestHomecoming() => _homecomingAsked = true;

    public void Bind(CardCollection cards, CardBattleConfig config, IUISystem ui, Action<int> battle)
    {
        if (_cards != null) _cards.Changed -= Rebuild;
        if (_ui != null) _ui.PopupsChanged -= MakeWay;
        _cards = cards;
        _config = config;
        _ui = ui;
        _ui.PopupsChanged += MakeWay;
        _battle = battle;
        _cards.Changed += Rebuild;
        Current = this;
        _dailyOffered = false;
        PlaceHeader();
        if (_deckAsked) OpenCards(editDeck: true);
        if (_mapAsked && _wantedAsked != null) OpenMap(_levelAsked, _wantedAsked);
        else if (_mapAsked) OpenMap();
        if (_mapAsked && _wantedAsked == null && _levelAsked >= 0) 
        {
            bool lead = NextLevelTutorial.Due(_cards);
            var stage = _ui.Get<StageMap>().PickToFight(_levelAsked, urge: !lead);
            if (lead) Front.Add(_tutorial = new NextLevelTutorial(this, _cards, stage));
        }
        bool chests = _chestsAsked, shop = _shopAsked;
        _deckAsked = _mapAsked = _chestsAsked = _shopAsked = false;
        _levelAsked = -1;
        _wantedAsked = null;
        ShowIsland();
        Rebuild();
        if (chests && _cards.StoredChests > 0) OpenStored();
        else if (chests || shop) OpenShop();
    }

    public override void OnHide()
    {
        if (Current == this) Current = null;
        if (_dogIsland) _dogIsland.Rest();
        _homecoming?.Cancel();
        ClosePages();
        // They hold this scene's collection: the next one, bound when the lobby opens again, gets its own.
        _tutorial?.RemoveFromHierarchy();
        _tutorial = null;
        _levelUp?.RemoveFromHierarchy();
        _levelUp = null;
        if (_ui != null) _ui.PopupsChanged -= MakeWay;
        if (_cards != null) _cards.Changed -= Rebuild;
        base.OnHide();
    }

    // The island is not drawn while a full page lies over it, and first raised once it is seen; then it is kept.
    void ShowIsland()
    {
        if (Current != this) return;
        bool seen = !_ui.ScreenCovered;
        if (!_dogIsland)
        {
            if (seen) RaiseIsland();
        }
        else if (_dogIsland.gameObject.activeSelf != seen) _dogIsland.gameObject.SetActive(seen);
        else return;
        if (!seen) return;
        Rebuild();
        if (_dogIsland) _dogIsland.Look();   // in sight in the very frame the page goes
    }

    void Rebuild()
    {
        if (_cards == null) return;
        _playerXp.style.width = Length.Percent(_cards.XpToNext > 0 ? 100f * _cards.Xp / _cards.XpToNext : 100f);
        BuildStored();
        _cardsNotice.style.display = _cards.AnyCardReady ? DisplayStyle.Flex : DisplayStyle.None;
        ShowLevelUp();
        StartTutorial();
        ShowFreeTags();
        ShowBucket();
        if (_dogIsland)
        {
            _dogIsland.ShowHaggler(_cards.Had(CardKind.Haggler) != null);
            _dogIsland.ShowWheel(_cards.WheelOpen);
        }
        _quests.style.display = _cards.QuestsOpen ? DisplayStyle.Flex : DisplayStyle.None;
        _achievements.style.display = _cards.AchievementsOpen ? DisplayStyle.Flex : DisplayStyle.None;
        _questsReady.style.display = _cards.AnyQuestReady ? DisplayStyle.Flex : DisplayStyle.None;
        _achievementsReady.style.display = _cards.AnyAchievementReady ? DisplayStyle.Flex : DisplayStyle.None;

        _header.Show(_cards);
        RefreshLobby();
        OfferDaily();
    }

    // These labels stand on the island only while there is something free to take there. The building opens its feature
    // at any time.
    void ShowFreeTags()
    {
        static void Show(VisualElement tag, bool on) => tag.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        Show(_wheelTag, _cards.WheelFreeLeft > 0);   // a turn for an ad does not count
        Show(_adGems, _cards.AdGemsLeft > 0);
        Show(_dailyTag, _cards.LoginReady);
    }

    const string HomecomingId = "story.homecoming";
    System.Threading.CancellationTokenSource _homecoming;

    async UniTask PlayHomecoming()
    {
        using var source = new System.Threading.CancellationTokenSource();
        _homecoming = source;
        var cards = _cards;
        try
        {
            ClosePages();
            await Homecoming.Run(_root, _dogIsland, cards.Admiral, source.Token);
            source.Token.ThrowIfCancellationRequested();
            cards.MarkTutorial(HomecomingId);
        }
        finally
        {
            _homecoming = null;
        }
        if (_cards == cards) StartTutorial();
    }

    bool _guideWaits;

    // Once the level-up popup is out of the way and no other guide is running: back from the intro, the guide to
    // the free chest that gives the first new card, then the one into Level 1; after it, the one to unlocking a card, the one to its items, and the one to a card a player level gives.
    void StartTutorial()
    {
        _guideWaits = FrontPage is StageMap;   // until the player is done with the map
        if (_homecoming != null || _guideWaits) return;
        if (_tutorial != null && _tutorial.panel != null || _levelUp != null && _levelUp.panel != null) return;
        _tutorial = null;
        if (_homecomingAsked || _cards.TutorialDone(IntroScript.Id) && !_cards.TutorialDone(HomecomingId)
            && _cards.LevelsWon == 0 && !_cards.TutorialDone(FirstChestTutorial.Id))
        {
            _homecomingAsked = false;
            PlayHomecoming().Forget();
            return;
        }
        var free = _cards.FirstShopChest;
        if (_cards.FirstChestDue && free != null) _tutorial = new FirstChestTutorial(this, _cards, free.id);
        else if (_cards.LevelsWon == 0 && !_cards.TutorialDone(PlayLevelTutorial.Id))
            _tutorial = new PlayLevelTutorial(this, _cards);
        else if (UnlockCardTutorial.Due(_cards, _config) is CardDef ready)
            _tutorial = new UnlockCardTutorial(this, _cards, ready);
        else if (OutfitCardTutorial.Due(_cards, _config) is CardDef bare)
            _tutorial = new OutfitCardTutorial(this, _cards, bare);
        if (_tutorial != null) Front.Add(_tutorial);
    }

    internal void LeadToBattle(string backHint) => Front.Add(_tutorial = new NewCardBattleTutorial(this, _cards, backHint));

    // A guide has been followed to its end: the next one, if one is due.
    internal void GuideOver() => StartTutorial();

    // What a guide points at, as the page stands now.
    internal bool PopupOver => _ui.GetTopPopup() is { } top && top is not IUnderHeader;   // it hides the page guided on
    internal bool Celebrating => Front.Q("card-reveal") != null;   // CardFace.Celebrate
    internal bool OnBattlePage => FrontPage == null;
    internal bool OnShopPage => FrontPage is ShopPage;
    internal bool OnCardsPage => FrontPage is CardsPage;
    internal CardPopup OpenCard => FrontPage as CardPopup;
    internal VisualElement ShopTab => _shopTag;
    internal VisualElement CardsTab => _cardsItem;   // in the lobby's menu: shown only while that is open
    internal VisualElement MenuButtonHere => _header.Q(className: "menu-button");
    internal VisualElement BackButtonHere => FrontPage?.Root.Q(className: "corner-back");
    internal VisualElement PlayButton => _battleButton;
    internal VisualElement CollectionFace(string id) => _ui.Get<CardsPage>()?.CollectionFace(id);
    internal VisualElement OpenButtonOf(string chestId) => _ui.Get<ShopPage>()?.OpenButtonOf(chestId);
    internal VisualElement UnlockButtonOf(CardDef card) => CollectionFace(card.id)?.Q<Button>(className: "card__unlock");
    internal void Reveal(VisualElement e)
    {
        _ui.Get<CardsPage>()?.Reveal(e);
        _ui.Get<AchievementsPage>()?.Reveal(e);
    }

    // Player levels reached and not shown yet: the level-up popup, once.
    LevelUpPopup _levelUp;

    void ShowLevelUp()
    {
        if (_cards.PlayerLevel <= _cards.LevelShown || _levelUp != null && _levelUp.panel != null) return;
        _levelUp = new LevelUpPopup(_cards, _config);
        Open(_levelUp);
    }

    // Chests won and not opened yet: shown as one chest with how many, gone when there are none.
    void BuildStored()
    {
        int n = _cards.StoredChests;
        _stored.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _storedCount.text = n.ToString();
    }

    // Opens the oldest; the popup's OK goes on to the next while there are more.
    void OpenStored()
    {
        var opened = _cards?.OpenStored();
        if (opened == null) return;
        _ui?.Show<ChestPopup>()?.Bind(opened.Value.chest, opened.Value.drops, _cards, _config, fromStore: true);
    }

    // Test cheat, from the editor's chest window: opens a chest whatever its timer, with the same opening as the shop.
    public static HomeView Current { get; private set; }

    public CardCollection Cards => _cards;   // for the editor's card cheats

    public void DebugOpenChest(ChestDef chest)
    {
        var drops = _cards?.DebugOpenChest(chest);
        if (drops == null) return;
        _ui?.Show<ChestPopup>()?.Bind(chest, drops, _cards, _config);
    }

}
