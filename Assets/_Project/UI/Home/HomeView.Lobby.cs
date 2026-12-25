using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public partial class HomeView
{
    Button _mapPlay;   // into the level picked on the map
    VisualElement _wallet, _lobbyNav, _stageMap, _quickRing, _ringBone, _lobbyNotice;
    IVisualElementScheduledItem _ringAnimation;

    void SetupLobby()
    {
        _wallet = _root.Q(className: "lobby-wallet");
        _lobbyNav = _root.Q("lobby-nav");
        _stageMap = _root.Q("stage-map");
        _quickRing = _lobbyNav.Q("quick-ring");
        _ringBone = _quickRing.Q("ring-bone");
        _lobbyNotice = _root.Q("lobby-notice");

        var menu = _root.Q<Button>("lobby-menu");
        Kit.Dress(menu, Kit.Role.Blue, Kit.Size.Icon);
        menu.clicked += OpenLobbyMenu;
        foreach (var header in new[] { _cardsHeader, _shopHeader })
            header.Q<Button>(className: "menu-button").clicked += OpenLobbyMenu;
        _root.Q<Button>("bag").clicked += OpenBag;
        _quests.clicked += BindGoalsMenu;
        _achievements.clicked += BindGoalsMenu;
        _pages[Page.Cards].tab.clicked += () => _root.Q<GoalsPopup>()?.RemoveFromHierarchy();
        _lobbyNav.RegisterCallback<ClickEvent>(evt =>
        {
            // On the ring itself only a button does anything.
            Vector2 off = _quickRing.WorldToLocal(evt.position) - _quickRing.contentRect.center;
            if (evt.target is not Button && off.magnitude <= _quickRing.contentRect.width * .5f) return;
            CloseLobbyMenu();
        });
        _lobbyNav.focusable = true;
        _lobbyNav.RegisterCallback<NavigationCancelEvent>(evt =>
        {
            CloseLobbyMenu();
            evt.StopPropagation();
        });

        var map = _root.Q<Button>("open-map");
        Kit.Dress(map, Kit.Role.Blue, Kit.Size.Icon);
        Kit.Dress(_battleButton, Kit.Role.Green, Kit.Size.Large);
        Kit.Dress(_skipButton, Kit.Role.Blue, Kit.Size.Medium);
        _mapPlay = _root.Q<Button>("map-play");
        Kit.Dress(_mapPlay, Kit.Role.Green, Kit.Size.Medium);
        _mapPlay.clicked += OpenPreparation;
        map.clicked += () => { _stageMap.AddToClassList("lobby-open"); MakeWay(); };
        var back = Kit.CornerBack(CloseStageMap);
        back.AddToClassList("lobby-back");
        _stageMap.Add(back);
        _stageMap.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.target == _stageMap) CloseStageMap();
        });
        _root.Q<Button>("coin-shop").clicked += () => Show(Page.Shop);
        _root.Q<Button>("gem-shop").clicked += OpenFreeGems;

        // Keep the original Button instances (and their guide targets) while replacing the theme.
        foreach (var cls in new[] { "island-tag", "ring-item", "pill", "lobby-back" })
            _root.Query<Button>(className: cls).ForEach(b => b.RemoveFromClassList(Button.ussClassName));
        _root.Query<Button>().ForEach(b =>
        {
            if (b.ClassListContains("island-tag") || b.ClassListContains("ring-item") ||
                b.ClassListContains("pill") || b == _battleButton || b == map || b == menu)
                b.Query<VisualElement>().ForEach(child =>
                {
                    if (child != b) child.pickingMode = PickingMode.Ignore;
                });
        });
        // Goals pages are added directly to the view root. Keep the ring on the same layer.
        if (_lobbyNav.parent != _root) _root.Add(_lobbyNav);
    }

    // The 3D island behind the lobby: its buildings open the features, and the labels of some hang on them.
    void RaiseIsland()
    {
        _dogIsland = DogIsland.Attach(_pages[Page.Battle].page);
        if (!_dogIsland) return;
        _dogIsland.Hang(DogIsland.Building.Wheel, _wheelTag);
        _dogIsland.Hang(DogIsland.Building.Chests, _pages[Page.Shop].tab);
        _dogIsland.Hang(DogIsland.Building.Balloon, _adGems, point: 7.6f);   // the middle of the balloon
        _dogIsland.Hang(DogIsland.Building.Lighthouse, _dailyTag);
        RaiseFisher();
        _dogIsland.Tapped += building =>
        {
            switch (building)
            {
                case DogIsland.Building.Castle: OpenLobbyMenu(); break;
                case DogIsland.Building.Wheel: OpenWheel(); break;
                case DogIsland.Building.Chests: Show(Page.Shop); break;
                case DogIsland.Building.Lookout: OpenLookout(); break;
                case DogIsland.Building.Balloon: OpenFreeGems(); break;
                case DogIsland.Building.Lighthouse: OpenDaily(); break;
                case DogIsland.Building.Fishing: TapBucket(); break;
                case DogIsland.Building.Market: OpenCoins(); break;
            }
        };
    }

    void Open(VisualElement popup) => _ui.ShowIn(_root, popup);
    void OpenEnergy() { if (_cards != null) Open(new EnergyPopup(_cards)); }
    void OpenCoins() { if (_cards != null) Open(new CoinPopup(_cards, _config, _ui)); }
    void OpenBag()
    {
        if (_cards == null) return;
        CloseLobbyMenu();
        BagPopup bag = null;
        Open(bag = new BagPopup(_cards, _config, id => new ItemSources(_cards, _config, id, OpenCoins, level =>
        {
            bag.RemoveFromHierarchy();
            PrepareFor(level);
        })));
    }

    void OpenDaily()
    {
        if (_cards == null) return;
        if (!_cards.LoginOpen)
        {
            var note = new VisualElement();
            note.AddToClassList("lookout-map");
            note.Add(new Label(L.Text("lobby.opensAt", _config.loginLevel)));
            OpenNote(L.Text("lobby.daily"), note);
            return;
        }
        _dailyOffered = true;
        Open(new DailyLogin(_cards, _config, _ui, OpenLobbyMenu));
    }

    // Come to the lobby with today's gift not taken: it opens by itself, once a visit, after the level-up popup and the
    // guides.
    bool _dailyOffered;

    void OfferDaily()
    {
        if (_dailyOffered || _cards == null || !_cards.LoginReady) return;
        _root.schedule.Execute(() =>
        {
            bool free = Current == this && _page == Page.Battle && _preparation == null && _homecoming == null && _root.panel != null
                && (_tutorial == null || _tutorial.panel == null) && !_root.ClassListContains("home--covered") && !LobbyMenuOpen;
            if (free && !_dailyOffered && _cards.LoginReady && _cards.LevelShown >= _cards.PlayerLevel) OpenDaily();
        });
    }

    void OpenWheel() { if (_cards != null) Open(new LuckyWheel(_cards, _config)); }
    void OpenFreeGems()
    {
        if (_cards == null) return;
        Open(new FreeGemsPopup(_cards, _config, _page == Page.Shop ? _shopHeader.Purse : _page == Page.Cards ? _cardsHeader.Purse : _gems));
    }

    // The lobby's controls are off the screen while a popup or the map is open over them; the menu leaves them. The
    // wallet stays for the popup that pays into it.
    void MakeWay()
    {
        _root.EnableInClassList("home--covered", _ui != null && _ui.AnyPopup
            || _stageMap.ClassListContains("lobby-open"));
        if (_root.ClassListContains("home--covered")) CloseBucket();
        _wallet.EnableInClassList("lobby-wallet--paid", _root.Q<FreeGemsPopup>() != null);
        OfferDaily();
    }

    // Holds the place of the map until it is designed.
    void OpenLookout()
    {
        var body = new VisualElement();
        body.AddToClassList("lookout-map");
        var chart = new VisualElement();
        chart.AddToClassList("chart-icon");
        body.Add(chart);
        body.Add(new Label(L.Text("lobby.soon")));
        OpenNote(L.Text("lobby.map"), body);
    }

    // A few words in a small popup; a tap beside it closes it too.
    void OpenNote(string title, VisualElement body)
    {
        VisualElement popup = null;
        popup = Kit.Popup(title, body, () => popup.RemoveFromHierarchy());
        popup.RegisterCallback<ClickEvent>(e => { if (e.target == popup) popup.RemoveFromHierarchy(); });
        Open(popup);
    }

    // The original button callback has just appended the requested goals page.
    void BindGoalsMenu()
    {
        CloseLobbyMenu();
        if (_root[_root.childCount - 1] is GoalsPopup page)
        {
            var previous = _root.Q<GoalsPopup>();
            if (previous != page) previous?.RemoveFromHierarchy();
            page.MenuRequested += OpenLobbyMenu;
        }
    }

    void CloseStageMap()
    {
        _stageMap.RemoveFromClassList("lobby-open");
        MakeWay();
    }

    void CloseLobbyMenu()
    {
        _ringAnimation?.Pause();
        _lobbyNav.RemoveFromClassList("lobby-open");
    }

    internal bool LobbyMenuOpen => _lobbyNav.ClassListContains("lobby-open");

    internal void OpenLobbyMenu()
    {
        CloseMenu();
        _lobbyNav.BringToFront();
        _tutorial?.BringToFront();   // it points at what is in the menu
        _lobbyNav.AddToClassList("lobby-open");
        _lobbyNav.Focus();
        _ringAnimation?.Pause();
        float start = Time.unscaledTime;
        void Animate()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.35f);
            float u = t - 1f;
            float pop = 1f + u * u * (2.4f * u + 1.4f);
            _quickRing.style.scale = new Scale(Vector3.one * (0.25f + 0.75f * pop));
            _ringBone.style.rotate = new Rotate(Angle.Degrees(-180f * u * u));
            _lobbyNav.style.opacity = Mathf.Min(1f, 2f * t);
            if (t >= 1f) _ringAnimation.Pause();
        }
        _ringAnimation = _quickRing.schedule.Execute(Animate).Every(Kit.EachFrame);
        Animate();
    }

    void RefreshLobby()
    {
        _coins.text = _cards.DogCoins.ToString("N0");
        _gems.text = _cards.Gems.ToString("N0");
        _playerLevel.text = L.Text("lobby.level", _cards.PlayerLevel);
        _skipButton.text = L.Text("lobby.skip");
        _mapPlay.text = L.Text("prep.play");
        _battleEmpty.text = L.Text("lobby.empty");
        _pages[Page.Cards].tab.text = "";
        _lobbyNotice.style.display = _cardsNotice.style.display.value == DisplayStyle.Flex ||
            _cards.AnyQuestReady || _cards.AnyAchievementReady ? DisplayStyle.Flex : DisplayStyle.None;

        void Caption(string name, string key) => _root.Q<Label>(name).text = L.Text(key);
        Caption("captain-name", "lobby.captain");
        Caption("battle-label", "lobby.battle");
        Caption("map-label", "lobby.map");
        Caption("map-title", "lobby.map");
        Caption("level-cards-title", "lobby.deck");
        Caption("tab-shop-label", "lobby.chests");
        _shopHeader.Title = L.Text("lobby.chests");
        Caption("daily-login-label", "lobby.daily");
        Caption("stored-chests-label", "lobby.stored");
        Caption("lucky-wheel-label", "lobby.spin");
        _root.Q<Label>("ad-gems-label").text = $"+{_config.adGems}";
        int size = Mathf.Max(1, _config.stageSize);
        int next = Furthest;
        _root.Q<Label>("stage-title").text = next < 0 ? "-" : $"{1 + next / size}-{1 + next % size}";
        if (_page != Page.Battle || _tutorial != null) CloseStageMap();

        CloseLobbyMenu();
    }
}
