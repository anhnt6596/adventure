using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The menu outside battle, laid out the way card games lay theirs: coins along the top, the tab bar along the
// bottom. Battle shows the stage: its levels as a row of stops, cleared, open or locked, the one picked with the
// cards it is played with, and the button into it. Cards is a full-screen page over both bars (UI_DESIGN Cards
// page): the admirals and the other cards, owned first and the ones still to
// unlock greyed after them; its back button returns to the page it was opened from.
//
// Shop holds the chests: each for Dog Coin or gems, or free when it can be, opened there and then (ChestPopup),
// its cards turned over one by one; while it is not free it shows how long is left.
//
// In the deck editor a card opens a menu: Info (CardPopup), Use or Remove, and Upgrade when the shards and
// coins are there. Use on a card outside a full deck asks for a deck card to swap with; the deck lights up until
// one is tapped or the swap is cancelled.
//
// UXML/USS live next to this file and MUST be named HomeView.* (the registry matches by file name). Data is pushed
// with Bind after Show, as the App-scope UISystem cannot resolve the battle scene's services.
public partial class HomeView : UIView
{
    public override UILayer DefaultLayer => UILayer.HUD;

    enum Page { Battle, Cards, Shop }

    readonly VisualElement _root;
    readonly Label _gems;
    readonly Label _coins, _battleEmpty, _deckCount, _levelName;
    readonly VisualElement _shopGrid;
    readonly VisualElement _battleDeck, _deckGrid, _admiralSlot, _menu, _swapBanner, _levelPath;
    readonly PageHeader _cardsHeader, _shopHeader;
    const float DeckZoom = 150f / CardFace.Width;    // the deck's slots, smaller than the list's cards
    const float StripZoom = 86f / CardFace.Width;    // the deck under the stage
    readonly Button _battleButton, _stored;
    readonly VisualElement _playerXp;
    readonly Button _quests, _achievements;
    readonly Label _questsReady, _achievementsReady;
    readonly Label _playerLevel, _cardsNotice, _energyCount, _energyNext;
    readonly Button _skipButton;
    readonly Button _adGems, _wheelTag, _dailyTag;
    readonly Label _storedCount;
    readonly Dictionary<Page, (Button tab, VisualElement page)> _pages = new Dictionary<Page, (Button, VisualElement)>();

    CardCollection _cards;
    CardBattleConfig _config;
    IUISystem _ui;
    Action<int> _battle;
    Page _page = Page.Battle;
    DogIsland _dogIsland;
    Page _back = Page.Battle;   // where the Cards page's back button returns
    Action _shopBack;   // brings back the screen the shop was opened from; none, its back button returns to the island
    int _level = -1;     // the level picked on the stage
    CardDef _picked;      // the card whose menu is open
    CardDef _using;       // the card waiting for a deck slot to swap into
    readonly ScrollView _cardsScroll;
    readonly Dictionary<string, VisualElement> _collectionFaces = new Dictionary<string, VisualElement>();
    readonly VisualElement _deckTabsBattle, _deckTabsCards, _deckEditor;
    bool _editingDeck;
    HomeGuide _tutorial;
    readonly DeckDrag _drag;
    // Carrying cards in and out of the deck is off: taps misfired as drags. The card menu's Use/Remove does it.
    const bool DragCards = false;

    public HomeView(VisualElement root) : base(root)
    {
        _root = root;
        _coins = root.Q<Label>("coins");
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
        _quests.clicked += () => { if (_cards != null) Open(new GoalsPopup(_cards, _config, _ui, false)); };
        _achievements.clicked += () => { if (_cards != null) Open(new GoalsPopup(_cards, _config, _ui, true)); };
        (_dailyTag = root.Q<Button>("daily-login")).clicked += OpenDaily;
        (_wheelTag = root.Q<Button>("lucky-wheel")).clicked += OpenWheel;
        _gems = root.Q<Label>("gems");
        _battleEmpty = root.Q<Label>("battle-empty");
        _deckCount = root.Q<Label>("deck-count");
        _battleDeck = root.Q<VisualElement>("battle-deck");
        _deckGrid = root.Q<VisualElement>("deck-grid");
        _admiralSlot = root.Q<VisualElement>("admiral-slot");
        _shopGrid = root.Q<VisualElement>("shop-grid");
        _deckTabsBattle = root.Q<VisualElement>("deck-tabs-battle");
        _deckTabsCards = root.Q<VisualElement>("deck-tabs-cards");
        _deckEditor = root.Q<VisualElement>("deck-editor");
        var scroll = _cardsScroll = root.Q<ScrollView>("cards-scroll");
        scroll.contentContainer.AddToClassList("cards-list__content");
        var dragScroll = Kit.Swipe(scroll);
        _drag = new DeckDrag(root, dragScroll);
        _menu = root.Q<VisualElement>("card-menu");
        _swapBanner = root.Q<VisualElement>("swap-banner");
        _levelPath = root.Q<VisualElement>("level-path");
        _levelName = root.Q<Label>("level-name");
        _battleButton = root.Q<Button>("battle-button");
        _battleButton.clicked += BattleNow;
        _skipButton = root.Q<Button>("skip-button");
        _skipButton.clicked += Skip;
        _energyCount = root.Q<Label>("energy-count");
        _energyNext = root.Q<Label>("energy-next");
        root.Q<Button>("energy").clicked += OpenEnergy;
        root.schedule.Execute(ShowEnergy).Every(1000);
        var cancel = root.Q<Button>("swap-cancel");
        Kit.Dress(cancel, Kit.Role.Blue, Kit.Size.Medium);
        cancel.clicked += () => { _using = null; Rebuild(); };

        // The Cards page's frame: header, sort and corner back button.
        var cardsPage = root.Q<VisualElement>("page-cards");
        _cardsHeader = new PageHeader("", OpenEnergy, OpenFreeGems);
        _shopHeader = new PageHeader("", OpenEnergy, OpenFreeGems);
        root.Q<VisualElement>("page-shop").Add(_shopHeader);
        cardsPage.Add(_cardsHeader);
        Kit.Dress(root.Q<Button>("sort-button"), Kit.Role.Blue, Kit.Size.Icon);
        cardsPage.Add(Kit.CornerBack(() => Show(_back)));

        _pages[Page.Battle] = (root.Q<Button>("tab-battle"), root.Q<VisualElement>("page-battle"));
        _pages[Page.Cards] = (root.Q<Button>("tab-cards"), root.Q<VisualElement>("page-cards"));
        _pages[Page.Shop] = (root.Q<Button>("tab-shop"), root.Q<VisualElement>("page-shop"));
        foreach (var kv in _pages)
        {
            var page = kv.Key;
            kv.Value.tab.clicked += () =>
            {
                if (page == Page.Battle && _shopBack != null) _shopBack();   // the shop's back button
                else Show(page);
            };
        }

#if UNITY_EDITOR
        var cheats = root.Q("cheats");
        cheats.Add(EditorUi.Button("+1000 Dog Coins", () => _cards?.DebugAddCoins(1000)));
        cheats.Add(EditorUi.Button("+100 Gems", () => _cards?.DebugAddGems(100)));
        cheats.Add(EditorUi.Button("+10 shards each", () => _cards?.DebugShardsAll(10)));
        cheats.Add(EditorUi.Button("Unlock all", () => _cards?.DebugUnlockAll()));
        cheats.Add(EditorUi.Button("Reset", () => _cards?.DebugReset()));
#endif

        // The shop's timers count down.
        root.schedule.Execute(RefreshOffers).Every(1000);

        // A tap anywhere but a card or its menu closes the menu.
        root.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_picked == null || e.target is VisualElement v && (v == _menu || _menu.Contains(v))) return;
            CloseMenu();
        }, TrickleDown.TrickleDown);
        SetupLobby();
    }

    // Battle results reload the scene before the lobby can open its requested tab.
    static (Page page, bool editDeck, string card)? _asked;
    // card: the one the player was looking at, which the shop's back button opens again.
    internal static void RequestShopOnReturn(string card = null) => _asked = (Page.Shop, false, card);
    internal static void RequestDeckOnReturn() => _asked = (Page.Cards, true, null);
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
        var (page, editDeck, card) = _asked ?? (_page, false, null);
        _asked = null;
        Show(page, editDeck);
        if (card != null) _shopBack = () => { Show(Page.Cards); _back = Page.Battle; OpenDetails(Def(card)); };
    }

    public override void OnHide()
    {
        if (_dogIsland) _dogIsland.Close();
        _dogIsland = null;
        _homecoming?.Cancel();
        ClosePreparation();
        // They hold this scene's collection: the next one, bound when the lobby opens again, gets its own.
        _tutorial?.RemoveFromHierarchy();
        _tutorial = null;
        _levelUp?.RemoveFromHierarchy();
        _levelUp = null;
        if (_ui != null) _ui.PopupsChanged -= MakeWay;
        if (Current == this) Current = null;
        if (_cards != null) _cards.Changed -= Rebuild;
        base.OnHide();
    }

    void Show(Page page, bool editDeck = false)
    {
        _shopBack = null;
        if (page == Page.Cards && _page != Page.Cards) _back = _page;
        _editingDeck = page == Page.Cards && editDeck;
        _cardsHeader.Title = _editingDeck ? L.Text("cards.editDeck") : L.Text("cards.title");
        _pages[Page.Cards].tab.text = L.Text("cards.title");
        _swapBanner.Q<Label>("swap-text").text = L.Text("cards.swap");
        _swapBanner.Q<Button>("swap-cancel").text = L.Text("cards.cancel");
        if (page == Page.Cards) _cardsScroll.scrollOffset = Vector2.zero;
        _page = page;
        _wallet.style.display = page == Page.Battle ? DisplayStyle.Flex : DisplayStyle.None;   // the others have theirs in the header
        _using = null;
        CloseMenu();
        foreach (var kv in _pages)
        {
            kv.Value.tab.EnableInClassList("tab--selected", kv.Key == page);
            kv.Value.page.EnableInClassList("page--shown", kv.Key == page);
        }
        if (!_dogIsland && page == Page.Battle) RaiseIsland();
        if (_dogIsland) _dogIsland.gameObject.SetActive(page == Page.Battle);
        Rebuild();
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
        var goals = _cards.GoalsOpen ? DisplayStyle.Flex : DisplayStyle.None;
        _quests.style.display = _achievements.style.display = goals;
        _questsReady.style.display = _cards.AnyQuestReady ? DisplayStyle.Flex : DisplayStyle.None;
        _achievementsReady.style.display = _cards.AnyAchievementReady ? DisplayStyle.Flex : DisplayStyle.None;

        BuildStage();
        BuildShop();
        BuildDeckTabs(_deckTabsBattle, false);
        var edit = new Button(() => OpenPreparation(true)) { text = L.Text("cards.editDeck") };
        edit.AddToClassList("deck-tab");
        _deckTabsBattle.Add(edit);

        _cardsHeader.Show(_cards);
        _shopHeader.Show(_cards);
        bool showDeck = _editingDeck || _using != null;
        _deckEditor.style.display = showDeck ? DisplayStyle.Flex : DisplayStyle.None;
        if (showDeck) BuildDeckEditor();
        BuildCollection();
        _swapBanner.EnableInClassList("swap-banner--shown", _using != null);
        RefreshLobby();
        _preparation?.Refresh();
    }

    void BuildDeckEditor()
    {
        BuildDeckTabs(_deckTabsCards, true);
        _deckCount.text = $"{_cards.Deck.Count}/{_cards.DeckSize}";
        _admiralSlot.Clear();
        var admiral = Def(_cards.Admiral);
        if (admiral != null)
        {
            var view = CardFace.Slot(admiral, _cards, out var face, DeckZoom);
            if (_cards.CardReady(admiral)) Kit.Notice(face);
            view.RegisterCallback<ClickEvent>(_ => OpenMenu(admiral, face));
            _admiralSlot.Add(view);
        }
        _deckGrid.Clear();
        for (int i = 0; i < _cards.DeckSize; i++)
        {
            int slot = i;
            if (i < _cards.Deck.Count)
            {
                var card = Def(_cards.Deck[i]);
                var view = CardFace.Slot(card, _cards, out var face, DeckZoom);
                if (_cards.CardReady(card)) Kit.Notice(face);
                face.EnableInClassList("card--swap-target", _using != null);
                view.RegisterCallback<ClickEvent>(e => { if (_using != null) SwapInto(slot); else OpenMenu(card, face); });
                if (_using == null) Draggable(view, face, card, DeckZoom, deckSlot: slot);
                _deckGrid.Add(view);
            }
            else
            {
                var empty = new VisualElement();
                empty.AddToClassList("deck-hole");
                empty.EnableInClassList("deck-hole--swap-target", _using != null);
                empty.RegisterCallback<ClickEvent>(_ => { if (_using != null) SwapInto(slot); });
                _deckGrid.Add(empty);
            }
        }
        // After the open slots, the next one to open: its level until reached, then its price, a tap buying it.
        if (_cards.NextSlot(out var next))
        {
            bool reached = _cards.PlayerLevel >= next.level;
            var locked = new VisualElement();
            locked.AddToClassList("deck-hole");
            locked.AddToClassList("deck-hole--locked");
            var text = new Label(reached ? L.Text("cards.unlock") : L.Text("cards.slotLevel", next.level));
            text.AddToClassList("slot-lock");
            text.EnableInClassList("slot-lock--ready", reached && _cards.CanOpenSlot());
            locked.Add(text);
            if (reached)
            {
                var coin = new VisualElement();
                coin.AddToClassList("slot-lock__coin");
                coin.AddToClassList("icon--coin");
                locked.Add(coin);
                var price = new Label(next.coins.ToString());
                price.AddToClassList("slot-lock");
                price.EnableInClassList("slot-lock--ready", _cards.CanOpenSlot());
                locked.Add(price);
            }
            locked.RegisterCallback<ClickEvent>(_ => _cards.OpenSlot());
            _deckGrid.Add(locked);
        }

    }

    void BuildCollection()
    {
        PrepareCollection();
        // The list: a section to each group. Each section owned first, by rank, then color,
        // then level, highest first; then the ones not had yet, the closest to unlocking first. A card not had and
        // without a shard of it does not show, nor does a section with nothing in it.
        _collectionFaces.Clear();
        foreach (var (group, name, title) in Sections)
        {
            var section = _cardsScroll.Q(name);
            var grid = section.Q(className: "card-grid");
            section.Q<Label>(className: "collection-heading__title").text = L.Text(title);
            grid.Clear();
            foreach (var card in VisibleCards().Where(c => c.Group == group)) AddToList(grid, card);
            section.style.display = grid.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    static readonly (CardGroup group, string name, string title)[] Sections =
    {
        (CardGroup.Admiral, "section-admirals", "cards.admirals"),
        (CardGroup.FrontLine, "section-front", "cards.front"),
        (CardGroup.HomeFront, "section-home", "cards.home"),
    };

    IEnumerable<CardDef> VisibleCards()
    {
        var shown = _config.deck.Where(c => c != null && (_cards.Owns(c.id) || _cards.Shards(c.id) > 0)).ToList();
        return Sections.SelectMany(s => Ordered(shown.Where(c => c.Group == s.group)));
    }

    IEnumerable<CardDef> Ordered(IEnumerable<CardDef> cards)
    {
        var list = cards.ToList();
        var owned = _cards.CardOrder(list.Where(c => _cards.Owns(c.id)));
        var locked = list.Where(c => !_cards.Owns(c.id))
            .OrderBy(c => _cards.UnlockShards(c) - _cards.Shards(c.id));
        return owned.Concat(locked);
    }

    void AddToList(VisualElement row, CardDef card)
    {
        float zoom = _collectionRows ? 172f / CardFace.Width : 0.94f;
        Action unlock = null;
        if (!_collectionRows && _cards.CanUnlock(card))
            unlock = () => CardFace.Unlock(_pages[Page.Cards].page, card, _cards);
        var face = CardFace.Card(card, _cards, zoom, unlock);
        var cell = _collectionRows ? CollectionRow(card, face) : face;
        if (_cards.CardReady(card)) Kit.Notice(cell);
        cell.RegisterCallback<ClickEvent>(_ =>
        {
            if (_using != null) return;
            if (_editingDeck) OpenMenu(card, face);
            else OpenDetails(card);
        });
        if (_editingDeck && _cards.Owns(card.id) && _using == null) Draggable(face, face, card, zoom);
        _collectionFaces[card.id] = face;
        row.Add(cell);
    }

    // The chests: each with what is in it, opened free when it can be, else for its price.
    // Each shows once its Shop After Level levels have been won.
    readonly List<(ChestDef chest, Label timer, Button free, Button pay)> _offers = new List<(ChestDef, Label, Button, Button)>();

    void BuildShop()
    {
        _shopGrid.Clear();
        _offers.Clear();
        foreach (var chest in _config.chests)
        {
            if (chest == null || !chest.inShop || !_cards.LevelOpen(chest.shopAfterLevel)) continue;
            var c = chest;
            var offer = Offer(PrizeText.ChestName(chest), chest);
            Line(offer, "offer__inside", L.Text("shop.shards", chest.cards));
            var timer = Line(offer, "offer__timer", "");
            var free = Kit.Button(L.Text("shop.free"), Kit.Role.Green, Kit.Size.Large, () => Open(c));
            Kit.Invite(free);
            offer.Add(free);
            bool coins = chest.coinPrice > 0;
            var pay = Kit.Button("", coins ? Kit.Role.Green : Kit.Role.Blue, Kit.Size.Large,
                () => { if (_cards.CanOpenChest(c)) Open(c); else if (!coins) OpenFreeGems(); });
            Kit.Price(pay, L.Text("shop.open"), coins ? "icon--coin" : "icon--gem", coins ? chest.coinPrice : chest.gemPrice, false);
            offer.Add(pay);
            _offers.Add((chest, timer, free, pay));
        }
        RefreshOffers();
    }

    VisualElement Offer(string name, ChestDef chest)
    {
        var offer = new VisualElement();
        offer.AddToClassList("offer");
        Line(offer, "offer__name", name);
        var show = Piece(offer, "offer__show");
        Piece(show, "offer__light").style.backgroundImage = Kit.Glow;
        var pile = Piece(show, "offer__pile");
        var picture = new ChestPicture(chest);
        picture.style.left = 90f;
        picture.style.top = 0f;
        picture.style.width = picture.style.height = 300f;
        pile.Add(picture);
        _shopGrid.Add(offer);
        return offer;
    }

    static VisualElement Piece(VisualElement parent, string cls)
    {
        var piece = new VisualElement { pickingMode = PickingMode.Ignore };
        piece.AddToClassList(cls);
        parent.Add(piece);
        return piece;
    }

    static Label Line(VisualElement parent, string cls, string text)
    {
        var line = new Label(text) { pickingMode = PickingMode.Ignore };
        line.AddToClassList(cls);
        parent.Add(line);
        return line;
    }

    void ShowEnergy()
    {
        if (_cards == null) return;
        _energyCount.text = $"{_cards.Energy}/{_cards.EnergyMax}";
        float next = _cards.NextEnergyIn;
        _energyNext.text = next > 0f ? $"{(int)next / 60}:{(int)next % 60:00}" : "";
    }

    // A level won with three stars, skipped: its energy paid and a win's reward given at once.
    void Skip()
    {
        if (_cards == null || _level < 0 || !_cards.CanSkip(_level)) return;
        var items = new List<string>();
        var (coins, xp) = _cards.Skip(_level, items);
        Open(RewardPopup.Skipped(_level, coins, xp, items, _cards));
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

    void RefreshOffers()
    {
        if (_cards == null) return;
        ShowFreeTags();
        foreach (var (chest, timer, free, pay) in _offers)
        {
            var wait = _cards.ChestWait(chest);
            bool ready = _cards.ChestReady(chest);
            int left = _cards.ChestBuysLeft(chest);
            timer.text = ready ? "" : chest.perDay > 0 ? L.Text("shop.left", left, chest.perDay)
                : chest.freeEveryHours <= 0f ? "" : L.Text("shop.wait", $"{(int)wait.TotalHours}:{wait.Minutes:00}:{wait.Seconds:00}");
            free.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
            pay.style.display = ready ? DisplayStyle.None : DisplayStyle.Flex;
            pay.SetEnabled(left > 0);
            pay.Q<Label>(className: "btn__amount").EnableInClassList("btn__amount--short", !_cards.CanPayChest(chest));
        }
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
            if (_page != Page.Battle) Show(Page.Battle);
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

    // Once the level-up popup is out of the way and no other guide is running: back from the intro, the guide to
    // the free chest that gives the first new card, then the one into Level 1; after it, the one to unlocking a card.
    void StartTutorial()
    {
        if (_homecoming != null) return;
        if (_tutorial != null && _tutorial.panel != null || _levelUp != null && _levelUp.panel != null) return;
        _tutorial = null;
        if (_homecomingAsked || _cards.TutorialDone(IntroScript.Id) && !_cards.TutorialDone(HomecomingId)
            && !_cards.LevelOpen(1) && !_cards.TutorialDone(FirstChestTutorial.Id))
        {
            _homecomingAsked = false;
            PlayHomecoming().Forget();
            return;
        }
        var free = _cards.FirstShopChest;
        if (_cards.FirstChestDue && free != null) _tutorial = new FirstChestTutorial(this, _cards, free.id);
        else if (!_cards.LevelOpen(1) && !_cards.TutorialDone(PlayLevelTutorial.Id))
            _tutorial = new PlayLevelTutorial(this, _cards);
        else if (_cards.LevelOpen(1) && !_cards.TutorialDone(UnlockCardTutorial.Id)
            && Array.Find(_config.deck, _cards.CanUnlock) is CardDef ready)
            _tutorial = new UnlockCardTutorial(this, _cards, ready);
        if (_tutorial != null) _root.Add(_tutorial);
    }

    // What a guide points at, as the page stands now.
    internal VisualElement CollectionFace(string id) => _collectionFaces.TryGetValue(id, out var f) ? f : null;
    internal bool OnShopPage => _page == Page.Shop;
    internal VisualElement ShopTab => _pages[Page.Shop].tab;
    internal VisualElement OpenButtonOf(string chestId)
    {
        foreach (var (chest, _, free, pay) in _offers)
            if (chest.id == chestId) return _cards.ChestReady(chest) ? free : pay;
        return null;
    }
    internal bool OnCardsPage => _page == Page.Cards;
    internal VisualElement CardsTab => _pages[Page.Cards].tab;   // in the lobby's menu: shown only while that is open
    internal VisualElement MenuButtonHere => _page == Page.Shop ? _shopHeader.Q(className: "menu-button") : _root.Q("lobby-menu");
    internal bool OnBattlePage => _page == Page.Battle;
    internal VisualElement BattleTab => _pages[Page.Battle].tab;
    internal VisualElement PlayButton => _battleButton;
    // Scrolled into view, when it is on the Cards page's list (the menu, say, is not: ScrollTo would throw).
    internal void Reveal(VisualElement e)
    {
        if (e != null && _cardsScroll.contentContainer.Contains(e)) _cardsScroll.ScrollTo(e);
    }

    // Player levels reached and not shown yet: the level-up popup, once.
    RewardPopup _levelUp;

    void ShowLevelUp()
    {
        if (_cards.PlayerLevel <= _cards.LevelShown || _levelUp != null && _levelUp.panel != null) return;
        _levelUp = RewardPopup.LevelUp(_cards, _config);
        Open(_levelUp);
    }

    // The quick deck switch: a tab for each of the player's decks, the one in use lit, with how many cards each
    // holds; a tap makes that deck the one edited and taken into battle.
    // kit: in the kit's buttons (the Cards page), the deck in use green.
    void BuildDeckTabs(VisualElement row, bool kit)
    {
        row.Clear();
        for (int i = 0; i < _cards.DeckCount; i++)
        {
            int deck = i;
            var tab = new Button(() => { _using = null; _cards.SelectDeck(deck); }) { text = L.Text("cards.deck", i + 1, _cards.DeckAt(i).Count) };
            if (kit) Kit.Dress(tab, i == _cards.ActiveDeck ? Kit.Role.Green : Kit.Role.Blue, Kit.Size.Medium);
            else
            {
                tab.AddToClassList("deck-tab");
                tab.EnableInClassList("deck-tab--active", i == _cards.ActiveDeck);
            }
            row.Add(tab);
        }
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

    void Open(ChestDef chest)
    {
        var drops = _cards.OpenChest(chest);
        if (drops == null) return;
        _ui?.Show<ChestPopup>()?.Bind(chest, drops, _cards, _config);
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

    // The furthest level open; -1 for none.
    int Furthest
    {
        get
        {
            int open = 0;
            while (open < _config.levels.Length && _cards.LevelOpen(open)) open++;
            return open - 1;
        }
    }

    // The stage: a stop per level, the open ones tappable, the furthest open one picked unless another is. Under it,
    // the picked level's name and the cards it is played with, its own or the deck.
    void BuildStage()
    {
        if (_level < 0 || !_cards.LevelOpen(_level) || _level >= _config.levels.Length) _level = Furthest;

        _levelPath.Clear();
        for (int i = 0; i < _config.stageSize; i++)
        {
            if (i > 0)
            {
                var link = new VisualElement();
                link.AddToClassList("level-link");
                link.EnableInClassList("level-link--open", _cards.LevelOpen(i));
                _levelPath.Add(link);
            }
            int level = i;
            bool playable = _cards.LevelOpen(i) && i < _config.levels.Length;
            var node = new Button(() => { _level = level; Rebuild(); }) { text = (i + 1).ToString() };
            node.AddToClassList("level-node");
            node.EnableInClassList("level-node--cleared", _cards.LevelOpen(i + 1) && playable);
            node.EnableInClassList("level-node--locked", !playable);
            node.EnableInClassList("level-node--picked", i == _level);
            node.SetEnabled(playable);
            if (playable && _cards.Stars(i) > 0)
            {
                var stars = new StarRow(14f);
                stars.AddToClassList("level-stars");
                stars.Show(_cards.Stars(i));
                node.Add(stars);
            }
            // Past Level 1, an arrow on the next level until it is won.
            if (i == 1 && _cards.LevelOpen(1) && !_cards.LevelOpen(2))
            {
                var arrow = new GuideArrow();
                arrow.AddToClassList("level-node__arrow");
                node.Add(arrow);
            }
            _levelPath.Add(node);
        }

        _battleDeck.Clear();
        var def = _level >= 0 ? _config.levels[_level] : null;
        _levelName.text = def == null ? L.Text("lobby.noLevel") :
            def.name == "Level " + (_level + 1) ? L.Text("prep.stage", _level + 1) : def.name;
        int count = 0;
        foreach (var id in _cards.Deck.Prepend(_cards.Admiral))
        {
            var card = Def(id);
            if (card == null) continue;
            var small = CardFace.Card(card, _cards, StripZoom);
            small.style.marginRight = 6;
            _battleDeck.Add(small);
            count++;
        }
        _battleEmpty.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _battleButton.SetEnabled(def != null);
        _mapPlay.SetEnabled(def != null);
        bool skippable = def != null && _cards.Stars(_level) >= 3;
        _skipButton.style.display = skippable ? DisplayStyle.Flex : DisplayStyle.None;
        _skipButton.SetEnabled(skippable && _cards.CanSkip(_level));
        ShowEnergy();
    }

    void OpenDetails(CardDef card)
    {
        CloseMenu();
        _ui?.Show<CardPopup>()?.Bind(card, _cards, _config, ShopFrom, VisibleCards().ToList());
    }

    // The shop, for a card the player is short of Dog Coin for: back from it is this page as it was, with the card open.
    void ShopFrom(CardDef card)
    {
        Page page = _page, back = _back;
        bool editDeck = _editingDeck;
        Vector2 at = _cardsScroll.scrollOffset;
        Show(Page.Shop);
        _shopBack = () =>
        {
            Show(page, editDeck);
            _back = back;
            _cardsScroll.schedule.Execute(() => _cardsScroll.scrollOffset = at);   // once the list is laid out
            OpenDetails(card);
        };
    }

    // The menu under a tapped card: what the card can do from here.
    void OpenMenu(CardDef card, VisualElement face)
    {
        CloseMenu();
        _picked = card;
        face.AddToClassList("card--picked");
        _menu.Clear();

        MenuButton(L.Text("cards.info"), "menu-button--info", Kit.Role.Blue, true, () => OpenDetails(card));
        if (!_cards.Owns(card.id))
            MenuButton($"{L.Text("cards.unlock")} {_cards.Shards(card.id)}/{_cards.UnlockShards(card)} · {_config.unlockCoins}", "menu-button--upgrade",
                Kit.Role.Green, _cards.CanUnlock(card), () => { CloseMenu(); _cards.Unlock(card); });
        else
        {
            // The admiral in use has no way out of its slot, only another admiral taking it.
            bool inDeck = _cards.InDeck(card.id);
            if (inDeck && !_cards.IsAdmiral(card.id))
                MenuButton(L.Text("cards.remove"), "menu-button--remove", Kit.Role.Blue, true, () => { CloseMenu(); _cards.ToggleDeck(card.id); });
            else if (!inDeck && (_cards.IsAdmiral(card.id) || _cards.CanEquipCard(card)))
                MenuButton(L.Text("cards.use"), "menu-button--use", Kit.Role.Green, true, () => Use(card));
            if (_cards.NextCost(card, out int coins))
                MenuButton($"{L.Text("cards.levelUp")} {coins}", "menu-button--upgrade", Kit.Role.Green, _cards.CanUpgrade(card),
                    () => { CloseMenu(); _cards.Upgrade(card); });
            if (_cards.NextRankShards(card, out int shards))
                MenuButton($"{L.Text("cards.rankUp")} {_cards.Shards(card.id)}/{shards}", "menu-button--upgrade", Kit.Role.Green, _cards.CanRankUp(card),
                    () => { CloseMenu(); _cards.RankUp(card); });
        }

        // Under the card, kept on screen.
        Rect at = face.worldBound;
        Vector2 local = _root.WorldToLocal(new Vector2(at.center.x, at.yMax));
        float w = 320f, h = 80f * _menu.childCount + 24f;
        _menu.style.left = Mathf.Clamp(local.x - w * 0.5f, 8f, _root.layout.width - w - 8f);
        _menu.style.top = Mathf.Min(local.y + 6f, _root.layout.height - h - 8f);
        _menu.AddToClassList("card-menu--shown");
    }

    // cls: what the tutorials find it by.
    void MenuButton(string text, string cls, Kit.Role role, bool enabled, Action onClick)
    {
        var b = Kit.Button(text, enabled ? role : Kit.Role.Grey, Kit.Size.Medium, onClick);
        b.AddToClassList(cls);
        b.SetEnabled(enabled);
        _menu.Add(b);
    }

    void CloseMenu()
    {
        _picked = null;
        _menu.RemoveFromClassList("card-menu--shown");
        _root.Query(className: "card--picked").ForEach(e => e.RemoveFromClassList("card--picked"));
    }

    // Use: straight into the deck while it has room, else wait for a deck card to swap with.
    void Use(CardDef card)
    {
        CloseMenu();
        if (_cards.IsAdmiral(card.id) || _cards.Deck.Count < _cards.DeckSize) { _cards.ToggleDeck(card.id); return; }
        _using = card;
        Rebuild();
        _cardsScroll.scrollOffset = Vector2.zero;
    }

    void SwapInto(int slot)
    {
        var card = _using;
        _using = null;
        if (card != null) _cards.Swap(slot, card.id);
        Rebuild();
    }

    // A card that can be carried: into a deck slot to put it there, a deck card onto another slot to trade places,
    // out of the deck to take it out.
    void Draggable(VisualElement view, VisualElement face, CardDef card, float zoom, int deckSlot = -1)
    {
        if (!DragCards) return;
        _drag.Add(view, face, () => CardFace.Card(card, _cards, zoom),
            at =>
            {
                CloseMenu();
                MarkDrop(at, card);
            },
            at =>
            {
                MarkDrop(null, card);
                Dropped(card, deckSlot, at);
            });
    }

    void Dropped(CardDef card, int fromDeck, Vector2 at)
    {
        int slot = SlotUnder(_deckGrid, at);
        if (slot >= _cards.DeckSize) slot = -1;
        if (slot >= 0)
        {
            if (fromDeck >= 0) _cards.MoveInDeck(fromDeck, slot);
            else _cards.Swap(slot, card.id);
        }
        else if (fromDeck >= 0 && !_deckGrid.worldBound.Contains(at)) _cards.ToggleDeck(card.id);
    }

    // The slot a carried card would land in lit up; none when at is null.
    void MarkDrop(Vector2? at, CardDef card)
    {
        int slot = at.HasValue ? SlotUnder(_deckGrid, at.Value) : -1;
        if (slot >= _cards.DeckSize) slot = -1;
        for (int i = 0; i < _deckGrid.childCount; i++) _deckGrid[i].EnableInClassList("drop-target", i == slot);
    }

    static int SlotUnder(VisualElement grid, Vector2 at)
    {
        for (int i = 0; i < grid.childCount; i++)
            if (grid[i].worldBound.Contains(at)) return i;
        return -1;
    }

    CardDef Def(string id)
    {
        foreach (var c in _config.deck) if (c != null && c.id == id) return c;
        return null;
    }
}
