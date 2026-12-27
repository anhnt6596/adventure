using System;
using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public partial class HomeView
{
    StagePopup _stage;   // opened from the lobby, with no map under it
    VisualElement _lobbyNav, _quickRing, _ringBone;
    IVisualElementScheduledItem _ringAnimation;

    void SetupLobby()
    {
        _lobbyNav = _root.Q("lobby-nav");
        _quickRing = _lobbyNav.Q("quick-ring");
        _ringBone = _quickRing.Q("ring-bone");

        _root.Q<Button>("bag").clicked += OpenBag;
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
        map.clicked += () => OpenMap();

        // Keep the original Button instances (and their guide targets) while replacing the theme.
        foreach (var cls in new[] { "island-tag", "ring-item" })
            _root.Query<Button>(className: cls).ForEach(b => b.RemoveFromClassList(Button.ussClassName));
        _root.Query<Button>().ForEach(b =>
        {
            if (b.ClassListContains("island-tag") || b.ClassListContains("ring-item") ||
                b == _battleButton || b == map)
                b.Query<VisualElement>().ForEach(child =>
                {
                    if (child != b) child.pickingMode = PickingMode.Ignore;
                });
        });
        _root.Add(_lobbyNav);
    }

    // The 3D island behind the lobby: its buildings open the features, and the labels of some hang on them.
    void RaiseIsland()
    {
        _dogIsland = DogIsland.Attach(_island);
        if (!_dogIsland) return;
        _dogIsland.Hang(DogIsland.Building.Wheel, _wheelTag);
        _dogIsland.Hang(DogIsland.Building.Chests, _shopTag);
        _dogIsland.Hang(DogIsland.Building.Balloon, _adGems, point: 7.6f);   // the middle of the balloon
        _dogIsland.Hang(DogIsland.Building.Lighthouse, _dailyTag);
        RaiseFisher();
        _dogIsland.Tapped += building =>
        {
            switch (building)
            {
                case DogIsland.Building.Castle: OpenLobbyMenu(true); break;
                case DogIsland.Building.Wheel: OpenWheel(); break;
                case DogIsland.Building.Chests: OpenShop(); break;
                case DogIsland.Building.Ship: OpenMap(); break;
                case DogIsland.Building.Balloon: OpenFreeGems(); break;
                case DogIsland.Building.Lighthouse: OpenDaily(); break;
                case DogIsland.Building.Fishing: TapBucket(); break;
                case DogIsland.Building.Market: OpenCoins(); break;
            }
        };
    }

    // The full page in front; null over the bare lobby.
    IUnderHeader FrontPage => _ui.GetTopPopup<IUnderHeader>();
    // Over whatever is up: that page, or the lobby.
    VisualElement Front => FrontPage?.Root ?? _root;

    // The one header goes to the page in front, which says what it reads there; pages come and go under it.
    void PlaceHeader()
    {
        // Just above a popup that spends, never in it: closing, that would take the header along.
        if (_ui?.TopBuilt is PageHeader.ISpends spender && spender is VisualElement { parent: { } host } popup && Front.Contains(popup))
        {
            if (_header.parent != host || host.IndexOf(_header) < host.IndexOf(popup))
            {
                _header.RemoveFromHierarchy();
                host.Insert(host.IndexOf(popup) + 1, _header);
            }
            _header.Lift(spender.Spends);
        }
        else if (_header.Lifted) _root.schedule.Execute(() => { if (_header.Lifted) SettleHeader(); });   // that popup is only now being taken out
        else SettleHeader();
    }

    void SettleHeader()
    {
        if (_ui?.TopBuilt is PageHeader.ISpends top && Front.Contains((VisualElement)top)) return;   // another has it by now
        if (_lobbyNav.parent != _root && _lobbyNav.parent != Front) CloseLobbyMenu();   // what it stood over is gone
        if (FrontPage is { HasHeader: true } page)
        {
            if (_header.Lifted || !page.Root.Contains(_header)) page.Take(_header);
            return;
        }
        bool stays = !_header.Lifted && _header.parent == _island.parent;
        _header.Fill("", bare: true);
        if (stays) return;
        _header.RemoveFromHierarchy();
        _island.parent.Insert(_island.parent.IndexOf(_island) + 1, _header);
    }

    internal void OpenShop()
    {
        CloseLobbyMenu();
        if (_cards != null && FrontPage is not ShopPage) _ui.Show<ShopPage>().Bind(_cards, _config, OpenCoins, OpenFreeGems);
    }

    void OpenCards(bool editDeck = false)
    {
        CloseLobbyMenu();
        if (_cards != null && FrontPage is not CardsPage) _ui.Show<CardsPage>().Bind(_cards, _config, OpenCoins, editDeck);
    }

    void Open(VisualElement popup) => _ui.ShowIn(Front, popup);
    void OpenEnergy() { if (_cards != null && _ui.TopBuilt is not EnergyPopup) Open(new EnergyPopup(_cards)); }
    void OpenCoins() { if (_cards != null) Open(new CoinPopup(_cards, _config, _ui)); }
    void OpenBag()
    {
        CloseLobbyMenu();
        if (_cards != null && FrontPage is not BagPage) _ui.Show<BagPage>().Bind(_cards, _config, OpenCoins, OpenMap);
    }

    void OpenDaily()
    {
        if (_cards == null) return;
        if (!_cards.LoginOpen)
        {
            Toast.Show(_root, L.Text("lobby.opensAt", _config.loginLevel));
            return;
        }
        _dailyOffered = true;
        _ui.Show<DailyLogin>().Bind(_cards, _config);
    }

    // Come to the lobby with today's gift not taken: it opens by itself, once a visit, after the level-up popup and the
    // guides.
    bool _dailyOffered;

    void OfferDaily()
    {
        if (_dailyOffered || _cards == null || !_cards.LoginReady) return;
        _root.schedule.Execute(() =>
        {
            bool free = Current == this && _homecoming == null && _root.panel != null
                && (_tutorial == null || _tutorial.panel == null) && !_ui.AnyPopup && !LobbyMenuOpen;
            if (free && !_dailyOffered && _cards.LoginReady && _cards.LevelShown >= _cards.PlayerLevel) OpenDaily();
        });
    }

    // Shut, it shows its card.
    void OpenWheel()
    {
        if (_cards == null) return;
        if (_cards.WheelOpen) _ui.Show<LuckyWheel>().Bind(_cards, _config);
        else if (_cards.WheelCard is CardDef card) _ui.Show<CardPopup>().Bind(card, _cards, _config, new List<CardDef> { card });
    }

    void OpenGoals<T>() where T : GoalsPage
    {
        if (_cards == null) return;
        CloseLobbyMenu();
        if (FrontPage is not T) _ui.Show<T>().Bind(_cards, _config);
    }

    void OpenFreeGems()
    {
        if (_cards == null) return;
        Open(new FreeGemsPopup(_cards, _config, _header.Purse));
    }

    // A popup or a page has come over the lobby, or gone.
    void MakeWay()
    {
        PlaceHeader();
        if (_tutorial != null && _tutorial.panel != null && _tutorial.parent != Front) Front.Add(_tutorial);   // it lies over the page it guides on
        ShowIsland();
        if (_guideWaits && FrontPage == null && Current == this) StartTutorial();
        if (_ui.AnyPopup) CloseBucket();
        OfferDaily();
    }

    // The lobby's Battle: the level to play next, whatever is picked on the map, its popup first. While the newcomer is being led
    // to the button it goes straight in.
    void BattleNow()
    {
        if (_cards == null) return;
        int level = _cards.NextLevel;
        if (level < 0) return;
        if (_tutorial != null && _tutorial.panel != null) { StartMatch(level); return; }
        ClosePages();
        Open(_stage = new StagePopup(_cards, _config, _ui, level, null, StartMatch, OpenEnergy));
    }

    void StartMatch(int level)
    {
        if (_cards == null || level < 0) return;
        if (!_cards.CanAffordLevel(level)) { OpenEnergy(); return; }
        _battle?.Invoke(level);
    }

    // The stage map; with a level, turned to it and its popup open, the button to fight pointed at unless it can be skipped. wanted: the item or card the player goes there for.
    internal void OpenMap(int level = -1, string wanted = null)
    {
        if (_cards == null) return;
        CloseLobbyMenu();
        _stage?.RemoveFromHierarchy();
        _stage = null;
        var map = _ui.Show<StageMap>();
        map.Bind(_cards, _config, StartMatch, OpenEnergy);
        if (level >= 0 && level < _config.levels.Length && _cards.LevelOpen(level)) map.PickToFight(level, wanted, urge: !_cards.Skippable(level));
    }

    void Close<T>() where T : class, IUIView
    {
        if (_ui?.Get<T>() is T page) _ui.Hide(page);
    }

    // Back to the bare lobby.
    void ClosePages()
    {
        CloseLobbyMenu();
        Close<CardsPage>();
        Close<ShopPage>();
        Close<StageMap>();
        Close<BagPage>();
        Close<QuestsPage>();
        Close<AchievementsPage>();
        Close<DailyLogin>();
        Close<LuckyWheel>();
        Close<CardPopup>();
        _stage?.RemoveFromHierarchy();
        _stage = null;
    }

    void CloseLobbyMenu()
    {
        _ringAnimation?.Pause();
        _lobbyNav.RemoveFromClassList("lobby-open");
        if (_lobbyNav.parent != _root) _root.Add(_lobbyNav);
    }

    internal bool LobbyMenuOpen => _lobbyNav.ClassListContains("lobby-open");

    internal void OpenLobbyMenu() => OpenLobbyMenu(false);

    // Out of the menu button, in its corner; middle: from the castle, in the middle of the screen.
    void OpenLobbyMenu(bool middle)
    {
        _lobbyNav.EnableInClassList("quick-nav--middle", middle);
        Front.Add(_lobbyNav);   // over the page it was opened on
        _tutorial?.BringToFront();   // it points at what is in the menu
        _lobbyNav.AddToClassList("lobby-open");
        _lobbyNav.Focus();
        _ringAnimation?.Pause();
        _ringAnimation = Kit.Play(_quickRing, Kit.OpenTime, t =>
        {
            float u = t - 1f;
            float pop = 1f + u * u * (2.4f * u + 1.4f);
            _quickRing.style.scale = new Scale(Vector3.one * (0.25f + 0.75f * pop));
            _ringBone.style.rotate = new Rotate(Angle.Degrees(-180f * (1f - pop)));
            _lobbyNav.style.opacity = Mathf.Min(1f, 2f * t);
        });
    }

    void RefreshLobby()
    {
        _playerLevel.text = L.Text("lobby.level", _cards.PlayerLevel);

        void Caption(string name, string key) => (_root.Q<Label>(name) ?? _lobbyNav.Q<Label>(name)).text = L.Text(key);
        Caption("captain-name", "lobby.captain");
        Caption("battle-label", "lobby.battle");
        Caption("map-label", "lobby.map");
        Caption("tab-cards-label", "menu.cards");
        Caption("bag-label", "bag.title");
        Caption("quests-label", "menu.quests");
        Caption("achievements-label", "menu.achievements");
        Caption("tab-shop-label", "lobby.chests");
        Caption("daily-login-label", "lobby.daily");
        Caption("stored-chests-label", "lobby.stored");
        Caption("lucky-wheel-label", "lobby.spin");
        _root.Q<Label>("ad-gems-label").text = $"+{_config.adGems}";
        int next = _cards.NextLevel;
        _root.Q<Label>("stage-title").text = next < 0 ? "-" : _config.LevelCode(next);
        _battleButton.SetEnabled(next >= 0);
        if (_tutorial != null) Close<StageMap>();

        CloseLobbyMenu();
    }
}
