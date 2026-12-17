using System;
using System.Collections.Generic;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The menu outside battle, laid out the way card games lay theirs: coins along the top, the tab bar along the
// bottom. Battle shows the stage: its levels as a row of stops, cleared, open or locked, the one picked with the
// cards it is played with, and the button into it. Cards holds the battle deck, two rows of four, over the card
// collection, found cards first and the ones still to find greyed below.
//
// Shop holds the chests: each free once every few hours, or for gems meanwhile, opened there and then (ChestPopup),
// its cards turned over one by one; while it is not free it shows how long is left.
//
// Tapping a card opens a small menu under it: Info (CardPopup), Use or Remove, and Upgrade when the shards and
// coins are there. Use on a card outside a full deck asks for a deck card to swap with; the deck lights up until
// one is tapped or the swap is cancelled.
//
// UXML/USS live next to this file and MUST be named HomeView.* (the registry matches by file name). Data is pushed
// with Bind after Show, as the App-scope UISystem cannot resolve the battle scene's services.
public class HomeView : UIView
{
    public override UILayer DefaultLayer => UILayer.HUD;

    enum Page { Battle, Cards, Shop }

    readonly VisualElement _root;
    readonly Label _gems;
    readonly Label _coins, _battleEmpty, _deckAverage, _collectionCount, _levelName, _guardCount;
    readonly VisualElement _shopGrid;
    readonly VisualElement _battleDeck, _deckGrid, _guardGrid, _collectionGrid, _menu, _swapBanner, _levelPath;
    readonly Button _battleButton, _stored;
    readonly VisualElement _storedIcon, _playerXp;
    readonly Label _playerLevel, _wheelSpins, _loginReady, _cardsNotice, _adGemsLeft, _energyCount, _energyNext;
    readonly Button _skipButton;
    readonly Label _battleCost;
    readonly Button _adGems;
    bool _adPlaying;   // an ad for gems is showing: the button waits for it
    readonly Label _storedCount;
    readonly Dictionary<Page, (Button tab, VisualElement page)> _pages = new Dictionary<Page, (Button, VisualElement)>();

    CardCollection _cards;
    CardBattleConfig _config;
    IUISystem _ui;
    Action<int> _battle;
    Action _training;
    Page _page = Page.Battle;
    int _level = -1;      // the level picked on the stage
    CardDef _picked;      // the card whose menu is open
    CardDef _using;       // the card waiting for a deck slot to swap into
    readonly ScrollView _cardsScroll;
    readonly Dictionary<string, VisualElement> _collectionFaces = new Dictionary<string, VisualElement>();
    readonly Dictionary<string, VisualElement> _deckFaces = new Dictionary<string, VisualElement>();
    readonly VisualElement _deckTabsBattle, _deckTabsCards;
    HomeGuide _tutorial;
    readonly DeckDrag _drag;

    public HomeView(VisualElement root) : base(root)
    {
        _root = root;
        _coins = root.Q<Label>("coins");
        _stored = root.Q<Button>("stored-chests");
        _storedIcon = root.Q<VisualElement>("stored-icon");
        _storedCount = root.Q<Label>("stored-count");
        _playerLevel = root.Q<Label>("player-level");
        _cardsNotice = root.Q<Label>("cards-notice");
        _playerXp = root.Q<VisualElement>("player-xp");
        _stored.clicked += OpenStored;
        _wheelSpins = root.Q<Label>("wheel-spins");
        _loginReady = root.Q<Label>("login-ready");
        _adGemsLeft = root.Q<Label>("ad-gems-left");
        _adGems = root.Q<Button>("ad-gems");
        _adGems.clicked += () => WatchAdForGems().Forget();
        root.Q<Button>("daily-login").clicked += () => { if (_cards != null) _root.Add(new DailyLogin(_cards, _config)); };
        root.Q<Button>("lucky-wheel").clicked += () => { if (_cards != null) _root.Add(new LuckyWheel(_cards, _config)); };
        _gems = root.Q<Label>("gems");
        _battleEmpty = root.Q<Label>("battle-empty");
        _deckAverage = root.Q<Label>("deck-average");
        _collectionCount = root.Q<Label>("collection-count");
        _battleDeck = root.Q<VisualElement>("battle-deck");
        _deckGrid = root.Q<VisualElement>("deck-grid");
        _guardGrid = root.Q<VisualElement>("guard-grid");
        _shopGrid = root.Q<VisualElement>("shop-grid");
        _guardCount = root.Q<Label>("guard-count");
        _collectionGrid = root.Q<VisualElement>("collection-grid");
        _deckTabsBattle = root.Q<VisualElement>("deck-tabs-battle");
        _deckTabsCards = root.Q<VisualElement>("deck-tabs-cards");
        var scroll = _cardsScroll = root.Q<ScrollView>("cards-scroll");
        var dragScroll = new DragScrollManipulator(scroll);
        scroll.contentViewport.AddManipulator(dragScroll);
        _drag = new DeckDrag(root, dragScroll);
        _menu = root.Q<VisualElement>("card-menu");
        _swapBanner = root.Q<VisualElement>("swap-banner");
        _levelPath = root.Q<VisualElement>("level-path");
        _levelName = root.Q<Label>("level-name");
        _battleButton = root.Q<Button>("battle-button");
        // A level is played only with its energy in hand; short of it, the refills open instead.
        _battleButton.clicked += () =>
        {
            if (_level < 0 || _cards == null) return;
            if (_cards.CanAffordLevel(_level)) _battle?.Invoke(_level);
            else _root.Add(new EnergyPopup(_cards));
        };
        _battleCost = new Label { pickingMode = PickingMode.Ignore };
        _battleCost.AddToClassList("battle-cost");
        _battleButton.Add(_battleCost);
        _skipButton = root.Q<Button>("skip-button");
        _skipButton.clicked += Skip;
        _energyCount = root.Q<Label>("energy-count");
        _energyNext = root.Q<Label>("energy-next");
        root.Q<Button>("energy").clicked += () => { if (_cards != null) _root.Add(new EnergyPopup(_cards)); };
        root.schedule.Execute(ShowEnergy).Every(1000);
        root.Q<Button>("swap-cancel").clicked += () => { _using = null; Rebuild(); };

        _pages[Page.Battle] = (root.Q<Button>("tab-battle"), root.Q<VisualElement>("page-battle"));
        _pages[Page.Cards] = (root.Q<Button>("tab-cards"), root.Q<VisualElement>("page-cards"));
        _pages[Page.Shop] = (root.Q<Button>("tab-shop"), root.Q<VisualElement>("page-shop"));
        foreach (var kv in _pages)
        {
            var page = kv.Key;
            kv.Value.tab.clicked += () => Show(page);
        }

        root.Q<Button>("cheat-coins").clicked += () => _cards?.DebugAddCoins(1000);
        root.Q<Button>("cheat-gems").clicked += () => _cards?.DebugAddGems(100);
        root.Q<Button>("cheat-shards").clicked += () => _cards?.DebugShardsAll(10);
        root.Q<Button>("cheat-unlock").clicked += () => _cards?.DebugUnlockAll();
        root.Q<Button>("cheat-reset").clicked += () => _cards?.DebugReset();

        // The shop's timers count down.
        root.schedule.Execute(RefreshOffers).Every(1000);

        // A tap anywhere but a card or its menu closes the menu.
        root.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_picked == null || e.target is VisualElement v && (v == _menu || _menu.Contains(v))) return;
            CloseMenu();
        }, TrickleDown.TrickleDown);
    }

    // training: starts the practice match, outside the stage.
    public void Bind(CardCollection cards, CardBattleConfig config, IUISystem ui, Action<int> battle, Action training)
    {
        if (_cards != null) _cards.Changed -= Rebuild;
        _cards = cards;
        _config = config;
        _ui = ui;
        _battle = battle;
        _training = training;
        _cards.Changed += Rebuild;
        Current = this;
        Show(_page);
    }

    public override void OnHide()
    {
        if (Current == this) Current = null;
        if (_cards != null) _cards.Changed -= Rebuild;
        base.OnHide();
    }

    void Show(Page page)
    {
        _page = page;
        _using = null;
        CloseMenu();
        foreach (var kv in _pages)
        {
            kv.Value.tab.EnableInClassList("tab--selected", kv.Key == page);
            kv.Value.page.EnableInClassList("page--shown", kv.Key == page);
        }
        Rebuild();
    }

    void Rebuild()
    {
        if (_cards == null) return;
        _coins.text = $"{_cards.DogCoins} Dog Coin";
        _gems.text = $"{_cards.Gems} Gems";
        _playerLevel.text = $"Lv {_cards.PlayerLevel}";
        _playerXp.style.width = Length.Percent(_cards.XpToNext > 0 ? 100f * _cards.Xp / _cards.XpToNext : 100f);
        BuildStored();
        _cardsNotice.style.display = _cards.AnyActionable() ? DisplayStyle.Flex : DisplayStyle.None;
        ShowLevelUp();
        StartTutorial();
        int spins = _cards.WheelFreeLeft + _cards.WheelAdsLeft;
        _wheelSpins.text = spins.ToString();
        _wheelSpins.style.display = spins > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _loginReady.style.display = _cards.LoginReady ? DisplayStyle.Flex : DisplayStyle.None;
        int adsLeft = _cards.AdGemsLeft;
        _adGemsLeft.text = adsLeft.ToString();
        _adGemsLeft.style.display = adsLeft > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _adGems.SetEnabled(adsLeft > 0 && !_adPlaying);

        BuildStage();
        BuildShop();
        BuildDeckTabs(_deckTabsBattle);
        BuildDeckTabs(_deckTabsCards);

        BuildGuards();

        _deckAverage.text = $"{_cards.Deck.Count}/{_cards.DeckSize}  ·  Average cost {_cards.AverageCost(_config):0.#}";
        _deckGrid.Clear();
        _deckFaces.Clear();
        for (int i = 0; i < _cards.DeckSize; i++)
        {
            int slot = i;
            if (i < _cards.Deck.Count)
            {
                var card = Def(_cards.Deck[i]);
                var view = CardFace.Slot(card, _cards, out var face);
                face.EnableInClassList("card--swap-target", _using != null);
                view.RegisterCallback<ClickEvent>(e => { if (_using != null) SwapInto(slot); else OpenMenu(card, face); });
                if (_using == null) Draggable(view, face, card, deckSlot: slot);
                _deckFaces[card.id] = face;
                _deckGrid.Add(view);
            }
            else
            {
                var empty = new VisualElement();
                empty.AddToClassList("card-slot");
                var hole = new VisualElement();
                hole.AddToClassList("card");
                hole.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
                hole.style.borderTopColor = hole.style.borderBottomColor = hole.style.borderLeftColor =
                    hole.style.borderRightColor = new Color(1f, 1f, 1f, _using != null ? 0.6f : 0.12f);
                empty.Add(hole);
                empty.RegisterCallback<ClickEvent>(_ => { if (_using != null) SwapInto(slot); });
                _deckGrid.Add(empty);
            }
        }
        // After the open slots, the next one to open: its level until reached, then its price, a tap buying it.
        if (_cards.NextSlot(out var next))
        {
            bool reached = _cards.PlayerLevel >= next.level;
            var locked = new VisualElement();
            locked.AddToClassList("card-slot");
            var hole = new VisualElement();
            hole.AddToClassList("card");
            hole.style.backgroundColor = new Color(0f, 0f, 0f, 0.3f);
            hole.style.borderTopColor = hole.style.borderBottomColor = hole.style.borderLeftColor =
                hole.style.borderRightColor = new Color(1f, 1f, 1f, 0.12f);
            var text = new Label(reached ? $"Unlock\n{next.coins}\nDog Coin" : $"Unlock at\nLv {next.level}");
            text.AddToClassList("slot-lock");
            text.EnableInClassList("slot-lock--ready", reached && _cards.CanOpenSlot());
            hole.Add(text);
            locked.Add(hole);
            locked.RegisterCallback<ClickEvent>(_ => _cards.OpenSlot());
            _deckGrid.Add(locked);
        }

        // The collection: the cards had, highest level first, then the ones with shards saved toward unlocking, most
        // shards first. A card neither had nor begun does not show.
        _collectionGrid.Clear();
        _collectionFaces.Clear();
        int found = 0, all = 0;
        var shown = new List<CardDef>();
        foreach (var c in _config.deck)
        {
            if (c == null) continue;
            all++;
            bool owned = _cards.Owns(c.id);
            if (owned) found++;
            if (_cards.InDeck(c.id) || _cards.InGuards(c.id)) continue;
            if (owned || _cards.Shards(c.id) > 0) shown.Add(c);
        }
        shown.Sort((a, b) =>
        {
            int byLevel = _cards.Level(b.id).CompareTo(_cards.Level(a.id));
            return byLevel != 0 ? byLevel : _cards.Shards(b.id).CompareTo(_cards.Shards(a.id));
        });
        foreach (var c in shown)
        {
            var card = c;
            var view = CardFace.Slot(card, _cards, out var face);
            view.RegisterCallback<ClickEvent>(_ => OpenMenu(card, face));
            if (_cards.Owns(card.id) && _using == null) Draggable(view, face, card);
            _collectionFaces[card.id] = face;
            _collectionGrid.Add(view);
        }
        _collectionCount.text = $"Found {found}/{all}";
        _swapBanner.EnableInClassList("swap-banner--shown", _using != null);
    }

    // The shop: each chest with what is in it, and Open while it is free, else the time left; then the bundles.
    // Each shows once its Shop After Level levels have been won.
    readonly List<(ChestDef chest, Label timer, Button open)> _offers = new List<(ChestDef, Label, Button)>();
    readonly List<(ShopBundle bundle, Button buy)> _bundles = new List<(ShopBundle, Button)>();

    void BuildShop()
    {
        _shopGrid.Clear();
        _offers.Clear();
        foreach (var chest in _config.chests)
        {
            if (chest == null || !chest.inShop || !_cards.LevelOpen(chest.shopAfterLevel)) continue;
            var offer = new VisualElement();
            offer.AddToClassList("offer");
            offer.Add(ChestPopup.Chest(chest.color, 1f));
            var name = new Label(chest.displayName);
            name.AddToClassList("offer__name");
            offer.Add(name);
            var rarities = new System.Text.StringBuilder();
            foreach (var r in chest.rarities) rarities.Append(rarities.Length > 0 ? " · " : "").Append($"{r.rarity} {r.chance:P0}");
            var inside = new Label($"{chest.cards} cards\n{rarities}");
            inside.AddToClassList("offer__inside");
            offer.Add(inside);
            var timer = new Label();
            timer.AddToClassList("offer__timer");
            offer.Add(timer);
            var c = chest;
            var open = new Button(() => Open(c));
            open.AddToClassList("offer__buy");
            offer.Add(open);
            _offers.Add((chest, timer, open));
            _shopGrid.Add(offer);
        }
        _bundles.Clear();
        foreach (var bundle in _config.bundles)
        {
            var chest = bundle != null ? _cards.BundleChest(bundle) : null;
            if (chest == null || !_cards.LevelOpen(bundle.shopAfterLevel)) continue;
            var offer = new VisualElement();
            offer.AddToClassList("offer");
            offer.Add(ChestPopup.Chest(chest.color, 1f));
            var name = new Label(bundle.displayName);
            name.AddToClassList("offer__name");
            offer.Add(name);
            var inside = new Label($"{bundle.count} x {chest.displayName}" +
                                   (bundle.guaranteedCount > 0 ? $"\n{bundle.guaranteedCount} {bundle.guaranteedRarity} guaranteed" : ""));
            inside.AddToClassList("offer__inside");
            offer.Add(inside);
            var b = bundle;
            var buy = new Button(() => Buy(b)) { text = $"Buy for {bundle.gemPrice} Gems" };
            buy.AddToClassList("offer__buy");
            buy.AddToClassList("offer__buy--gems");
            offer.Add(buy);
            _bundles.Add((bundle, buy));
            _shopGrid.Add(offer);
        }
        RefreshOffers();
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
        var rewards = new List<(Prize prize, string card)>();
        var (coins, xp, _) = _cards.Skip(_level, rewards);
        _root.Add(new SkipPopup(_level, coins, xp, rewards, _config));
    }

    // Gems for an ad watched to the end, so many times a day.
    async UniTaskVoid WatchAdForGems()
    {
        if (_cards == null || _adPlaying || _cards.AdGemsLeft <= 0) return;
        _adPlaying = true;
        _adGems.SetEnabled(false);
        bool watched = await AdService.ShowRewarded();
        _adPlaying = false;
        if (watched) _cards.ClaimAdGems();
        else Rebuild();
    }

    void RefreshOffers()
    {
        if (_cards == null) return;
        foreach (var (chest, timer, open) in _offers)
        {
            var wait = _cards.ChestWait(chest);
            bool free = wait <= TimeSpan.Zero;
            timer.text = free ? "Free now!" : $"Free in {(int)wait.TotalHours}:{wait.Minutes:00}:{wait.Seconds:00}";
            open.text = free ? "Open (free)" : $"Open for {chest.gemPrice} Gems";
            open.EnableInClassList("offer__buy--gems", !free);
            open.SetEnabled(_cards.CanOpenChest(chest));
        }
        foreach (var (bundle, buy) in _bundles) buy.SetEnabled(_cards.CanBuyBundle(bundle));
    }

    void Buy(ShopBundle bundle)
    {
        var drops = _cards.BuyBundle(bundle);
        if (drops == null) return;
        _ui?.Show<ChestPopup>()?.Bind(_cards.BundleChest(bundle), drops, _cards, _config, title: bundle.displayName);
    }

    // Once the level-up popup is out of the way and no other guide is running: the first time a card can be
    // unlocked, the guide through unlocking it and putting it in the deck; the first time one can be levelled up,
    // the guide through upgrading it.
    void StartTutorial()
    {
        if (_tutorial != null && _tutorial.panel != null || _levelUp != null && _levelUp.panel != null) return;
        _tutorial = null;
        if (!_cards.TutorialDone(UnlockTutorial.Id))
        {
            var card = FirstCard(c => c.kind != CardKind.Guard && _cards.CanUnlock(c));
            if (card != null) _tutorial = new UnlockTutorial(this, _cards, card);
        }
        if (_tutorial == null && !_cards.TutorialDone(UpgradeTutorial.Id))
        {
            var card = FirstCard(c => _cards.InDeck(c.id) && _cards.CanUpgrade(c));
            if (card != null) _tutorial = new UpgradeTutorial(this, _cards, card);
        }
        // The towers lesson, once the shop's first chest holding towers is out: that chest, and the card in it the
        // practice match is built round.
        var towers = Array.Find(_config.chests, c => c != null && c.inShop && !c.commonPool && c.include.Length > 0);
        if (_tutorial == null && towers != null && _cards.LevelOpen(towers.shopAfterLevel)
            && !_cards.TutorialDone(TowerTutorial.Id))
        {
            var tower = Def(towers.include[0]);
            if (tower != null) _tutorial = new TowerTutorial(this, _cards, tower, towers.id);
        }
        if (_tutorial != null) _root.Add(_tutorial);
    }

    CardDef FirstCard(Func<CardDef, bool> test)
    {
        foreach (var c in _config.deck)
            if (c != null && test(c)) return c;
        return null;
    }

    // What the unlock tutorial points at, as the page stands now.
    internal bool OnCardsPage => _page == Page.Cards;
    internal VisualElement CardsTab => _pages[Page.Cards].tab;
    internal VisualElement CollectionFace(string id) => _collectionFaces.TryGetValue(id, out var f) ? f : null;
    // The card's face wherever it shows on the Cards page: its deck slot, else the collection.
    internal VisualElement CardFaceOf(string id) => _deckFaces.TryGetValue(id, out var f) ? f : CollectionFace(id);
    internal bool MenuOpenFor(CardDef card) => _picked == card;
    internal VisualElement MenuButtonOf(string cls) => _menu.Q(className: cls);
    internal bool Swapping(CardDef card) => _using == card;
    internal VisualElement FirstDeckSlot => _deckGrid.childCount > 0 ? _deckGrid[0] : null;
    internal bool OnShopPage => _page == Page.Shop;
    internal VisualElement ShopTab => _pages[Page.Shop].tab;
    internal VisualElement OpenButtonOf(string chestId)
    {
        foreach (var (chest, _, open) in _offers) if (chest.id == chestId) return open;
        return null;
    }
    internal void PlayTraining() => _training?.Invoke();
    // Scrolled into view, when it is on the Cards page's list (the menu, say, is not: ScrollTo would throw).
    internal void Reveal(VisualElement e)
    {
        if (e != null && _cardsScroll.contentContainer.Contains(e)) _cardsScroll.ScrollTo(e);
    }

    // Player levels reached and not shown yet: the level-up popup, once.
    LevelUpPopup _levelUp;

    void ShowLevelUp()
    {
        if (_cards.PlayerLevel <= _cards.LevelShown || _levelUp != null && _levelUp.panel != null) return;
        _levelUp = new LevelUpPopup(_cards, _config);
        _root.Add(_levelUp);
    }

    // The quick deck switch: a tab for each of the player's decks, the one in use lit, with how many cards each
    // holds; a tap makes that deck the one edited and taken into battle.
    void BuildDeckTabs(VisualElement row)
    {
        row.Clear();
        for (int i = 0; i < _cards.DeckCount; i++)
        {
            int deck = i;
            var tab = new Button(() => { _using = null; _cards.SelectDeck(deck); }) { text = $"Deck {i + 1}  ({_cards.DeckAt(i).Count})" };
            tab.AddToClassList("deck-tab");
            tab.EnableInClassList("deck-tab--active", i == _cards.ActiveDeck);
            row.Add(tab);
        }
    }

    // Chests won and not opened yet: shown as one chest with how many, gone when there are none.
    void BuildStored()
    {
        int n = _cards.StoredChests;
        _stored.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _storedCount.text = n.ToString();
        if (n > 0 && _storedIcon.childCount == 0)
        {
            var color = _config.chests.Length > 0 && _config.chests[0] != null ? _config.chests[0].color : Color.gray;
            _storedIcon.Add(ChestPopup.Chest(color, 0.45f));
        }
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

    // The base's guard slots, apart from the deck: the guard cards in them, then empty holes.
    void BuildGuards()
    {
        _guardCount.text = $"{_cards.Guards.Count}/{CardCollection.GuardSlots}";
        _guardGrid.Clear();
        for (int i = 0; i < CardCollection.GuardSlots; i++)
        {
            int slot = i;
            if (i < _cards.Guards.Count)
            {
                var card = Def(_cards.Guards[i]);
                if (card == null) continue;
                var view = CardFace.Slot(card, _cards, out var face);
                view.RegisterCallback<ClickEvent>(_ => OpenMenu(card, face, guardSlot: slot));
                Draggable(view, face, card, guardSlot: slot);
                _guardGrid.Add(view);
            }
            else
            {
                var empty = new VisualElement();
                empty.AddToClassList("card-slot");
                var hole = new VisualElement();
                hole.AddToClassList("card");
                hole.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
                hole.style.borderTopColor = hole.style.borderBottomColor = hole.style.borderLeftColor =
                    hole.style.borderRightColor = new Color(1f, 1f, 1f, 0.12f);
                empty.Add(hole);
                _guardGrid.Add(empty);
            }
        }
    }

    // The stage: a stop per level, the open ones tappable, the furthest open one picked unless another is. Under it,
    // the picked level's name and the cards it is played with, its own or the deck.
    void BuildStage()
    {
        int open = 0;
        while (open < _config.levels.Length && _cards.LevelOpen(open)) open++;
        if (_level < 0 || !_cards.LevelOpen(_level) || _level >= _config.levels.Length) _level = open - 1;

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
            _levelPath.Add(node);
        }

        _battleDeck.Clear();
        var def = _level >= 0 ? _config.levels[_level] : null;
        _levelName.text = def != null ? def.name : "No level yet";
        int count = 0;
        foreach (var id in _cards.Deck)
        {
            var card = Def(id);
            if (card == null) continue;
            var small = CardFace.Card(card, _cards, small: true);
            small.style.marginRight = 6;
            _battleDeck.Add(small);
            count++;
        }
        _battleEmpty.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _battleButton.SetEnabled(def != null && count > 0);
        int cost = _cards.EnergyCost(_level);
        _battleCost.text = $"{cost} energy";
        bool skippable = def != null && _cards.Stars(_level) >= 3;
        _skipButton.style.display = skippable ? DisplayStyle.Flex : DisplayStyle.None;
        _skipButton.SetEnabled(skippable && _cards.CanSkip(_level));
        ShowEnergy();
    }

    // The menu under a tapped card: what the card can do from here.
    void OpenMenu(CardDef card, VisualElement face, int guardSlot = -1)
    {
        CloseMenu();
        _picked = card;
        face.AddToClassList("card--picked");
        _menu.Clear();

        MenuButton("Info", "menu-button--info", true, () =>
        {
            CloseMenu();
            _ui?.Show<CardPopup>()?.Bind(card, _cards, _config);
        });
        if (!_cards.Owns(card.id))
            MenuButton($"Unlock  {_cards.Shards(card.id)}/{_config.unlockShards}  ·  {_config.unlockCoins}", "menu-button--upgrade",
                _cards.CanUnlock(card), () => { CloseMenu(); _cards.Unlock(card); });
        else if (card.kind == CardKind.Guard)
        {
            if (guardSlot >= 0)
                MenuButton("Remove", "menu-button--remove", true, () => { CloseMenu(); _cards.RemoveGuard(guardSlot); });
            else
                MenuButton("Use", "menu-button--use", _cards.CanPlaceGuard(card.id),
                    () => { CloseMenu(); _cards.PlaceGuard(card.id); });
        }
        else if (_cards.Owns(card.id))
        {
            if (_cards.InDeck(card.id))
                MenuButton("Remove", "menu-button--remove", true, () => { CloseMenu(); _cards.ToggleDeck(card.id); });
            else
                MenuButton("Use", "menu-button--use", true, () => Use(card));
            if (_cards.NextCost(card, out _, out int coins))
                MenuButton($"Upgrade  {coins}", "menu-button--upgrade", _cards.CanUpgrade(card),
                    () => { CloseMenu(); _cards.Upgrade(card); });
        }

        // Under the card, kept on screen.
        Rect at = face.worldBound;
        Vector2 local = _root.WorldToLocal(new Vector2(at.center.x, at.yMax));
        float w = 172f, h = 60f * _menu.childCount;
        _menu.style.left = Mathf.Clamp(local.x - w * 0.5f, 8f, _root.layout.width - w - 8f);
        _menu.style.top = Mathf.Min(local.y + 6f, _root.layout.height - h - 90f);
        _menu.AddToClassList("card-menu--shown");
    }

    void MenuButton(string text, string cls, bool enabled, Action onClick)
    {
        var b = new Button(onClick) { text = text };
        b.AddToClassList("menu-button");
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
        if (_cards.Deck.Count < _cards.DeckSize) { _cards.ToggleDeck(card.id); return; }
        _using = card;
        Rebuild();
    }

    void SwapInto(int slot)
    {
        var card = _using;
        _using = null;
        if (card != null) _cards.Swap(slot, card.id);
        Rebuild();
    }

    // A card that can be carried: into a deck or guard slot to put it there, a deck card onto another slot to
    // trade places, out of the deck or the guard slots to take it out.
    void Draggable(VisualElement view, VisualElement face, CardDef card, int deckSlot = -1, int guardSlot = -1)
    {
        _drag.Add(view, face, () => CardFace.Card(card, _cards),
            at =>
            {
                CloseMenu();
                MarkDrop(at, card);
            },
            at =>
            {
                MarkDrop(null, card);
                Dropped(card, deckSlot, guardSlot, at);
            });
    }

    void Dropped(CardDef card, int fromDeck, int fromGuard, Vector2 at)
    {
        bool overGuards = _guardGrid.worldBound.Contains(at);
        if (card.kind == CardKind.Guard)
        {
            if (overGuards) { if (fromGuard < 0) _cards.PlaceGuard(card.id); }
            else if (fromGuard >= 0) _cards.RemoveGuard(fromGuard);
            return;
        }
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
        bool guard = card.kind == CardKind.Guard;
        int slot = at.HasValue && !guard ? SlotUnder(_deckGrid, at.Value) : -1;
        if (slot >= _cards.DeckSize) slot = -1;
        for (int i = 0; i < _deckGrid.childCount; i++) _deckGrid[i].EnableInClassList("drop-target", i == slot);
        _guardGrid.EnableInClassList("drop-target", guard && at.HasValue && _guardGrid.worldBound.Contains(at.Value));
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
