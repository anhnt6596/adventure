using System;
using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The menu outside battle, laid out the way card games lay theirs: coins along the top, the tab bar along the
// bottom. Battle shows the stage: its levels as a row of stops, cleared, open or locked, the one picked with the
// cards it is played with, and the button into it. Cards holds the battle deck, two rows of four, over the card
// collection, found cards first and the ones still to find greyed below.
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

    enum Page { Battle, Cards }

    readonly VisualElement _root;
    readonly Label _coins, _battleEmpty, _deckAverage, _collectionCount, _lockedTitle, _levelName, _guardCount;
    readonly VisualElement _battleDeck, _deckGrid, _guardGrid, _collectionGrid, _lockedGrid, _menu, _swapBanner, _levelPath;
    readonly Button _battleButton;
    readonly Dictionary<Page, (Button tab, VisualElement page)> _pages = new Dictionary<Page, (Button, VisualElement)>();

    CardCollection _cards;
    CardBattleConfig _config;
    IUISystem _ui;
    Action<int> _battle;
    Page _page = Page.Battle;
    int _level = -1;      // the level picked on the stage
    CardDef _picked;      // the card whose menu is open
    CardDef _using;       // the card waiting for a deck slot to swap into

    public HomeView(VisualElement root) : base(root)
    {
        _root = root;
        _coins = root.Q<Label>("coins");
        _battleEmpty = root.Q<Label>("battle-empty");
        _deckAverage = root.Q<Label>("deck-average");
        _collectionCount = root.Q<Label>("collection-count");
        _lockedTitle = root.Q<Label>("locked-title");
        _battleDeck = root.Q<VisualElement>("battle-deck");
        _deckGrid = root.Q<VisualElement>("deck-grid");
        _guardGrid = root.Q<VisualElement>("guard-grid");
        _guardCount = root.Q<Label>("guard-count");
        _collectionGrid = root.Q<VisualElement>("collection-grid");
        _lockedGrid = root.Q<VisualElement>("locked-grid");
        _menu = root.Q<VisualElement>("card-menu");
        _swapBanner = root.Q<VisualElement>("swap-banner");
        _levelPath = root.Q<VisualElement>("level-path");
        _levelName = root.Q<Label>("level-name");
        _battleButton = root.Q<Button>("battle-button");
        _battleButton.clicked += () => { if (_level >= 0) _battle?.Invoke(_level); };
        root.Q<Button>("swap-cancel").clicked += () => { _using = null; Rebuild(); };

        _pages[Page.Battle] = (root.Q<Button>("tab-battle"), root.Q<VisualElement>("page-battle"));
        _pages[Page.Cards] = (root.Q<Button>("tab-cards"), root.Q<VisualElement>("page-cards"));
        foreach (var kv in _pages)
        {
            var page = kv.Key;
            kv.Value.tab.clicked += () => Show(page);
        }

        root.Q<Button>("cheat-coins").clicked += () => _cards?.DebugAddCoins(1000);
        root.Q<Button>("cheat-shards").clicked += () => _cards?.DebugShardsAll(10);
        root.Q<Button>("cheat-unlock").clicked += () => _cards?.DebugUnlockAll();
        root.Q<Button>("cheat-reset").clicked += () => _cards?.DebugReset();

        // A tap anywhere but a card or its menu closes the menu.
        root.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_picked == null || e.target is VisualElement v && (v == _menu || _menu.Contains(v))) return;
            CloseMenu();
        }, TrickleDown.TrickleDown);
    }

    public void Bind(CardCollection cards, CardBattleConfig config, IUISystem ui, Action<int> battle)
    {
        if (_cards != null) _cards.Changed -= Rebuild;
        _cards = cards;
        _config = config;
        _ui = ui;
        _battle = battle;
        _cards.Changed += Rebuild;
        Show(_page);
    }

    public override void OnHide()
    {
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

        BuildStage();

        BuildGuards();

        _deckAverage.text = $"{_cards.Deck.Count}/{_cards.DeckSize}  ·  Average cost {_cards.AverageCost(_config):0.#}";
        _deckGrid.Clear();
        for (int i = 0; i < _cards.DeckSize; i++)
        {
            int slot = i;
            if (i < _cards.Deck.Count)
            {
                var card = Def(_cards.Deck[i]);
                var view = CardFace.Slot(card, _cards, out var face);
                face.EnableInClassList("card--swap-target", _using != null);
                view.RegisterCallback<ClickEvent>(e => { if (_using != null) SwapInto(slot); else OpenMenu(card, face); });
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

        _collectionGrid.Clear();
        _lockedGrid.Clear();
        int found = 0, all = 0;
        foreach (var c in _config.deck)
        {
            if (c == null) continue;
            all++;
            bool owned = _cards.Owns(c.id);
            if (owned) found++;
            if (_cards.InDeck(c.id) || _cards.InGuards(c.id)) continue;
            var card = c;
            var view = CardFace.Slot(card, _cards, out var face);
            view.RegisterCallback<ClickEvent>(_ => OpenMenu(card, face));
            (owned ? _collectionGrid : _lockedGrid).Add(view);
        }
        _collectionCount.text = $"Found {found}/{all}";
        _lockedTitle.style.display = _lockedGrid.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _swapBanner.EnableInClassList("swap-banner--shown", _using != null);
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
        if (card.kind == CardKind.Guard && _cards.Owns(card.id))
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

    CardDef Def(string id)
    {
        foreach (var c in _config.deck) if (c != null && c.id == id) return c;
        return null;
    }
}
