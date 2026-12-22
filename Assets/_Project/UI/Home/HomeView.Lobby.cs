using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public partial class HomeView
{
    VisualElement _lobbyNav, _stageMap, _quickRing, _ringBone, _lobbyNotice;
    IVisualElementScheduledItem _ringAnimation;

    void SetupLobby()
    {
        _lobbyNav = _root.Q("lobby-nav");
        _stageMap = _root.Q("stage-map");
        _quickRing = _lobbyNav.Q("quick-ring");
        _ringBone = _quickRing.Q("ring-bone");
        _lobbyNotice = _root.Q("lobby-notice");

        var menu = _root.Q<Button>("lobby-menu");
        Kit.Dress(menu, Kit.Role.Blue, Kit.Size.Icon);
        menu.clicked += OpenLobbyMenu;
        _cardsHeader.Q<Button>(className: "menu-button").clicked += OpenLobbyMenu;
        _quests.clicked += BindGoalsMenu;
        _achievements.clicked += BindGoalsMenu;
        _pages[Page.Cards].tab.clicked += () => _root.Q<GoalsPopup>()?.RemoveFromHierarchy();
        _lobbyNav.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.target is VisualElement target && target.ClassListContains("empty-slot")) return;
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
        map.clicked += () => _stageMap.AddToClassList("lobby-open");
        var back = Kit.CornerBack(CloseStageMap);
        back.AddToClassList("lobby-back");
        _stageMap.Add(back);
        _stageMap.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.target == _stageMap) CloseStageMap();
        });
        _root.Q<Button>("coin-shop").clicked += () => Show(Page.Shop);
        _root.Q<Button>("gem-shop").clicked += () => Show(Page.Shop);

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

    // The 3D island behind the lobby: its buildings open the features, and the labels of three of them follow them.
    void RaiseIsland()
    {
        _dogIsland = DogIsland.Attach(_pages[Page.Battle].page);
        if (!_dogIsland) return;
        _dogIsland.Hang(DogIsland.Building.Wheel, _root.Q("lucky-wheel"));
        _dogIsland.Hang(DogIsland.Building.Chests, _pages[Page.Shop].tab);
        _dogIsland.Hang(DogIsland.Building.Balloon, _adGems, below: true);
        _dogIsland.Tapped += building =>
        {
            switch (building)
            {
                case DogIsland.Building.Castle: OpenLobbyMenu(); break;
                case DogIsland.Building.Wheel: OpenWheel(); break;
                case DogIsland.Building.Chests: Show(Page.Shop); break;
                case DogIsland.Building.Lookout: OpenLookout(); break;
                case DogIsland.Building.Balloon: OpenFreeGems(); break;
            }
        };
    }

    void OpenWheel() { if (_cards != null) _root.Add(new LuckyWheel(_cards, _config)); }
    void OpenFreeGems() { if (_cards != null) _root.Add(new FreeGemsPopup(_cards, _config, _gems)); }

    // Holds the place of the map until it is designed.
    void OpenLookout()
    {
        var body = new VisualElement();
        body.AddToClassList("lookout-map");
        var chart = new VisualElement();
        chart.AddToClassList("chart-icon");
        body.Add(chart);
        body.Add(new Label(L.Text("lobby.soon")));
        VisualElement popup = null;
        popup = Kit.Popup(L.Text("lobby.map"), body, () => popup.RemoveFromHierarchy());
        popup.RegisterCallback<ClickEvent>(e => { if (e.target == popup) popup.RemoveFromHierarchy(); });
        _root.Add(popup);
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

    void CloseStageMap() => _stageMap.RemoveFromClassList("lobby-open");

    void CloseLobbyMenu()
    {
        _ringAnimation?.Pause();
        _lobbyNav.RemoveFromClassList("lobby-open");
    }

    internal void OpenLobbyMenu()
    {
        CloseMenu();
        _lobbyNav.BringToFront();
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
        _ringAnimation = _quickRing.schedule.Execute(Animate).Every(16);
        Animate();
    }

    void RefreshLobby()
    {
        _coins.text = _cards.DogCoins.ToString("N0");
        _gems.text = _cards.Gems.ToString("N0");
        _playerLevel.text = L.Text("lobby.level", _cards.PlayerLevel);
        _skipButton.text = L.Text("lobby.skip");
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
        Caption("tab-shop-label", "lobby.shop");
        Caption("shop-title", "lobby.shop");
        Caption("tab-cards-label", "cards.title");
        Caption("quests-label", "lobby.quests");
        Caption("achievements-label", "lobby.achievements");
        Caption("daily-login-label", "lobby.daily");
        Caption("stored-chests-label", "lobby.chests");
        Caption("lucky-wheel-label", "lobby.spin");
        _root.Q<Label>("ad-gems-label").text = $"+{_config.adGems}";
        int size = Mathf.Max(1, _config.stageSize);
        _root.Q<Label>("stage-title").text = _level < 0 ? "-" : $"{1 + _level / size}-{1 + _level % size}";
        if (_page != Page.Battle || _tutorial != null) CloseStageMap();

        // HomeGuide blocks every tap except its target. Reveal Cards before it points there.
        if (_page != Page.Cards && _tutorial is TowerTutorial tower)
        {
            var card = FirstCard(tower.Guides);
            if (card != null && (_cards.Owns(card.id) || _cards.Shards(card.id) >= _cards.UnlockShards(card)))
            {
                if (!_lobbyNav.ClassListContains("lobby-open")) OpenLobbyMenu();
                return;
            }
        }
        CloseLobbyMenu();
    }
}
