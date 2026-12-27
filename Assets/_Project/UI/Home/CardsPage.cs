using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// Every card the player has or has shards of (UI_DESIGN, Cards page): the admirals and the other cards, owned first and the
// ones still to unlock greyed after them.
//
// In the deck editor a card opens a menu: Info (CardPopup), Use or Remove, and Upgrade when the shards and coins are there. Use
// on a card outside a full deck asks for a deck card to swap with; the deck lights up until one is tapped or it is cancelled.
public sealed partial class CardsPage : FullPage
{
    const float DeckZoom = 150f / CardFace.Width;    // the deck's slots, smaller than the list's cards
    // Carrying cards in and out of the deck is off: taps misfired as drags. The card menu's Use/Remove does it.
    const bool DragCards = false;

    readonly Label _deckCount;
    readonly VisualElement _deckGrid, _admiralSlot, _menu, _swapBanner, _deckTabsCards, _deckEditor;
    readonly ScrollView _cardsScroll;
    readonly Dictionary<string, VisualElement> _collectionFaces = new Dictionary<string, VisualElement>();
    DeckDrag _drag;
    Action _coins;
    bool _editing;
    CardDef _picked;      // the card whose menu is open
    CardDef _using;       // the card waiting for a deck slot to swap into

    public CardsPage(VisualElement root) : base(root)
    {
        _deckCount = root.Q<Label>("deck-count");
        _deckGrid = root.Q<VisualElement>("deck-grid");
        _admiralSlot = root.Q<VisualElement>("admiral-slot");
        _deckTabsCards = root.Q<VisualElement>("deck-tabs-cards");
        _deckEditor = root.Q<VisualElement>("deck-editor");
        _cardsScroll = root.Q<ScrollView>("cards-scroll");
        _menu = root.Q<VisualElement>("card-menu");
        _swapBanner = root.Q<VisualElement>("swap-banner");
    }

    // coins: where the player short of them is sent. editDeck: with the deck at the top, to be changed.
    public void Bind(CardCollection cards, CardBattleConfig config, Action coins, bool editDeck = false)
    {
        bool again = editDeck != _editing || _using != null;
        _coins = coins;
        _editing = editDeck;
        _using = null;
        CloseMenu();
        Open(cards, config, again);
        if (Header != null && Page.Contains(Header)) Take(Header);   // it came before the page knew what it is for
        _cardsScroll.scrollOffset = Vector2.zero;
        Kit.OpenPage(Page);
    }

    protected override string Title => L.Text(_editing ? "cards.editDeck" : "cards.title");

    protected override void Make()
    {
        _cardsScroll.contentContainer.AddToClassList("cards-list__content");
        _drag = new DeckDrag(Page, Kit.Swipe(_cardsScroll));
        Kit.Dress(Page.Q<Button>("sort-button"), Kit.Role.Blue, Kit.Size.Icon);
        var cancel = Page.Q<Button>("swap-cancel");
        Kit.Dress(cancel, Kit.Role.Blue, Kit.Size.Medium);
        cancel.clicked += () => { _using = null; Redraw(); };
        Page.Add(Kit.CornerBack(Close));
        // A tap anywhere but a card or its menu closes the menu.
        Page.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_picked == null || e.target is VisualElement v && (v == _menu || _menu.Contains(v))) return;
            CloseMenu();
        }, TrickleDown.TrickleDown);
    }

    protected override void Draw()
    {
        bool showDeck = _editing || _using != null;
        _deckEditor.style.display = showDeck ? DisplayStyle.Flex : DisplayStyle.None;
        if (showDeck) BuildDeckEditor();
        BuildCollection();
        _swapBanner.Q<Label>("swap-text").text = L.Text("cards.swap");
        _swapBanner.Q<Button>("swap-cancel").text = L.Text("cards.cancel");
        _swapBanner.EnableInClassList("swap-banner--shown", _using != null);
    }

    // For the guides.
    internal VisualElement CollectionFace(string id) => _collectionFaces.TryGetValue(id, out var f) ? f : null;
    // Scrolled into view, when it is on the list (the menu, say, is not: ScrollTo would throw).
    internal void Reveal(VisualElement e)
    {
        if (e != null && _cardsScroll.contentContainer.Contains(e)) _cardsScroll.ScrollTo(e);
    }

    void BuildDeckEditor()
    {
        BuildDeckTabs(_deckTabsCards);
        _deckCount.text = $"{Cards.Deck.Count}/{Cards.DeckSize}";
        _admiralSlot.Clear();
        var admiral = Def(Cards.Admiral);
        if (admiral != null)
        {
            var view = CardFace.Slot(admiral, Cards, out var face, DeckZoom);
            if (Cards.CardReady(admiral)) Kit.Notice(face);
            view.RegisterCallback<ClickEvent>(_ => OpenMenu(admiral, face));
            _admiralSlot.Add(view);
        }
        _deckGrid.Clear();
        for (int i = 0; i < Cards.DeckSize; i++)
        {
            int slot = i;
            if (i < Cards.Deck.Count)
            {
                var card = Def(Cards.Deck[i]);
                var view = CardFace.Slot(card, Cards, out var face, DeckZoom);
                if (Cards.CardReady(card)) Kit.Notice(face);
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
        if (Cards.NextSlot(out var next))
        {
            bool reached = Cards.PlayerLevel >= next.level;
            var locked = new VisualElement();
            locked.AddToClassList("deck-hole");
            locked.AddToClassList("deck-hole--locked");
            var text = new Label(reached ? L.Text("cards.unlock") : L.Text("cards.slotLevel", next.level));
            text.AddToClassList("slot-lock");
            text.EnableInClassList("slot-lock--ready", reached && Cards.CanOpenSlot());
            locked.Add(text);
            if (reached)
            {
                var coin = new VisualElement();
                coin.AddToClassList("slot-lock__coin");
                coin.AddToClassList("icon--coin");
                locked.Add(coin);
                var price = new Label(next.coins.ToString());
                price.AddToClassList("slot-lock");
                price.EnableInClassList("slot-lock--ready", Cards.CanOpenSlot());
                locked.Add(price);
            }
            if (reached) locked.RegisterCallback<ClickEvent>(_ => { if (Cards.CanOpenSlot()) Cards.OpenSlot(); else _coins(); });
            _deckGrid.Add(locked);
        }

    }

    // The quick deck switch: a tab for each of the player's decks, the one in use lit, with how many cards each
    // holds; a tap makes that deck the one edited and taken into battle.
    void BuildDeckTabs(VisualElement row)
    {
        row.Clear();
        for (int i = 0; i < Cards.DeckCount; i++)
        {
            int deck = i;
            var tab = new Button(() => { _using = null; Cards.SelectDeck(deck); }) { text = L.Text("cards.deck", i + 1, Cards.DeckAt(i).Count) };
            Kit.Dress(tab, i == Cards.ActiveDeck ? Kit.Role.Green : Kit.Role.Blue, Kit.Size.Medium);
            row.Add(tab);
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
        var shown = Config.deck.Where(c => c != null && (Cards.Owns(c.id) || Cards.Shards(c.id) > 0)).ToList();
        return Sections.SelectMany(s => Ordered(shown.Where(c => c.Group == s.group)));
    }

    IEnumerable<CardDef> Ordered(IEnumerable<CardDef> cards)
    {
        var list = cards.ToList();
        var owned = Cards.CardOrder(list.Where(c => Cards.Owns(c.id)));
        var locked = list.Where(c => !Cards.Owns(c.id))
            .OrderBy(c => Cards.UnlockShards(c) - Cards.Shards(c.id));
        return owned.Concat(locked).OrderByDescending(c => c.id == Cards.Admiral);   // the chosen admiral first; the rest stay as they are
    }

    void AddToList(VisualElement row, CardDef card)
    {
        float zoom = _collectionRows ? 172f / CardFace.Width : 0.94f;
        Action unlock = null;
        if (!_collectionRows && Cards.CanUnlock(card))
            unlock = () => CardFace.Unlock(Page, card, Cards);
        var face = CardFace.Card(card, Cards, zoom, unlock);
        if (card.id == Cards.Admiral) face.Q(className: "card__face").Add(CardFace.ChosenTag());
        var cell = _collectionRows ? CollectionRow(card, face) : face;
        if (Cards.CardReady(card)) Kit.Notice(cell);
        cell.RegisterCallback<ClickEvent>(_ =>
        {
            if (_using != null) return;
            if (_editing) OpenMenu(card, face);
            else OpenDetails(card);
        });
        if (_editing && Cards.Owns(card.id) && _using == null) Draggable(face, face, card, zoom);
        _collectionFaces[card.id] = face;
        row.Add(cell);
    }

    void OpenDetails(CardDef card)
    {
        CloseMenu();
        _uiSystem.Show<CardPopup>().Bind(card, Cards, Config, VisibleCards().ToList());
    }

    // The menu under a tapped card: what the card can do from here.
    void OpenMenu(CardDef card, VisualElement face)
    {
        CloseMenu();
        _picked = card;
        face.AddToClassList("card--picked");
        _menu.Clear();

        MenuButton(L.Text("cards.info"), "menu-button--info", Kit.Role.Blue, true, () => OpenDetails(card));
        if (!Cards.Owns(card.id))
            MenuButton($"{L.Text("cards.unlock")} {Cards.Shards(card.id)}/{Cards.UnlockShards(card)} · {Config.unlockCoins}", "menu-button--upgrade",
                Kit.Role.Green, Cards.Shards(card.id) >= Cards.UnlockShards(card),
                () => { CloseMenu(); if (Cards.CanUnlock(card)) Cards.Unlock(card); else _coins(); });
        else
        {
            // The admiral in use has no way out of its slot, only another admiral taking it.
            bool inDeck = Cards.InDeck(card.id);
            if (inDeck && !Cards.IsAdmiral(card.id))
                MenuButton(L.Text("cards.remove"), "menu-button--remove", Kit.Role.Blue, true, () => { CloseMenu(); Cards.ToggleDeck(card.id); });
            else if (!inDeck && (Cards.IsAdmiral(card.id) || Cards.CanEquipCard(card)))
                MenuButton(L.Text("cards.use"), "menu-button--use", Kit.Role.Green, true, () => Use(card));
            if (Cards.NextCost(card, out int coins))
                MenuButton($"{L.Text("cards.levelUp")} {coins}", "menu-button--upgrade", Kit.Role.Green, true,
                    () => { CloseMenu(); if (Cards.CanUpgrade(card)) Cards.Upgrade(card); else _coins(); });
            if (Cards.NextRankShards(card, out int shards))
                MenuButton($"{L.Text("cards.rankUp")} {Cards.Shards(card.id)}/{shards}", "menu-button--upgrade", Kit.Role.Green, Cards.CanRankUp(card),
                    () => { CloseMenu(); Cards.RankUp(card); });
        }

        // Under the card, kept on screen.
        Rect at = face.worldBound;
        Vector2 local = Page.WorldToLocal(new Vector2(at.center.x, at.yMax));
        float w = 320f, h = 80f * _menu.childCount + 24f;
        _menu.style.left = Mathf.Clamp(local.x - w * 0.5f, 8f, Page.layout.width - w - 8f);
        _menu.style.top = Mathf.Min(local.y + 6f, Page.layout.height - h - 8f);
        _menu.BringToFront();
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
        Page.Query(className: "card--picked").ForEach(e => e.RemoveFromClassList("card--picked"));
    }

    // Use: straight into the deck while it has room, else wait for a deck card to swap with.
    void Use(CardDef card)
    {
        CloseMenu();
        if (Cards.IsAdmiral(card.id) || Cards.Deck.Count < Cards.DeckSize) { Cards.ToggleDeck(card.id); return; }
        _using = card;
        Redraw();
        _cardsScroll.scrollOffset = Vector2.zero;
    }

    void SwapInto(int slot)
    {
        var card = _using;
        _using = null;
        if (card != null) Cards.Swap(slot, card.id);
        Redraw();
    }

    // A card that can be carried: into a deck slot to put it there, a deck card onto another slot to trade places,
    // out of the deck to take it out.
    void Draggable(VisualElement view, VisualElement face, CardDef card, float zoom, int deckSlot = -1)
    {
        if (!DragCards) return;
        _drag.Add(view, face, () => CardFace.Card(card, Cards, zoom),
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
        if (slot >= Cards.DeckSize) slot = -1;
        if (slot >= 0)
        {
            if (fromDeck >= 0) Cards.MoveInDeck(fromDeck, slot);
            else Cards.Swap(slot, card.id);
        }
        else if (fromDeck >= 0 && !_deckGrid.worldBound.Contains(at)) Cards.ToggleDeck(card.id);
    }

    // The slot a carried card would land in lit up; none when at is null.
    void MarkDrop(Vector2? at, CardDef card)
    {
        int slot = at.HasValue ? SlotUnder(_deckGrid, at.Value) : -1;
        if (slot >= Cards.DeckSize) slot = -1;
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
        foreach (var c in Config.deck) if (c != null && c.id == id) return c;
        return null;
    }
}
