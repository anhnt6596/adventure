using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Seat = CardCollection.Seat;

public partial class HomeView
{
    BattlePreparation _preparation;

    void OpenPreparation() => OpenPreparation(false);
    void OpenPreparation(bool edit)
    {
        if (_preparation != null || _cards == null || _level < 0 || _level >= _config.levels.Length) return;
        int level = _level;
        void Energy() => _root.Add(new EnergyPopup(_cards));
        void StartMatch()
        {
            if (!_cards.CanAffordLevel(level)) { Energy(); return; }
            ClosePreparation();
            _battle?.Invoke(level);
        }
        _preparation = new BattlePreparation(_cards, _config, level, edit, ClosePreparation, StartMatch, Energy);
        _root.Add(_preparation);
        if (!edit && _tutorial is PlayLevelTutorial && _tutorial.panel != null && _cards.Deck.Count > 0)
            _tutorial.BringToFront();
    }

    void ClosePreparation()
    {
        _preparation?.RemoveFromHierarchy();
        _preparation = null;
    }
}

sealed partial class BattlePreparation : VisualElement
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly int _level;
    readonly Action _close, _play, _energy;
    readonly VisualElement _canvas;
    readonly List<VisualElement> _targets = new();
    static readonly Seat[] Seats = { Seat.Left, Seat.Commander, Seat.Right };
    bool _edit, _picker;
    string _pending;
    ScrollView _roster, _reserve, _slots;
    Label _charge;
    VisualElement _tip;
    public Button PlayButton { get; private set; }

    public BattlePreparation(CardCollection cards, CardBattleConfig config, int level, bool edit,
        Action close, Action play, Action energy)
    {
        _cards = cards;
        _config = config;
        _level = level;
        _edit = edit;
        _close = close;
        _play = play;
        _energy = energy;
        styleSheets.Add(Resources.Load<StyleSheet>("Preparation"));
        AddToClassList("kit");
        AddToClassList("prep");
        _canvas = Box(this, "pr-canvas");
        RegisterCallback<GeometryChangedEvent>(e =>
        {
            var size = e.newRect.size;
            float scale = Mathf.Min(size.x / 1920, size.y / 1080);
            _canvas.style.left = (size.x - 1920) / 2;
            _canvas.style.top = (size.y - 1080) / 2;
            _canvas.style.scale = new Scale(new Vector3(scale, scale, 1));
        });
        RegisterCallback<PointerDownEvent>(_ => _tip?.RemoveFromHierarchy(), TrickleDown.TrickleDown);
        RegisterCallback<DetachFromPanelEvent>(_ => ReleaseStudio());
        schedule.Execute(Charge).Every(1000);
        schedule.Execute(() =>
        {
            if (_targets.Count == 0) return;
            float angle = Mathf.Sin(Time.unscaledTime * 11) * 1.35f;
            foreach (var target in _targets) target.style.rotate = new Rotate(new Angle(angle));
        }).Every(24);
        Refresh();
    }

    static VisualElement Box(VisualElement parent, string cls, Action tap = null)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        if (tap != null) box.RegisterCallback<ClickEvent>(evt => { evt.StopPropagation(); tap(); });
        parent.Add(box);
        return box;
    }

    static Label Text(VisualElement parent, string cls, string value)
    {
        var label = new Label(value) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    static Button ButtonAt(VisualElement parent, string cls, string text, Action action, bool green = false)
    {
        var button = Kit.Button(text, green ? Kit.Role.Green : Kit.Role.Blue, Kit.Size.Medium, action);
        button.AddToClassList(cls);
        parent.Add(button);
        return button;
    }

    static ScrollView Scroll(VisualElement parent, string cls, bool horizontal = false)
    {
        var view = new ScrollView(horizontal ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical)
        {
            horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            verticalScrollerVisibility = ScrollerVisibility.Hidden,
            touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped
        };
        view.AddToClassList(cls);
        view.contentContainer.AddToClassList(horizontal ? "pr-row" : "pr-grid");
        parent.Add(view);
        return view;
    }

    void Target(VisualElement box)
    {
        box.AddToClassList("pr-target");
        Box(box, "pr-glow").pickingMode = PickingMode.Ignore;
        _targets.Add(box);
    }

    CardDef Def(string id) => id == null ? null : _config.deck.FirstOrDefault(c => c != null && c.id == id);
    string At(Seat seat) => _cards.Officer(_cards.ActiveDeck, seat);
    void Charge()
    {
        if (_charge != null) _charge.text = $"{_cards.Energy}/{_cards.EnergyMax}  +";
    }

    public void Refresh()
    {
        var roster = _roster?.scrollOffset ?? Vector2.zero;
        var slots = _slots?.scrollOffset ?? Vector2.zero;
        var reserve = _reserve?.scrollOffset ?? Vector2.zero;
        _targets.Clear();
        _canvas.Clear();
        _charge = null;
        PlayButton = null;
        _reserve = _roster = _slots = null;
        if (_edit)
        {
            ReleaseStudio();
            Editor();
            if (_picker) Picker();
        }
        else Briefing();
        Restore(_roster, roster);
        Restore(_slots, slots);
        Restore(_reserve, reserve);
    }

    static void Restore(ScrollView view, Vector2 offset)
    {
        if (view != null && offset != Vector2.zero) view.schedule.Execute(() => view.scrollOffset = offset);
    }

    void Briefing()
    {
        var header = Box(_canvas, "pr-header");
        Box(ButtonAt(header, "pr-back", "", _close), "pr-back-icon").pickingMode = PickingMode.Ignore;
        int size = Mathf.Max(1, _config.stageSize);
        Text(header, "pr-heading", L.Text("prep.fight") + $"   ·   {1 + _level / size}-{1 + _level % size}");
        var energy = Box(header, "pr-energy", _energy);
        Box(energy, "icon--energy").AddToClassList("pr-icon");
        _charge = Text(energy, "pr-number", "");
        Charge();
        Stage();
        var footer = Box(_canvas, "pr-footer");
        Presets(footer);
        ButtonAt(footer, "pr-edit", L.Text("prep.edit"), () => { _edit = true; Refresh(); });
        Slots(footer);
        Rewards(footer);
        var play = PlayButton = Kit.Button("", Kit.Role.Green, Kit.Size.Large, _play);
        play.AddToClassList("pr-play");
        Box(play, "pr-battle-icon");
        Kit.Price(play, L.Text("prep.play"), "icon--energy", _cards.EnergyCost(_level), !_cards.CanAffordLevel(_level));
        play.SetEnabled(_cards.Deck.Count > 0);
        footer.Add(play);
    }

    void Presets(VisualElement parent)
    {
        var button = ButtonAt(parent, _edit ? "pr-preset-wide" : "pr-preset", "", () =>
        {
            var shade = Box(_canvas, "pr-shade");
            shade.RegisterCallback<ClickEvent>(_ => shade.RemoveFromHierarchy());
            var list = Box(shade, "pr-options");
            list.style.top = _edit ? 148 : 700 - 108 * Mathf.Min(_cards.DeckCount, 5);
            var options = Scroll(list, "pr-options-scroll");
            options.contentContainer.RemoveFromClassList("pr-grid");
            for (int i = 0; i < _cards.DeckCount; i++)
            {
                int deck = i;
                var row = Box(options, "pr-option", () =>
                {
                    shade.RemoveFromHierarchy();
                    if (deck == _cards.ActiveDeck) return;
                    _pending = null;
                    _cards.SelectDeck(deck);
                });
                row.EnableInClassList("pr-current", deck == _cards.ActiveDeck);
                Text(row, "pr-option-name", L.Text("prep.deck", deck + 1));
                foreach (var seat in Seats)
                    Portrait(row, _cards.Officer(deck, seat), seat == Seat.Commander, "pr-mini");
            }
        });
        Box(button, "pr-card-icon").pickingMode = PickingMode.Ignore;
        Text(button, "pr-option-title", L.Text("prep.deck", _cards.ActiveDeck + 1));
        Text(button, "pr-arrow", "▼").AddToClassList("body-text");
    }

    void Editor()
    {
        var page = Box(_canvas, "pr-editor");
        var panel = Box(page, "pr-left");
        Presets(panel);
        var band = Box(panel, "pr-band", () => { _picker = true; _pending = null; Refresh(); });
        foreach (var seat in Seats)
            Portrait(band, At(seat), seat == Seat.Commander, "pr-round");
        Slots(panel);
        ButtonAt(panel, "pr-done", L.Text("prep.done"), () => { _edit = false; _pending = null; Refresh(); }, true);
        var owned = _config.deck.Where(c => c != null && c.kind != CardKind.Admiral && _cards.Owns(c.id))
            .OrderByDescending(c => _cards.Level(c.id)).ThenByDescending(c => _cards.Rank(c.id)).ToList();
        Text(page, "pr-owned", L.Text("prep.owned") + "     ·     " + owned.Count);
        _roster = Scroll(page, "pr-roster");
        foreach (var card in owned)
        {
            var cell = Box(_roster, "pr-cell", () => SelectCard(card.id));
            var frame = Box(cell, "pr-frame");
            frame.Add(CardFace.Card(card, _cards, .79f));
            if (_cards.InDeck(card.id)) Box(Box(frame, "pr-check"), "pr-tick");
            frame.EnableInClassList("pr-focus", _pending == card.id);
            if (_pending == card.id) Box(frame, "pr-glow");
            Text(cell, "pr-caption", CardFace.NameOf(card)).AddToClassList("body-text");
        }
    }

    void SelectCard(string id)
    {
        bool selected = _cards.InDeck(id);
        if (!selected && (_cards.Deck.Count >= _cards.DeckSize ||
            _cards.Guards.Count >= CardCollection.GuardPosts && Def(id).kind == CardKind.Guard))
        {
            _pending = _pending == id ? null : id;
            Refresh();
            return;
        }
        _pending = null;
        _cards.ToggleDeck(id);
    }

    void Slots(VisualElement parent)
    {
        _slots = Scroll(parent, _edit ? "pr-edit-slots" : "pr-hand", !_edit);
        int count = Mathf.Max(8, _cards.DeckSize + (_cards.NextSlot(out _) ? 1 : 0));
        for (int i = 0; i < Mathf.Min(count, CardCollection.MaxDeck); i++)
        {
            int index = i;
            var card = i < _cards.Deck.Count ? Def(_cards.Deck[i]) : null;
            var cell = Box(_slots, "pr-place", () =>
            {
                if (!_edit) { _edit = true; Refresh(); return; }
                if (_pending != null)
                {
                    if (!_cards.CanSwapInto(index, _pending)) return;
                    string incoming = _pending;
                    _pending = null;
                    _cards.Swap(index, incoming);
                }
                else if (card != null) _cards.ToggleDeck(card.id);
                else if (index == _cards.DeckSize && _cards.CanOpenSlot()) _cards.OpenSlot();
            });
            var slot = Box(cell, "pr-slot");
            if (card != null)
            {
                slot.Add(CardFace.Card(card, _cards, _edit ? .66f : .63f));
                if (_pending != null && _cards.CanSwapInto(i, _pending)) Target(slot);
            }
            else if (i < _cards.DeckSize) Text(slot, "pr-plus", "+");
            else
            {
                int n = i - _config.startDeckSlots;
                bool buy = _edit && i == _cards.DeckSize && _cards.NextSlot(out var next) && next.level <= _cards.PlayerLevel;
                Box(slot, buy ? "icon--coin" : "icon--lock").AddToClassList("pr-icon");
                if (n >= 0 && n < _config.deckSlots.Length)
                {
                    var def = _config.deckSlots[n];
                    Text(slot, "pr-lock", buy ? def.coins.ToString() : L.Text("prep.level", def.level));
                }
            }
        }
    }
}
